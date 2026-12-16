namespace CMDocumentRepository.Application;

/// <summary>
/// Маркер для команд, требующих оберачивания в транзакцию БД.
/// Чистый маркер (без наследования от IRequest), чтобы не ломать
/// перегрузку ISender.Send для команд с результатом.
/// </summary>
public interface ITransactionalCommand
{
}
