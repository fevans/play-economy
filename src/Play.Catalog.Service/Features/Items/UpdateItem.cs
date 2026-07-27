// Features/Items/UpdateItem.cs
using FluentValidation;
using MediatR;
using Play.Catalog.Service.Entities;
using Play.Catalog.Service.Repositories;

namespace Play.Catalog.Service.Features.Items;

public static class UpdateItem
{
    public sealed record Command(Guid Id, string Name, string? Description, decimal Price) : IRequest<bool>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Price).GreaterThan(0);
        }
    }

    internal sealed class Handler(IRepository<Item> repository) : IRequestHandler<Command, bool>
    {
        public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
        {
            var existing = await repository.GetAsync(request.Id, cancellationToken);
            if (existing is null) return false;

            existing.Name = request.Name;
            existing.Description = request.Description;
            existing.Price = request.Price;

            await repository.UpdateAsync(existing, cancellationToken);
            return true;
        }
    }
}