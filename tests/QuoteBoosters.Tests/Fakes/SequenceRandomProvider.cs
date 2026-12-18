using QuoteBoosters.Core.Abstractions;

namespace QuoteBoosters.Tests.Fakes;

/// <summary>Renvoie des valeurs prédéfinies, dans l'ordre (aléatoire simulé).</summary>
public sealed class SequenceRandomProvider(params int[] values) : IRandomProvider
{
    private readonly Queue<int> _values = new(values);
    public List<int> RequestedMaxValues { get; } = new();

    public int Next(int maxExclusive)
    {
        RequestedMaxValues.Add(maxExclusive);
        var value = _values.Count > 0 ? _values.Dequeue() : 0;
        if (value < 0 || value >= maxExclusive)
            throw new InvalidOperationException($"Valeur simulée {value} hors de [0, {maxExclusive}).");
        return value;
    }
}

/// <summary>Aléatoire réel mais à graine fixe : tests statistiques reproductibles.</summary>
public sealed class SeededRandomProvider(int seed) : IRandomProvider
{
    private readonly Random _random = new(seed);
    public int Next(int maxExclusive) => _random.Next(maxExclusive);
}
