using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Core.Exceptions;

namespace QuoteBoosters.Core.Services;

public sealed class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    CurrencyOptions currency,
    TimeProvider clock)
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 32;
    public const int PasswordMinLength = 6;

    public async Task<User> RegisterAsync(string username, string password, CancellationToken ct = default)
    {
        username = (username ?? string.Empty).Trim();
        if (username.Length is < UsernameMinLength or > UsernameMaxLength)
            throw new ValidationException($"Le pseudo doit contenir entre {UsernameMinLength} et {UsernameMaxLength} caractères.");
        if (string.IsNullOrEmpty(password) || password.Length < PasswordMinLength)
            throw new ValidationException($"Le mot de passe doit contenir au moins {PasswordMinLength} caractères.");
        if (await users.UsernameExistsAsync(username, ct))
            throw new UsernameTakenException(username);

        var user = new User
        {
            Username = username,
            PasswordHash = hasher.Hash(password),
            Coins = currency.StartingCoins,
            CreatedAt = clock.GetUtcNow(),
        };
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);
        return user;
    }

    public async Task<User> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var user = await users.GetByUsernameAsync((username ?? string.Empty).Trim(), ct);
        if (user is null || string.IsNullOrEmpty(password) || !hasher.Verify(password, user.PasswordHash))
            throw new InvalidCredentialsException();
        return user;
    }
}
