namespace ExplorationCalculator.Domain.Model;

/// <summary>
/// Represents a traveled distance as whole miles and a remaining number of feet.
/// </summary>
/// <param name="Miles">The whole-mile component of the distance.</param>
/// <param name="Feet">The remaining feet component, from zero through 5,279.</param>
public readonly record struct TravelDistance(long Miles, int Feet);
