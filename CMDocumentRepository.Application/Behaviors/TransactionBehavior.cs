using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace CMDocumentRepository.Application.Behaviors;

/// <summary>
/// Pipeline behavior для оберачивания транзакционных команд в DB-транзакцию.
/// Применяется только к командам, реализующим ITransactionalCommand.
/// Использует reflection для доступа к DbContext без зависимости от Infrastructure.
/// </summary>
public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITransactionalCommand
{
    private readonly IServiceProvider _serviceProvider;

    public TransactionBehavior(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        // Получаем все DbContext из DI
        var dbContexts = scope.ServiceProvider
            .GetServices<DbContext>()
            .Where(d => d.Database != null)
            .ToList();

        IDbContextTransaction? transaction = null;

        if (dbContexts.Any())
        {
            var context = dbContexts.First();
            transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var response = await next();
            if (transaction != null)
                await transaction.CommitAsync(cancellationToken);
            return response;
        }
        catch
        {
            if (transaction != null)
                await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (transaction != null)
                await transaction.DisposeAsync();
        }
    }
}
