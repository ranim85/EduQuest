using EduQuest.Application.Services;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Controllers;

/// <summary>Accessory shop and wardrobe: spend earned coins, equip/unequip items.</summary>
[Route("api/players/{playerId:guid}/shop")]
public sealed class ShopController(IShopService shop) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ShopDto>> Get(Guid playerId, CancellationToken ct) =>
        Ok(await shop.GetShopAsync(AccountId, playerId, ct));

    [HttpPost("purchase")]
    public async Task<ActionResult<PurchaseResultDto>> Purchase(Guid playerId, PurchaseRequest request, CancellationToken ct) =>
        Ok(await shop.PurchaseAsync(AccountId, playerId, request, ct));

    [HttpPost("equip")]
    public async Task<ActionResult<PurchaseResultDto>> Equip(Guid playerId, EquipRequest request, CancellationToken ct) =>
        Ok(await shop.EquipAsync(AccountId, playerId, request, ct));

    [HttpPost("unequip")]
    public async Task<ActionResult<PurchaseResultDto>> Unequip(Guid playerId, UnequipRequest request, CancellationToken ct) =>
        Ok(await shop.UnequipAsync(AccountId, playerId, request, ct));
}
