// Features/Items/GetItems.cs
using MediatR;
using Play.Catalog.Service.Entities;
using Play.Catalog.Service.Repositories;

namespace Play.Catalog.Service.Features.Items;

public static class GetItems
{
    public sealed record Query : IRequest<IReadOnlyCollection<Result>>;

    public sealed record Result(Guid Id, string Name, string? Description, decimal Price, DateTimeOffset CreatedDate);

    internal sealed class Handler(IRepository<Item> repository)
        : IRequestHandler<Query, IReadOnlyCollection<Result>>
    {
        public async Task<IReadOnlyCollection<Result>> Handle(Query request, CancellationToken cancellationToken)
        {
            var items = await repository.GetAllAsync(cancellationToken);

            return items
                .Select(i => new Result(i.Id, i.Name, i.Description, i.Price, i.CreatedDate))
                .ToList();
        }
    }
}