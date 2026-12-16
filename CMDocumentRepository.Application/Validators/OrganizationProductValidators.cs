using CMDocumentRepository.Application.Commands;
using FluentValidation;

namespace CMDocumentRepository.Application.Validators;

public class CreateOrganizationCommandValidator : AbstractValidator<CreateOrganizationCommand>
{
    public CreateOrganizationCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название организации обязательно")
            .MaximumLength(200).WithMessage("Название не должно превышать 200 символов");

        RuleFor(x => x.ShortName)
            .NotEmpty().WithMessage("Краткое название обязательно")
            .MaximumLength(50).WithMessage("Краткое название не должно превышать 50 символов");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Описание не должно превышать 1000 символов");
    }
}

public class UpdateOrganizationCommandValidator : AbstractValidator<UpdateOrganizationCommand>
{
    public UpdateOrganizationCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Идентификатор организации обязателен");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название организации обязательно")
            .MaximumLength(200).WithMessage("Название не должно превышать 200 символов");

        RuleFor(x => x.ShortName)
            .NotEmpty().WithMessage("Краткое название обязательно")
            .MaximumLength(50).WithMessage("Краткое название не должно превышать 50 символов");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Описание не должно превышать 1000 символов");
    }
}

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty().WithMessage("Организация обязательна");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Наименование изделия обязательно")
            .MaximumLength(300).WithMessage("Наименование не должно превышать 300 символов");

        RuleFor(x => x.Designation)
            .MaximumLength(100).WithMessage("Обозначение не должно превышать 100 символов");

        RuleFor(x => x.EquipmentType)
            .MaximumLength(200).WithMessage("Тип оборудования не должен превышать 200 символов");

        RuleFor(x => x.VersionNumberType)
            .MaximumLength(100).WithMessage("Тип номера версии не должен превышать 100 символов");

        RuleFor(x => x.Appearance)
            .MaximumLength(4000).WithMessage("Описание внешнего вида не должно превышать 4000 символов");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Описание не должно превышать 2000 символов");
    }
}

public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Идентификатор изделия обязателен");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Наименование изделия обязательно")
            .MaximumLength(300).WithMessage("Наименование не должно превышать 300 символов");

        RuleFor(x => x.Designation)
            .MaximumLength(100).WithMessage("Обозначение не должно превышать 100 символов");

        RuleFor(x => x.EquipmentType)
            .MaximumLength(200).WithMessage("Тип оборудования не должен превышать 200 символов");

        RuleFor(x => x.VersionNumberType)
            .MaximumLength(100).WithMessage("Тип номера версии не должен превышать 100 символов");

        RuleFor(x => x.Appearance)
            .MaximumLength(4000).WithMessage("Описание внешнего вида не должно превышать 4000 символов");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Описание не должно превышать 2000 символов");
    }
}
