namespace QuoteBoosters.Core.Abstractions;

/// <summary>Source d'aléatoire isolée pour pouvoir tester le tirage de façon déterministe.</summary>
public interface IRandomProvider
{
    /// <summary>Renvoie un entier dans [0, maxExclusive).</summary>
    int Next(int maxExclusive);
}

/// <summary>Implémentation par défaut, thread-safe.</summary>
public sealed class SystemRandomProvider : IRandomProvider
{
    public int Next(int maxExclusive) => Random.Shared.Next(maxExclusive);
}
