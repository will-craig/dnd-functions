using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Services;

try
{
    return Run(args);
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    return 1;
}

static int Run(string[] args)
{
    if (args.Length == 0 || IsHelp(args[0]))
    {
        PrintHelp();
        return 0;
    }

    var command = args[0].ToLowerInvariant();
    var options = CliOptions.Parse(args.Skip(1));

    if (options.Has("help"))
    {
        PrintHelp();
        return 0;
    }

    return command switch
    {
        _ => UnknownCommand(command)
    };
}

static ExplorationConfig LoadConfig(CliOptions options)
{
    return new ConfigLoader(options.Get("config")).Load();
}


static bool IsHelp(string value)
{
    return value is "help" or "-h" or "--help";
}

static int UnknownCommand(string command)
{
    Console.Error.WriteLine($"Unknown command '{command}'.");
    PrintHelp();
    return 1;
}

static void PrintHelp()
{
    Console.WriteLine("Exploration Calculator");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  ExplorationCalculator <command> [options]");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  roll      Roll dice, e.g. roll --dice D20 --number 2");
    Console.WriteLine("  distance  Show travel distance, e.g. distance --pace Normal --period Day");
    Console.WriteLine("  weather   Show weather effects, e.g. weather --type HeavySnow");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --config <path>  Directory containing distance.json and weather.json");
    Console.WriteLine("  --help, -h       Show help");
}

sealed class CliOptions
{
    private readonly Dictionary<string, string?> _values;

    private CliOptions(Dictionary<string, string?> values)
    {
        _values = values;
    }

    public string? Get(string name)
    {
        return _values.GetValueOrDefault(name);
    }

    public bool Has(string name)
    {
        return _values.ContainsKey(name);
    }

    public static CliOptions Parse(IEnumerable<string> args)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var tokens = args.ToArray();

        for (var i = 0; i < tokens.Length; i++)
        {
            var token = tokens[i];

            if (!token.StartsWith('-'))
            {
                continue;
            }

            var option = token.TrimStart('-');
            string? value = null;
            var equalsIndex = option.IndexOf('=');

            if (equalsIndex >= 0)
            {
                value = option[(equalsIndex + 1)..];
                option = option[..equalsIndex];
            }
            else if (i + 1 < tokens.Length && !tokens[i + 1].StartsWith('-'))
            {
                value = tokens[++i];
            }

            values[NormalizeOptionName(option)] = value;
        }

        return new CliOptions(values);
    }

    private static string NormalizeOptionName(string option)
    {
        return option switch
        {
            "d" => "dice",
            "h" => "help",
            "n" => "number",
            "p" => "pace",
            "t" => "type",
            _ => option
        };
    }
}
