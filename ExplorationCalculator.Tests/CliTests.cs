using System.Diagnostics;

namespace ExplorationCalculator.Tests;

public class CliTests
{
    [Fact]
    public void NoArgumentsShowsHelpOnStdout()
    {
        var result = Run();
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Exploration Calculator", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void HelpFormsShowHelp(string option)
    {
        var result = Run(option);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Exploration Calculator", result.Stdout);
    }

    [Theory]
    [InlineData("roll --dice D6")]
    [InlineData("roll --dice=D6")]
    [InlineData("roll -d D6")]
    public void RollAcceptsSpaceEqualsAndShortForms(string arguments)
    {
        var result = Run(arguments);
        Assert.Equal(0, result.ExitCode);
        Assert.Matches("^[1-6](?: [1-6])*(?:\\r?\\n)?$", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Theory]
    [InlineData("travel miles --squares 2", "12 miles")]
    [InlineData("travel miles --squares=2", "12 miles")]
    [InlineData("travel distance --pace Normal --hours 1", "3 miles 0 feet")]
    [InlineData("travel distance --pace=Normal --hours=1", "3 miles 0 feet")]
    [InlineData("travel distance -p Normal --hours 1", "3 miles 0 feet")]
    [InlineData("travel time --pace Normal --miles 3", "0 days 1 hours 0 minutes")]
    public void TravelCommandsProduceGroupedOutput(string arguments, string expected)
    {
        var result = Run(arguments);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains(expected, result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public void WeatherModifierIsCaseInsensitive()
    {
        var result = Run("event weather generate --modifier advantage");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Description:", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Theory]
        [InlineData("event encounter generate --roll 7")]
        [InlineData("event encounter generate --roll=7")]
    public void EventGenerateSupportsDeterministicRoll(string arguments)
    {
        var result = Run(arguments);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Roll: 7", result.Stdout);
        Assert.Contains("Title:", result.Stdout);
        Assert.Contains("Description:", result.Stdout);
        Assert.Contains("Player Interactions:", result.Stdout);
        Assert.Contains("Outcomes:", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public void EventHelpShowsUsage()
    {
        var result = Run("event --help");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("weather", result.Stdout);
    }

    [Fact]
    public void EventGenerateWithoutRollProducesAConfiguredEncounter()
    {
        var result = Run("event encounter generate");

        Assert.Equal(0, result.ExitCode);
        Assert.Matches(@"(?m)^Roll: (?:[1-9]|1[0-9]|20)$", result.Stdout.TrimEnd());
        Assert.Contains("Title:", result.Stdout);
        Assert.Contains("Description:", result.Stdout);
        Assert.Contains("Player Interactions:", result.Stdout);
        Assert.Contains("Outcomes:", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Theory]
    [InlineData("travel time --pace Normal --squares 1 --feet 0")]
    [InlineData("travel time --pace Normal --squares -1")]
    [InlineData("travel time --pace Normal --miles -1")]
    public void TravelTimeRejectsInvalidOptionalDistances(string arguments)
    {
        var result = Run(arguments);
        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("Error:", result.Stderr);
    }

    [Fact]
    public void WeatherListPrintsAllConfiguredWeatherEntries()
    {
        var result = Run("event weather list");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(6, CountOccurrences(result.Stdout, "Description:"));
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public void EncounterListPrintsAllConfiguredEncounterEntries()
    {
        var result = Run("event encounter list");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(20, CountOccurrences(result.Stdout, "Title:"));
        Assert.Empty(result.Stderr);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("roll")]
    [InlineData("roll --dice D6 --unknown x")]
    [InlineData("roll --dice D6 --dice D8")]
    [InlineData("roll --dice D6 extra")]
        [InlineData("journey miles --squares 2")]
        [InlineData("weather generate --modifier advantage")]
        [InlineData("travel miles")]
        [InlineData("travel distance --pace Normal")]
        [InlineData("travel time --pace Normal --squares 1 --miles 1")]
        [InlineData("event encounter generate --roll 0")]
        [InlineData("event encounter generate --roll")]
        [InlineData("event encounter generate --unknown x")]
        [InlineData("event generate --roll 7")]
        [InlineData("roll --dice 6")]
        [InlineData("event weather generate --modifier 2")]
        [InlineData("travel distance --pace 1 --hours 1")]
    public void InvalidInputsReturnOneAndWriteError(string arguments)
    {
        var result = Run(arguments);
        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("Error:", result.Stderr);
    }

    [Theory]
    [InlineData("travel --help")]
    [InlineData("event --help")]
    [InlineData("travel DISTANCE --help")]
    [InlineData("event ENCOUNTER generate --help")]
    public void GroupHelpShowsUsage(string arguments)
    {
        var result = Run(arguments);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Usage:", result.Stdout);
    }

    [Fact]
    public void AssemblyNameIsExploration()
    {
        Assert.Equal("exploration", typeof(ExplorationCalculator.Services.TravelService).Assembly.GetName().Name);
    }

    private static ProcessResult Run(string arguments = "")
    {
        var project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../ExplorationCalculator/ExplorationCalculator.csproj"));
        var configuration = Directory.GetParent(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))?.Name == "Release" ? "Release" : "Debug";
        var psi = new ProcessStartInfo("dotnet", $"run --no-build --configuration {configuration} --project \"{project}\" -- {arguments}")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(project)!
        };
        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return new(process.ExitCode, stdout, stderr);
    }

    private static int CountOccurrences(string text, string value)
        => text.Split(value, StringSplitOptions.None).Length - 1;

    private sealed record ProcessResult(int ExitCode, string Stdout, string Stderr);
}
