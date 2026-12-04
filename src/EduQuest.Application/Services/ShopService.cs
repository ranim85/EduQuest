using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Catalog;

namespace EduQuest.Application.Services;

public interface IShopService
{
    Task<ShopDto> GetShopAsync(Guid accountId, Guid playerId, CancellationToken ct);
    Task<PurchaseResultDto> PurchaseAsync(Guid accountId, Guid playerId, PurchaseRequest request, CancellationToken ct);
    Task<PurchaseResultDto> EquipAsync(Guid accountId, Guid playerId, EquipRequest request, CancellationToken ct);
    Task<PurchaseResultDto> UnequipAsync(Guid accountId, Guid playerId, UnequipRequest request, CancellationToken ct);
}

public sealed class ShopService(IPlayerRepository players, IUnitOfWork uow, IClock clock) : IShopService
{
    public async Task<ShopDto> GetShopAsync(Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var items = AccessoryCatalog.Items
            .OrderBy(i => i.Slot).ThenBy(i => i.RequiredLevel).ThenBy(i => i.Price)
            .Select(i => i.ToShopItem(player))
            .ToList();
        return new ShopDto(player.Coins, player.Level, items);
    }

    public async Task<PurchaseResultDto> PurchaseAsync(Guid accountId, Guid playerId, PurchaseRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var item = AccessoryCatalog.Find(request.Code) ?? throw new NotFoundException("accessory");
        var achievements = player.Purchase(item, clock.UtcNow);
        await uow.SaveChangesAsync(ct);
        return new PurchaseResultDto(player.Coins, player.EquippedDtos(), achievements.ToDtos(player));
    }

    public async Task<PurchaseResultDto> EquipAsync(Guid accountId, Guid playerId, EquipRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var item = AccessoryCatalog.Find(request.Code) ?? throw new NotFoundException("accessory");
        player.Equip(item);
        await uow.SaveChangesAsync(ct);
        return new PurchaseResultDto(player.Coins, player.EquippedDtos(), []);
    }

    public async Task<PurchaseResultDto> UnequipAsync(Guid accountId, Guid playerId, UnequipRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        player.Unequip(request.Slot.ToDomain());
        await uow.SaveChangesAsync(ct);
        return new PurchaseResultDto(player.Coins, player.EquippedDtos(), []);
    }
}
