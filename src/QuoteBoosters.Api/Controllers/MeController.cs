using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteBoosters.Api.Dtos;
using QuoteBoosters.Core;
using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Exceptions;
using QuoteBoosters.Core.Services;

namespace QuoteBoosters.Api.Controllers;

[Authorize]
[Route("api/me")]
public sealed class MeController(IUserRepository users, WalletService wallet, CurrencyOptions currency) : ApiControllerBase
{
    /// <summary>Profil et solde de l'utilisateur connecté.</summary>
    [HttpGet]
    public async Task<ActionResult<MeResponse>> Get(CancellationToken ct)
    {
        var user = await users.GetByIdAsync(CurrentUserId, ct)
            ?? throw new NotFoundException("Utilisateur introuvable.");
        return new MeResponse(
            user.Id,
            user.Username,
            user.Coins,
            user.CreatedAt,
            user.LastDailyRewardAt,
            wallet.GetNextDailyRewardAt(user),
            wallet.CanClaimDailyReward(user),
            currency.DailyReward);
    }

    /// <summary>Réclame la récompense quotidienne (une fois toutes les 24 h).</summary>
    [HttpPost("daily-reward")]
    [ProducesResponseType<DailyRewardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DailyRewardResponse>> ClaimDailyReward(CancellationToken ct)
    {
        var result = await wallet.ClaimDailyRewardAsync(CurrentUserId, ct);
        return new DailyRewardResponse(result.Reward, result.Coins, result.NextAvailableAt);
    }
}
