using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteBoosters.Api.Dtos;
using QuoteBoosters.Core.Services;

namespace QuoteBoosters.Api.Controllers;

[Authorize]
[Route("api/collection")]
public sealed class CollectionController(CollectionService collection) : ApiControllerBase
{
    /// <summary>Ma collection : toutes les citations, quantités et progression par rareté.</summary>
    [HttpGet]
    public async Task<CollectionResponse> Get(CancellationToken ct)
    {
        var view = await collection.GetAsync(CurrentUserId, ct);
        var quotes = view.Entries
            .Select(e => new CollectionQuoteDto(
                e.Quote.Id, e.Quote.Text, e.Quote.Author, e.Rarity.Id, e.Quote.IsActive,
                e.Quantity, e.Quantity > 0, Math.Max(0, e.Quantity - 1), e.FirstObtainedAt))
            .ToList();
        var rarities = view.Progress
            .Select(p => new RarityProgressDto(p.Rarity.Id, p.Rarity.Name, p.Rarity.ColorHex, p.Rarity.SortOrder,
                p.Rarity.SellValue, p.Owned, p.Total))
            .ToList();
        return new CollectionResponse(rarities.Sum(r => r.Owned), rarities.Sum(r => r.Total), rarities, quotes);
    }

    /// <summary>Revend des doublons d'une citation (il reste toujours au moins 1 exemplaire).</summary>
    /// <param name="quoteId">Citation à revendre.</param>
    /// <param name="quantity">Nombre d'exemplaires à revendre (1 par défaut).</param>
    /// <param name="ct"></param>
    [HttpPost("{quoteId:int}/sell")]
    [ProducesResponseType<SellResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SellResponse>> Sell(int quoteId, [FromQuery] int quantity = 1, CancellationToken ct = default)
    {
        var r = await collection.SellDuplicatesAsync(CurrentUserId, quoteId, quantity, ct);
        return new SellResponse(r.QuoteId, r.SoldQuantity, r.CoinsEarned, r.RemainingQuantity, r.Coins);
    }
}
