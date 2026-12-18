using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteBoosters.Api.Dtos;
using QuoteBoosters.Core.Abstractions;

namespace QuoteBoosters.Api.Controllers;

[Authorize]
[Route("api/history")]
public sealed class HistoryController(IHistoryRepository history) : ApiControllerBase
{
    public const int MaxPageSize = 50;

    /// <summary>Mes dernières ouvertures de boosters, paginées (les plus récentes d'abord).</summary>
    [HttpGet]
    public async Task<HistoryPageResponse> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await history.GetPageAsync(CurrentUserId, page, pageSize, ct);
        var dtos = items.Select(o => new HistoryItemDto(
                o.Id,
                o.BoosterTypeId,
                o.BoosterType?.Name ?? $"Booster {o.BoosterTypeId}",
                o.PricePaid,
                o.OpenedAt,
                o.Cards.OrderBy(c => c.Position)
                    .Select(c => new HistoryCardDto(c.QuoteId, c.Quote!.Text, c.Quote.Author, RarityDto.From(c.Quote.Rarity!), c.WasNew))
                    .ToList()))
            .ToList();
        return new HistoryPageResponse(page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize), dtos);
    }
}
