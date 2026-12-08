using FluentValidation;

namespace Shop.Application.Carts;

public static class CartLimits
{
    public const int MaxQuantity = 99;
    public const int MaxLines = 100;
}

public class CartLineRequestValidator : AbstractValidator<CartLineRequest>
{
    public CartLineRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, CartLimits.MaxQuantity);
    }
}

public class SetCartQuantityRequestValidator : AbstractValidator<SetCartQuantityRequest>
{
    public SetCartQuantityRequestValidator()
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, CartLimits.MaxQuantity);
    }
}

public class CartLinesValidator : AbstractValidator<List<CartLineRequest>>
{
    public CartLinesValidator()
    {
        RuleFor(x => x).NotNull().Must(x => x.Count <= CartLimits.MaxLines)
            .WithMessage($"A cart can have at most {CartLimits.MaxLines} lines.");
        RuleForEach(x => x).SetValidator(new CartLineRequestValidator());
    }
}
