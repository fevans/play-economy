using FluentValidation;
using MediatR;
using Play.Catalog.Service.Entities;
using Play.Catalog.Service.Repositories;

namespace Play.Catalog.Service.Features.Items;

// Features/Items/CreateItem.cs (contracts only, for now)
public static class CreateItem
{
    public sealed record Command(
        string Name,
        string? Description,
        decimal Price
    ) : IRequest<Result>;

    public sealed record Result(
        Guid Id,
        string Name,
        string? Description,
        decimal Price,
        DateTimeOffset CreatedDate
    );

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Price).GreaterThan(0);
        }
    }

    internal sealed class Handler(IRepository<Item> repository) : IRequestHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var item = new Item
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                CreatedDate = DateTimeOffset.UtcNow
            };

            await repository.CreateAsync(item, cancellationToken);

            return new Result(item.Id, item.Name, item.Description, item.Price, item.CreatedDate);
        }
    }

}