using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator;

internal sealed class CliOutput(TextWriter stdout, TextWriter stderr)
{
    internal TextWriter StandardOutput => stdout;
    internal TextWriter StandardError => stderr;


    public void Error(string message) => stderr.WriteLine($"Error: {message}");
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
    public void Weathers(IEnumerable<Weather> weather)
    {
        foreach (var value in weather) Weather(value);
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
    public void Encounters(IEnumerable<RandomEncounter> encounters)
    {
        foreach (var value in encounters) Encounter(value);
    }
    
}
