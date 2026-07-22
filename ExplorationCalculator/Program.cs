using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Services;
using ExplorationCalculator;

var output = new CliOutput(Console.Out, Console.Error);
try { return Run(args, output); }
catch (Exception ex) { output.Error(ex.Message); return 1; }

static int Run(string[] args, CliOutput output)
{
    if (args.Length == 0 || IsHelp(args[0])) { output.Help(); return 0; }
    var command = args[0].ToLowerInvariant();
    try
    {
        var parsed = Parse(args.Skip(1));
        if (parsed.Has("help")) { output.Help(command, parsed.Positionals.FirstOrDefault()?.ToLowerInvariant()); return 0; }
        return command switch
        {
            "roll" => Roll(parsed, output),
            "travel" => Travel(parsed, output),
            "event" => Event(parsed, output),
            _ => Unknown(command, output)
        };
    }
    catch (Exception ex) { output.Error(ex.Message); return 1; }
}

static int Roll(Options o, CliOutput output)
{
    o.Ensure("dice", "number", "help");
    if (o.Positionals.Count != 0) throw new ArgumentException("Unexpected positional argument.");
    var dice = ParseEnum<DiceType>(o.Require("dice"), "dice");
    var number = o.GetInt("number", 1, positive: true);
    var roller = new RollService();
    output.Rolls(roller.RollDice(dice, number));
    return 0;
}

static int Travel(Options o, CliOutput output)
{
    if (o.Positionals.Count == 0) throw new ArgumentException("Travel requires miles, distance, or time.");
    var sub = o.Positionals[0].ToLowerInvariant();
    var rest = o with { Positionals = o.Positionals.Skip(1).ToList() };
    if (rest.Positionals.Count != 0) throw new ArgumentException("Unexpected positional argument.");
    var service = new TravelService(new ConfigLoader().Load().Distance);
    TravelPace pace;
    switch (sub)
    {
        case "miles": o.Ensure("squares", "help"); output.Miles(service.CalculateMilesTraveled(o.CalculateInt("squares", true))); break;
        case "distance":
            o.Ensure("pace", "days", "hours", "minutes", "help");
            if (!o.Has("days") && !o.Has("hours") && !o.Has("minutes")) throw new ArgumentException("Specify at least one duration option.");
            pace = ParseEnum<TravelPace>(o.Require("pace"), "pace");
            output.Distance(service.CalculateDistanceTraveled(pace, o.GetInt("days", 0, true), o.GetInt("hours", 0, true), o.GetInt("minutes", 0, true))); break;
        case "time":
            o.Ensure("pace", "squares", "miles", "feet", "help");
            pace = ParseEnum<TravelPace>(o.Require("pace"), "pace");
            var hasSquares = o.Has("squares"); var hasMiles = o.Has("miles");
            if (hasSquares == hasMiles) throw new ArgumentException("Specify exactly one of --squares or --miles.");
            if (hasSquares && o.Has("feet")) throw new ArgumentException("--feet requires --miles.");
            output.Time(hasSquares ? service.CalculateTravelTime(pace, o.GetInt("squares", 0, true)) : service.CalculateTravelTime(pace, o.GetInt("miles", 0, true), o.GetInt("feet", 0, true))); break;
        default: throw new ArgumentException($"Unknown travel operation '{sub}'.");
    }
    return 0;
}

static int Event(Options o, CliOutput output)
{
    if (o.Positionals.Count != 1) throw new ArgumentException("Use 'event encounter' or 'event weather'.");
    var config = new ConfigLoader().Load();
    var service = new EventService(config.Weather, config.Event, new RollService());
    if (o.Positionals[0].Equals("encounter", StringComparison.OrdinalIgnoreCase))
    {
        o.Ensure("roll", "help");
        var roll = o.Has("roll") ? o.GetInt("roll", 0) : (int?)null;
        if (roll is < 1 or > 20) throw new ArgumentException("Invalid value for --roll. Must be between 1 and 20.");
        output.Encounter(service.GenerateEncounter(roll));
    }
    else if (o.Positionals[0].Equals("weather", StringComparison.OrdinalIgnoreCase))
    {
        o.Ensure("modifier", "help");
        var modifier = o.Has("modifier") ? ParseEnum<DiceModifier>(o.Require("modifier"), "modifier") : (DiceModifier?)null;
        output.Weather(service.GenerateWeather(modifier));
    }
    else throw new ArgumentException("Use 'event encounter' or 'event weather'.");
    return 0;
}

static T ParseEnum<T>(string value, string name) where T : struct, Enum
{
    if (int.TryParse(value, out _ ) || !Enum.TryParse<T>(value, true, out var result) || !Enum.IsDefined(result)) throw new ArgumentException($"Invalid {name} '{value}'.");
    return result;
}
static bool IsHelp(string s) => s is "help" or "-h" or "--help";
static int Unknown(string c, CliOutput o) { o.UnknownCommand(c); o.Help(); return 1; }

static Options Parse(IEnumerable<string> tokens)
{
    var values = new Dictionary<string,string?>(StringComparer.OrdinalIgnoreCase); var pos = new List<string>(); var a = tokens.ToArray();
    for (var i=0;i<a.Length;i++) { var t=a[i]; if (!t.StartsWith("-")) { pos.Add(t); continue; } var raw=t.TrimStart('-'); var eq=raw.IndexOf('='); var n=(eq>=0?raw[..eq]:raw).ToLowerInvariant(); if (n is "d") n="dice"; if(n is "n") n="number"; if(n is "p") n="pace"; if(n is "h") n="help"; if(values.ContainsKey(n)) throw new ArgumentException($"Duplicate option --{n}."); string? v=eq>=0?raw[(eq+1)..]:null; if(eq<0 && i+1<a.Length && !a[i+1].StartsWith("-")) v=a[++i]; values[n]=v; }
    return new Options(values,pos);
}

sealed record Options(Dictionary<string,string?> Values, List<string> Positionals)
{
    public bool Has(string n) => Values.ContainsKey(n);
    public string Require(string n) => Values.TryGetValue(n, out var v) && !string.IsNullOrWhiteSpace(v) ? v : throw new ArgumentException($"Missing value for --{n}.");
    public int GetInt(string n, int d, bool positive = false) { var s = Has(n) ? Require(n) : d.ToString(); if (!int.TryParse(s, out var v) || (positive ? v < 0 : false) || (n == "number" && v < 1)) throw new ArgumentException($"Invalid value for --{n}."); return v; }
    public int CalculateInt(string n, bool nonnegative) { var s = Require(n); if (!int.TryParse(s, out var v) || (nonnegative && v < 0)) throw new ArgumentException($"Invalid value for --{n}."); return v; }
    public void Ensure(params string[] allowed) { foreach (var key in Values.Keys) if (!allowed.Contains(key, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException($"Unknown option --{key}."); }
}
