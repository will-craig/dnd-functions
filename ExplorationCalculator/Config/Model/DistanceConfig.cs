using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator.Config.Model;

public sealed class DistanceConfig
{
    public required Dictionary<TravelPace, Dictionary<TravelPeriod, Distance>> Pace { get; init; }
    public required MapScale Map { get; init; }
}
