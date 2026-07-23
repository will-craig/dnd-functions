using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Tests;

public class EventServiceTests
{
    [Fact] public void GenerateWeather_SelectsModifierRolls() { var roller = new SequenceRollService(2, 6, 1, 6); var weather = new WeatherConfig { [WeatherType.ClearSkies] = new() { Description = "clear", Effect = "" }, [WeatherType.Whiteout] = new() { Description = "white", Effect = "" } }; var service = new EventService(weather, new EventConfig { Encounters = [] }, roller); Assert.Equal("clear", service.GenerateWeather(DiceModifier.Advantage).Description); Assert.Equal("white", service.GenerateWeather(DiceModifier.Disadvantage).Description); Assert.Equal(4, roller.Calls); }
    [Fact] public void GenerateEncounter_UsesConfiguredRollWithoutRolling() { var roller = new SequenceRollService(9); var encounter = Encounter(7); var result = new EventService(new(), new EventConfig { Encounters = [encounter] }, roller).GenerateEncounter(7); Assert.Same(encounter, result); Assert.Equal(0, roller.Calls); }
    [Fact] public void GenerateEncounter_RollsD20WhenNoOverride() { var roller = new SequenceRollService(7); var encounter = Encounter(7); var result = new EventService(new(), new EventConfig { Encounters = [encounter] }, roller).GenerateEncounter(); Assert.Same(encounter, result); Assert.Equal(1, roller.Calls); Assert.Equal(DiceType.D20, roller.LastDice); }
    [Theory] [InlineData(0)] [InlineData(21)] public void GenerateEncounter_RejectsOutOfRangeRoll(int roll) => Assert.Contains("between 1 and 20", Assert.Throws<ArgumentOutOfRangeException>(() => Service().GenerateEncounter(roll)).Message);
    [Fact] public void GenerateEncounter_ThrowsWhenRollIsNotConfigured() => Assert.Contains("No encounter configured for roll 7", Assert.Throws<InvalidOperationException>(() => Service().GenerateEncounter(7)).Message);
    [Fact] public void GetWeather_ReturnsConfiguredWeather() { var weather = new WeatherConfig { [WeatherType.ClearSkies] = new() { Description = "clear", Effect = "effect" } }; Assert.Single(new EventService(weather, new EventConfig { Encounters = [] }, new SequenceRollService(1)).GetWeather()); }
    [Fact] public void GetEncounters_ReturnsConfiguredEncounters() { var encounter = Encounter(7); Assert.Same(encounter, Assert.Single(new EventService(new(), new EventConfig { Encounters = [encounter] }, new SequenceRollService(1)).GetEncounters())); }
    private static EventService Service() => new(new(), new EventConfig { Encounters = [] }, new SequenceRollService(1));
    private static RandomEncounter Encounter(int roll) => new() { Roll = roll, Title = "Seven", Description = "A test", PlayerInteractions = ["Talk"], Outcomes = ["Success"] };
    private sealed class SequenceRollService(params int[] rolls) : IRollService { private int _index; public int Calls => _index; public DiceType LastDice { get; private set; } public IEnumerable<int> RollDice(DiceType dice, int number) => Enumerable.Repeat(RollDice(dice), number); public int RollDice(DiceType dice) { LastDice = dice; return rolls[_index++]; } }
}
