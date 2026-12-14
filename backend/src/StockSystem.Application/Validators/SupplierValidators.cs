using System.Linq.Expressions;
using FluentValidation;
using StockSystem.Application.DTOs.Supplier;

namespace StockSystem.Application.Validators;

public class CreateSupplierValidator : AbstractValidator<CreateSupplierDto>
{
    public CreateSupplierValidator()
    {
        this.AddSupplierRules(x => x.Name, x => x.ContactName, x => x.Email, x => x.Phone, x => x.Address);
    }
}

public class UpdateSupplierValidator : AbstractValidator<UpdateSupplierDto>
{
    public UpdateSupplierValidator()
    {
        this.AddSupplierRules(x => x.Name, x => x.ContactName, x => x.Email, x => x.Phone, x => x.Address);
    }
}

/// <summary>Create and update share the same field rules; the lengths mirror the database columns.</summary>
internal static class SupplierRules
{
    public static void AddSupplierRules<T>(
        this AbstractValidator<T> validator,
        Expression<Func<T, string>> name,
        Expression<Func<T, string>> contactName,
        Expression<Func<T, string>> email,
        Expression<Func<T, string>> phone,
        Expression<Func<T, string>> address)
    {
        validator.RuleFor(name)
            .NotEmpty().WithMessage("Company name is required")
            .MaximumLength(200).WithMessage("Company name cannot exceed 200 characters");

        validator.RuleFor(contactName)
            .NotEmpty().WithMessage("Contact name is required")
            .MaximumLength(200).WithMessage("Contact name cannot exceed 200 characters");

        validator.RuleFor(email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(200).WithMessage("Email cannot exceed 200 characters");

        validator.RuleFor(phone)
            .MaximumLength(50).WithMessage("Phone cannot exceed 50 characters");

        validator.RuleFor(address)
            .MaximumLength(500).WithMessage("Address cannot exceed 500 characters");
    }
}
