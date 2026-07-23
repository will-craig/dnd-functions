using System.CommandLine;
using ExplorationCalculator.Cli.Commands;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Cli;

internal sealed class CliApplication(
    CliOutput output,
    IRollService rollService,
    Func<ITravelService> travelServiceFactory,
    Func<IEventService> eventServiceFactory)
{
    internal int Run(string[] args)
    {
        var root = new RootCommand("Exploration Calculator");
        root.Subcommands.Add(new RollCommandModule(output, rollService).CreateCommand());
        root.Subcommands.Add(new TravelCommandModule(output, travelServiceFactory).CreateCommand());
        root.Subcommands.Add(new EventCommandModule(output, eventServiceFactory).CreateCommand());
        if (args.Length == 0) args = ["--help"];

        try
        {
            var parseResult = root.Parse(args);
            parseResult.InvocationConfiguration.Output = output.StandardOutput;
            parseResult.InvocationConfiguration.Error = output.StandardError;
            parseResult.InvocationConfiguration.EnableDefaultExceptionHandler = false;
            if (parseResult.Errors.Count > 0)
            {
                foreach (var error in parseResult.Errors)
                    output.Error(error.Message);
                return 1;
            }

            return parseResult.Invoke(parseResult.InvocationConfiguration);
        }
        catch (Exception ex)
        {
            output.Error(ex.Message);
            return 1;
        }
    }
}
