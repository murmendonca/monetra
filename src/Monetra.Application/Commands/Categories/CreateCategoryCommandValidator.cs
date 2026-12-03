using FluentValidation;

namespace Monetra.Application.Commands.Categories;

public class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator() => CategoryRules.ApplyName(this, c => c.Name);
}
