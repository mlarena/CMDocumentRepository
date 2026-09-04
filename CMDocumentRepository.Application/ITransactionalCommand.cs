using MediatR;

namespace CMDocumentRepository.Application;

/// <summary>
/// Маркер для команд, требующих оберачивания в транзакцию БД.
/// </summary>
public interface ITransactionalCommand : IRequest
{
}
