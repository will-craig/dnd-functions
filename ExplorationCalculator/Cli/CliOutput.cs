using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator;

internal sealed class CliOutput(TextWriter stdout, TextWriter stderr)
{


    public void Error(string message) => stderr.WriteLine($"Error: {message}");
    public void UnknownCommand(string command) => Error($"Unknown command '{command}'.");
    public void Rolls(IEnumerable<int> rolls) => stdout.WriteLine(string.Join(" ", rolls));
    public void Miles(decimal miles) => stdout.WriteLine($"{miles:0.##} miles");
    public void Distance(TravelDistance distance) => stdout.WriteLine($"{distance.Miles} miles {distance.Feet} feet");
    public void Time(TimeSpan time) => stdout.WriteLine($"{time.Days} days {time.Hours} hours {time.Minutes} minutes");
    public void Weather(Weather weather)
    {
        stdout.WriteLine($"Description: {weather.Description}");
        stdout.WriteLine($"Effect: {weather.Effect}");
        stdout.WriteLine($"Travel Modifier: {weather.TravelModifier}");
    }
    public void Encounter(RandomEncounter encounter)
    {
        stdout.WriteLine($"Roll: {encounter.Roll}");
        stdout.WriteLine($"Title: {encounter.Title}");
        stdout.WriteLine($"Description: {encounter.Description}");
        stdout.WriteLine("Player Interactions:");
        foreach (var interaction in encounter.PlayerInteractions) stdout.WriteLine($"- {interaction}");
        stdout.WriteLine("Outcomes:");
        foreach (var outcome in encounter.Outcomes) stdout.WriteLine($"- {outcome}");
    }
    
    
    #region Help
    public void Help(string? command = null, string? subcommand = null)
    {
        if (command is null)
        {
            stdout.WriteLine("Exploration Calculator");
            stdout.WriteLine("Usage: exploration <command> [options]");
            stdout.WriteLine("Commands: roll, travel, event");
            stdout.WriteLine("Use 'roll --help', 'travel --help', or 'event --help' for command help.");
            return;
        }
        var usage = (command, subcommand) switch
        {
            ("roll", _) => "Usage: exploration roll --dice <DiceType> [--number <positive>]",
            ("travel", "miles") => "Usage: exploration travel miles --squares <nonnegative>",
            ("travel", "distance") => "Usage: exploration travel distance --pace <TravelPace> [--days N] [--hours N] [--minutes N]",
            ("travel", "time") => "Usage: exploration travel time --pace <TravelPace> (--squares N | --miles N [--feet N])",
            ("travel", _) => "Usage: exploration travel miles|distance|time ...",
            ("event", "encounter") => "Usage: exploration event encounter [--roll <1-20>]",
            ("event", "weather") => "Usage: exploration event weather [--modifier <DiceModifier>]",
            ("event", _) => "Usage: exploration event encounter|weather [options]",
            _ => "Unknown command."
        };
        stdout.WriteLine(usage);
    }
    

    #endregion
}
