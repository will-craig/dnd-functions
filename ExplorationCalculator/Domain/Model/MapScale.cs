using System.ComponentModel.DataAnnotations;

namespace ExplorationCalculator.Domain.Model;

public sealed class MapScale
{
    [Range(0, int.MaxValue)]
    public required int Square { get; init; }
    [Range(0, int.MaxValue)]
    public required int Miles { get; init; }

    public decimal MilesPerSquare => (decimal)Miles / Square;
}
