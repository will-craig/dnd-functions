using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Tests;

public sealed class ConfigLoaderTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("21")]
    public void Load_RejectsOutOfRangeEncounterRoll(string roll)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => LoadWithEvent($"{{\"Encounters\":[{{\"Roll\":{roll},\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":[\"I\"],\"Outcomes\":[\"O\"]}}]}}"));
        Assert.Contains("between 1 and 20", exception.Message);
    }

    [Fact]
    public void Load_RejectsDuplicateEncounterRolls()
    {
        var json = "{\"Encounters\":[{\"Roll\":1,\"Title\":\"A\",\"Description\":\"D\",\"PlayerInteractions\":[\"I\"],\"Outcomes\":[\"O\"]},{\"Roll\":1,\"Title\":\"B\",\"Description\":\"D\",\"PlayerInteractions\":[\"I\"],\"Outcomes\":[\"O\"]}]}";
        var exception = Assert.Throws<InvalidOperationException>(() => LoadWithEvent(json));
        Assert.Contains("duplicate roll 1", exception.Message);
    }

    [Fact]
    public void Load_RejectsMissingEncounterText()
    {
        var json = "{\"Encounters\":[{\"Roll\":1,\"Title\":\" \",\"Description\":\"D\",\"PlayerInteractions\":[\"I\"],\"Outcomes\":[\"O\"]}]}";
        var exception = Assert.Throws<InvalidOperationException>(() => LoadWithEvent(json));
        Assert.Contains("requires title and description", exception.Message);
    }

    [Theory]
    [InlineData("PlayerInteractions", "null")]
    [InlineData("Outcomes", "null")]
    public void Load_RejectsMissingEncounterCollections(string field, string value)
    {
        var interactions = field == "PlayerInteractions" ? value : "[\"I\"]";
        var outcomes = field == "Outcomes" ? value : "[\"O\"]";
        var json = $"{{\"Encounters\":[{{\"Roll\":1,\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":{interactions},\"Outcomes\":{outcomes}}}]}}";

        var exception = Assert.Throws<InvalidOperationException>(() => LoadWithEvent(json));

        Assert.Contains("requires non-empty player interactions and outcomes", exception.Message);
    }

    [Fact]
    public void Load_AllowsEmptyEncounterCollections()
    {
        var config = LoadWithEvent("{\"Encounters\":[{\"Roll\":1,\"Title\":\"T\",\"Description\":\"D\",\"PlayerInteractions\":[],\"Outcomes\":[]}]}");

        var encounter = Assert.Single(config.Event.Encounters);
        Assert.Empty(encounter.PlayerInteractions);
        Assert.Empty(encounter.Outcomes);
    }

    private static ExplorationConfig LoadWithEvent(string eventJson)
    {
        var source = Path.Combine(AppContext.BaseDirectory, "Config");
        var directory = Directory.CreateTempSubdirectory("exploration-config-");
        try
        {
            foreach (var name in new[] { "distance.json", "weather.json" }) File.Copy(Path.Combine(source, name), Path.Combine(directory.FullName, name));
            File.WriteAllText(Path.Combine(directory.FullName, "event.json"), eventJson);
            return new ConfigLoader(directory.FullName).Load();
        }
        finally { directory.Delete(true); }
    }
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Load_UsesDefaultConfigDirectoryWhenPathIsMissing(string? configDirectory)
    {
        var config = new ConfigLoader(configDirectory).Load();

        Assert.Equal(6, config.Weather.Count);
        Assert.Equal(20, config.Event.Encounters.Length);
        Assert.Equal(6, config.Distance.Map.Miles);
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
