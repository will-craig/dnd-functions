using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator.Config.Model;

public class EventConfig
{
    public required RandomEncounter[] Encounters { get; init; }
}
