using Microsoft.AspNetCore.Mvc;
using QuoteBoosters.Api.Dtos;
using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Drawing;

namespace QuoteBoosters.Api.Controllers;

[Route("api/rarities")]
public sealed class RaritiesController(ICatalogRepository catalog) : ApiControllerBase
{
    /// <summary>Taux de drop réels (en %) de chaque rareté, calculés à partir des poids. Public.</summary>
    [HttpGet("drop-rates")]
    public async Task<IReadOnlyList<DropRateDto>> GetDropRates(CancellationToken ct)
    {
        var rates = DropRateCalculator.Compute(await catalog.GetRaritiesAsync(ct), await catalog.GetActiveQuotesAsync(ct));
        return rates
            .Select(r => new DropRateDto(r.Rarity.Id, r.Rarity.Name, r.Rarity.ColorHex, r.Rarity.SortOrder,
                r.Rarity.DropWeight, r.ActiveQuoteCount, r.IsDrawable, Math.Round(r.Percentage, 2)))
            .ToList();
    }
}
