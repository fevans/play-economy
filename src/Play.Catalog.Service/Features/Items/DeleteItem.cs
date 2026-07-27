// Features/Items/DeleteItem.cs
using MediatR;
using Play.Catalog.Service.Entities;
using Play.Catalog.Service.Repositories;

namespace Play.Catalog.Service.Features.Items;

public static class DeleteItem
{
    public sealed record Command(Guid Id) : IRequest<bool>;

    internal sealed class Handler(IRepository<Item> repository) : IRequestHandler<Command, bool>
    {
        public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
        {
            var existing = await repository.GetAsync(request.Id, cancellationToken);
            if (existing is null) return false;

            await repository.DeleteAsync(request.Id, cancellationToken);
            return true;
        }
    }
}