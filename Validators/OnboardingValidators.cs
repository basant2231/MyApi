using FluentValidation;
using MyApi.Models.DTOs;

namespace MyApi.Validators;

public class SelectCategoryRequestValidator : AbstractValidator<SelectCategoryRequest>
{
    public SelectCategoryRequestValidator()
    {
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("CategoryId must be a positive integer.");
    }
}
