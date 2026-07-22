using System.ComponentModel.DataAnnotations;

namespace ExplorationCalculator.Domain.Model;

public sealed class Distance
{
    [Range(0, int.MaxValue)]
    public required int Amount { get; init; }
    public required string Description { get; init; }
}
