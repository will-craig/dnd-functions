using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator.Services;

public interface IEventService
{
    Weather GenerateWeather(DiceModifier? diceModifier = null);
    IList<Weather> GetWeather();
    RandomEncounter GenerateEncounter(int? roll = null);
    IList<RandomEncounter> GetEncounters();
}

public class EventService(WeatherConfig weather, EventConfig eventConfig, IRollService rollService)
    : IEventService
{
    public Weather GenerateWeather(DiceModifier? diceModifier = null)
    {
        var roll = rollService.RollDice(DiceType.D6);
        if (diceModifier is DiceModifier.Advantage or DiceModifier.Disadvantage) { var second = rollService.RollDice(DiceType.D6); roll = diceModifier == DiceModifier.Advantage ? Math.Max(roll, second) : Math.Min(roll, second); }
        if (!weather.TryGetValue((WeatherType)roll, out var value)) throw new InvalidOperationException($"No weather configured for roll {roll}."); return value;
    }

    public IList<Weather> GetWeather() => [.. weather.Values];


    public RandomEncounter GenerateEncounter(int? roll = null)
    {
        var selectedRoll = roll ?? rollService.RollDice(DiceType.D20);
        if (selectedRoll is < 1 or > 20) throw new ArgumentOutOfRangeException(nameof(roll), "Encounter roll must be between 1 and 20.");
        return eventConfig.Encounters.FirstOrDefault(x => x.Roll == selectedRoll) ?? throw new InvalidOperationException($"No encounter configured for roll {selectedRoll}.");
    }

    public IList<RandomEncounter> GetEncounters() => [.. eventConfig.Encounters];
}
