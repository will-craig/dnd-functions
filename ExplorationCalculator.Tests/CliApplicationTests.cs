using ExplorationCalculator.Cli;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Tests;

public sealed class CliApplicationTests
{
    [Fact]
    public void Roll_UsesInjectedRollService()
    {
        var roll = new FakeRollService();
        var (app, stdout) = Create(roll: roll);

        Assert.Equal(0, app.Run(["roll", "--dice", "D6", "--number", "2"]));
        Assert.Equal("2 2\n", stdout.ToString());
        Assert.Equal(2, roll.CallCount);
    }

    [Fact]
    public void Help_DoesNotInvokeFactories()
    {
        var travelCalls = 0;
        var eventCalls = 0;
        var (app, _) = Create(
            travel: () => { travelCalls++; throw new InvalidOperationException(); },
            eventService: () => { eventCalls++; throw new InvalidOperationException(); });

        Assert.Equal(0, app.Run(["--help"]));
        Assert.Equal(0, travelCalls);
        Assert.Equal(0, eventCalls);
    }

    [Fact]
    public void Travel_InvokesFactoryOncePerRun()
    {
        var calls = 0;
        var service = new FakeTravelService();
        var (app, _) = Create(travel: () => { calls++; return service; });

        Assert.Equal(0, app.Run(["travel", "miles", "--squares", "1"]));
        Assert.Equal(1, calls);
        Assert.Equal(0, app.Run(["travel", "miles", "--squares", "1"]));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void TravelFactory_IsInvokedAtExistingValidationPoint()
    {
        var calls = 0;
        var (app, _) = Create(travel: () => { calls++; return new FakeTravelService(); });

        Assert.Equal(1, app.Run(["travel", "distance", "--pace", "Normal"]));
        Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData("--squares", "-1")]
    [InlineData("--miles", "-1")]
    public void TravelTime_NegativeNullableDistanceFailsBeforeFactory(string option, string value)
    {
        var calls = 0;
        var (app, _) = Create(travel: () => { calls++; return new FakeTravelService(); });
        Assert.Equal(1, app.Run(["travel", "time", "--pace", "Normal", option, value]));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void TravelTime_FeetRequiresMilesEvenWhenZero()
    {
        var (app, _) = Create();
        Assert.Equal(1, app.Run(["travel", "time", "--pace", "Normal", "--squares", "1", "--feet", "0"]));
    }

    [Fact]
    public void NoArgumentsShowsGeneratedRootHelpWithoutInvokingFactories()
    {
        var travelCalls = 0; var eventCalls = 0;
        var (app, stdout) = Create(travel: () => { travelCalls++; throw new InvalidOperationException(); }, eventService: () => { eventCalls++; throw new InvalidOperationException(); });
        Assert.Equal(0, app.Run([]));
        Assert.Contains("Commands:", stdout.ToString());
        Assert.Contains("travel", stdout.ToString());
        Assert.Equal(0, travelCalls); Assert.Equal(0, eventCalls);
    }

    [Fact]
    public void EventFactoryError_IsReportedAsCliError()
    {
        var errors = new StringWriter();
        var output = new CliOutput(new StringWriter(), errors);
        var app = new CliApplication(output, new FakeRollService(), () => new FakeTravelService(), () => throw new InvalidOperationException("factory failed"));

        Assert.Equal(1, app.Run(["event", "weather", "generate"]));
        Assert.Contains("Error: factory failed", errors.ToString());
    }

    private static (CliApplication App, StringWriter Stdout) Create(
        FakeRollService? roll = null,
        Func<ITravelService>? travel = null,
        Func<IEventService>? eventService = null)
    {
        var stdout = new StringWriter();
        var output = new CliOutput(stdout, new StringWriter());
        return (new CliApplication(output, roll ?? new FakeRollService(), travel ?? (() => new FakeTravelService()), eventService ?? (() => new FakeEventService())), stdout);
    }

    private sealed class FakeRollService : IRollService
    {
        public int CallCount { get; private set; }
        public IEnumerable<int> RollDice(DiceType dice, int number) { CallCount += number; return Enumerable.Repeat(2, number); }
        public int RollDice(DiceType dice) { CallCount++; return 2; }
    }

    private sealed class FakeTravelService : ITravelService
    {
        public TravelDistance CalculateDistanceTraveled(TravelPace pace, int days = 0, int hours = 0, int minutes = 0) => new(1, 0);
        public decimal CalculateMilesTraveled(int squares) => 1;
        public TimeSpan CalculateTravelTime(TravelPace pace, int squares) => TimeSpan.FromHours(1);
        public TimeSpan CalculateTravelTime(TravelPace pace, int distanceMiles, int distanceFeet) => TimeSpan.FromHours(1);
    }

    private sealed class FakeEventService : IEventService
    {
        public Weather GenerateWeather(DiceModifier? diceModifier = null) => new() { Description = "weather", Effect = "effect" };
        public RandomEncounter GenerateEncounter(int? roll = null) => new() { Roll = roll ?? 1, Title = "title", Description = "description", PlayerInteractions = [], Outcomes = [] };
        public IList<Weather> GetWeather() => [GenerateWeather()];
        public IList<RandomEncounter> GetEncounters() => [GenerateEncounter()];
    }
}
