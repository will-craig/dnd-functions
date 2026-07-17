namespace ExplorationCalculator.Domain.Model;

public sealed class MapScale
{
    public int Square { get; init; }
    public int Miles { get; init; }

    public decimal MilesPerSquare => (decimal)Miles / Square;
}
