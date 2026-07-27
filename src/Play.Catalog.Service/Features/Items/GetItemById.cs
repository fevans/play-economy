// Features/Items/GetItemById.cs
using MediatR;
using Play.Catalog.Service.Entities;
using Play.Catalog.Service.Repositories;

namespace Play.Catalog.Service.Features.Items;

public static class GetItemById
{
    public sealed record Query(Guid Id) : IRequest<Result?>;

    public sealed record Result(Guid Id, string Name, string? Description, decimal Price, DateTimeOffset CreatedDate);

    internal sealed class Handler(IRepository<Item> repository) : IRequestHandler<Query, Result?>
    {
        public async Task<Result?> Handle(Query request, CancellationToken cancellationToken)
        {
            var item = await repository.GetAsync(request.Id, cancellationToken);

            return item is null
                ? null
                : new Result(item.Id, item.Name, item.Description, item.Price, item.CreatedDate);
        }
    }
}