namespace ExplorationCalculator.Domain.Model;

public sealed class RandomEncounter
{
    public int Roll { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string[] PlayerInteractions { get; init; }
    public required string[] Outcomes { get; init; }
}
