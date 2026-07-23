using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Tests;

public sealed class ConfigLoaderTests
{
    [Theory]
    [InlineData(0)] [InlineData(21)]
    public void Load_RejectsEncounterRollOutsideD20(int roll)
        => Assert.ThrowsAny<Exception>(() => LoadWithEvent($"{{\"Encounters\":[{Encounter(roll)}]}}"));

    [Fact]
    public void Load_RejectsDuplicateEncounterRolls()
        => Assert.Throws<InvalidOperationException>(() => LoadWithEvent($"{{\"Encounters\":[{Encounter(1)},{Encounter(1)}]}}"));

    [Theory]
    [InlineData("{\"Encounters\":null}")]
    [InlineData("{\"Encounters\":[null]}")]
    [InlineData("{\"Encounters\":[{\"Roll\":1,\"Description\":\"D\",\"PlayerInteractions\":[],\"Outcomes\":[]}]}")]
    [InlineData("{\"Encounters\":[{\"Roll\":1,\"Title\":\"T\",\"PlayerInteractions\":[],\"Outcomes\":[]}]}")]
    [InlineData("{\"Encounters\":[{\"Roll\":1,\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":null,\"Outcomes\":[]}]}")]
    [InlineData("{\"Encounters\":[{\"Roll\":1,\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":[null],\"Outcomes\":[]}]}")]
    [InlineData("{\"Encounters\":[{\"Roll\":1,\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":[],\"Outcomes\":[\" \"]}]}")]
    public void Load_RejectsMalformedEncounterIntegrity(string json)
        => Assert.ThrowsAny<Exception>(() => LoadWithEvent(json));

    [Fact]
    public void Load_AllowsEmptyInteractionAndOutcomeCollections()
    {
        var config = LoadWithEvent($"{{\"Encounters\":[{Encounter(1, "[]", "[]")}]}}");
        Assert.Empty(config.Event.Encounters[0].PlayerInteractions);
    }

    private static string Encounter(int roll, string interactions = "[\"I\"]", string outcomes = "[\"O\"]")
        => $"{{\"Roll\":{roll},\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":{interactions},\"Outcomes\":{outcomes}}}";

    private static ExplorationConfig LoadWithEvent(string json)
    {
        var source = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var directory = Directory.CreateTempSubdirectory("exploration-config-");
        try
        {
            File.Copy(Path.Combine(source, "distance.json"), Path.Combine(directory.FullName, "distance.json"));
            File.Copy(Path.Combine(source, "weather.json"), Path.Combine(directory.FullName, "weather.json"));
            File.WriteAllText(Path.Combine(directory.FullName, "event.json"), json);
            return new ConfigLoader(directory.FullName).Load();
        }
        finally { directory.Delete(true); }
    }
    [Fact]
    public void Load_ReturnsCompleteEncounterTableAndWeatherConfiguration()
    {
        var config = new ConfigLoader().Load();

        Assert.NotNull(config.Event);
        var encounters = config.Event.Encounters;

        Assert.Equal(20, encounters.Length);
        Assert.Equal(Enumerable.Range(1, 20), encounters.Select(encounter => encounter.Roll).Order());
        Assert.Equal(20, encounters.Select(encounter => encounter.Roll).Distinct().Count());
        Assert.Equal(20, encounters.Select(encounter => encounter.Title).Distinct(StringComparer.Ordinal).Count());

        foreach (var encounter in encounters)
        {
            Assert.False(string.IsNullOrWhiteSpace(encounter.Title), $"Roll {encounter.Roll} has no title.");
            Assert.False(string.IsNullOrWhiteSpace(encounter.Description), $"Roll {encounter.Roll} has no description.");
            Assert.NotNull(encounter.PlayerInteractions);
            Assert.NotNull(encounter.Outcomes);
            Assert.DoesNotContain(encounter.PlayerInteractions, string.IsNullOrWhiteSpace);
            Assert.DoesNotContain(encounter.Outcomes, string.IsNullOrWhiteSpace);
        }

        var first = Assert.Single(encounters, encounter => encounter.Roll == 1);
        Assert.Equal("Thunderous Omen of Talos - The Storm God's Verdict", first.Title);
        Assert.Contains("microsecond", first.Description);
        Assert.Contains(first.PlayerInteractions, interaction => interaction.Contains("Arcana", StringComparison.Ordinal));
        Assert.Contains(first.Outcomes, outcome => outcome.Contains("Talos approves", StringComparison.Ordinal));

        var last = Assert.Single(encounters, encounter => encounter.Roll == 20);
        Assert.Equal("A Peaceful Day - The Silence of Mercy", last.Title);
        Assert.Contains("wind softens", last.Description);
        Assert.Empty(last.PlayerInteractions);
        Assert.Contains(last.Outcomes, outcome => outcome.Contains("Weather roll", StringComparison.Ordinal));

        Assert.Equal(6, config.Weather.Count);
        Assert.Contains(WeatherType.Whiteout, config.Weather.Keys);
        Assert.Equal(0, config.Weather[WeatherType.ClearSkies].TravelModifier);
    }
}
