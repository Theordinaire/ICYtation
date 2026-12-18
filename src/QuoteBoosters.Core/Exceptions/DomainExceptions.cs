namespace QuoteBoosters.Core.Exceptions;

/// <summary>Erreur métier, traduite en ProblemDetails par l'API.</summary>
public abstract class DomainException(string title, string message) : Exception(message)
{
    /// <summary>Titre court et stable (affiché dans ProblemDetails.title).</summary>
    public string Title { get; } = title;

    /// <summary>Code machine, ex. "insufficient-coins".</summary>
    public abstract string Code { get; }
}

public sealed class NotFoundException(string message) : DomainException("Ressource introuvable", message)
{
    public override string Code => "not-found";
}

public sealed class InsufficientCoinsException(int required, int available)
    : DomainException("Solde insuffisant", $"Il faut {required} pièces, vous en avez {available}.")
{
    public int Required { get; } = required;
    public int Available { get; } = available;
    public override string Code => "insufficient-coins";
}

public sealed class NoQuotesAvailableException()
    : DomainException("Aucune citation disponible", "Aucune citation active n'est disponible dans une rareté tirable (poids > 0).")
{
    public override string Code => "no-quotes-available";
}

public sealed class DailyRewardNotAvailableException(DateTimeOffset nextAvailableAt)
    : DomainException("Récompense déjà réclamée", $"La prochaine récompense quotidienne sera disponible le {nextAvailableAt:u}.")
{
    public DateTimeOffset NextAvailableAt { get; } = nextAvailableAt;
    public override string Code => "daily-reward-not-available";
}

public sealed class InvalidSellQuantityException(string message) : DomainException("Revente impossible", message)
{
    public override string Code => "invalid-sell-quantity";
}

public sealed class ValidationException(string message) : DomainException("Données invalides", message)
{
    public override string Code => "validation";
}

public sealed class UsernameTakenException(string username)
    : DomainException("Pseudo déjà utilisé", $"Le pseudo « {username} » est déjà pris.")
{
    public override string Code => "username-taken";
}

public sealed class InvalidCredentialsException()
    : DomainException("Identifiants invalides", "Pseudo ou mot de passe incorrect.")
{
    public override string Code => "invalid-credentials";
}
