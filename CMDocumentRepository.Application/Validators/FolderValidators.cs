using CMDocumentRepository.Application.Commands;
using FluentValidation;

namespace CMDocumentRepository.Application.Validators;

public class CreateFolderCommandValidator : AbstractValidator<CreateFolderCommand>
{
    public CreateFolderCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название папки обязательно")
            .MaximumLength(200).WithMessage("Название не должно превышать 200 символов");
    }
}

public class RenameFolderCommandValidator : AbstractValidator<RenameFolderCommand>
{
    public RenameFolderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Идентификатор папки обязателен");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название папки обязательно")
            .MaximumLength(200).WithMessage("Название не должно превышать 200 символов");
    }
}

public class MoveDocumentsToFolderCommandValidator : AbstractValidator<MoveDocumentsToFolderCommand>
{
    public MoveDocumentsToFolderCommandValidator()
    {
        RuleFor(x => x.DocumentIds)
            .NotEmpty().WithMessage("Не выбраны документы для перемещения");
    }
}
