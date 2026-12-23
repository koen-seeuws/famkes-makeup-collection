using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;

namespace FamkesMakeupCollection.Application.Validation.Validators.DeleteProduct;

public sealed class DeleteProductCommandInputValidator : CommandInputValidatorBase<DeleteProductCommand>
{
    public DeleteProductCommandInputValidator()
    {
        RuleFor(c => c.Key).ItemKey();
    }
}
