using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace CMDocumentRepository.Application.Behaviors;

/// <summary>
/// Pipeline behavior для оберачивания транзакционных команд в DB-транзакцию.
/// Проверяет ITransactionalCommand внутри Handle, без ограничений на уровне класса.
/// </summary>
public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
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
        // Применяем транзакцию только если команда реализует ITransactionalCommand
        if (request is not ITransactionalCommand)
        {
            return await next();
        }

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
