using FluentValidation;

namespace Monetra.Application.Commands.Categories;

public class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator() => CategoryRules.ApplyName(this, c => c.Name);
}
