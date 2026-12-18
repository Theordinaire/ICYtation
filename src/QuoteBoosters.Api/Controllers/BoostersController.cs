using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteBoosters.Api.Dtos;
using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Services;

namespace QuoteBoosters.Api.Controllers;

[Route("api/boosters")]
public sealed class BoostersController(ICatalogRepository catalog, BoosterService boosters) : ApiControllerBase
{
    /// <summary>Types de boosters disponibles.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IReadOnlyList<BoosterTypeDto>> GetAll(CancellationToken ct)
        => (await catalog.GetActiveBoosterTypesAsync(ct)).Select(BoosterTypeDto.From).ToList();

    /// <summary>Ouvre un booster : débite le prix et ajoute les cartes tirées à la collection.</summary>
    [Authorize]
    [HttpPost("{id:int}/open")]
    [ProducesResponseType<OpenBoosterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OpenBoosterResponse>> Open(int id, CancellationToken ct)
    {
        var result = await boosters.OpenAsync(CurrentUserId, id, ct);
        return new OpenBoosterResponse(
            result.OpeningId,
            BoosterTypeDto.From(result.BoosterType),
            result.OpenedAt,
            result.CoinsAfter,
            result.Cards
                .Select(c => new CardDto(c.Quote.Id, c.Quote.Text, c.Quote.Author, RarityDto.From(c.Rarity), c.IsNew, c.QuantityOwned))
                .ToList());
    }
}
