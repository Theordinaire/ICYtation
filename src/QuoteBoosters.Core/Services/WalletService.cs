using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Core.Exceptions;

namespace QuoteBoosters.Core.Services;

public sealed record DailyRewardResult(int Reward, int Coins, DateTimeOffset NextAvailableAt);

/// <summary>Monnaie : récompense quotidienne.</summary>
public sealed class WalletService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    CurrencyOptions currency,
    TimeProvider clock)
{
    /// <summary>Date à partir de laquelle la récompense est réclamable (null = tout de suite).</summary>
    public DateTimeOffset? GetNextDailyRewardAt(User user)
        => user.LastDailyRewardAt is { } last ? last + currency.DailyRewardCooldown : null;

    public bool CanClaimDailyReward(User user)
        => GetNextDailyRewardAt(user) is not { } next || clock.GetUtcNow() >= next;

    public async Task<DailyRewardResult> ClaimDailyRewardAsync(int userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("Utilisateur introuvable.");
        var now = clock.GetUtcNow();

        if (GetNextDailyRewardAt(user) is { } next && now < next)
            throw new DailyRewardNotAvailableException(next);

        user.Coins += currency.DailyReward;
        user.LastDailyRewardAt = now;
        await unitOfWork.SaveChangesAsync(ct);

        return new DailyRewardResult(currency.DailyReward, user.Coins, now + currency.DailyRewardCooldown);
    }
}
