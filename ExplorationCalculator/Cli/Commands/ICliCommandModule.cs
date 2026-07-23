using System.CommandLine;

namespace ExplorationCalculator.Cli.Commands;

internal interface ICliCommandModule
{
    Command CreateCommand();
}
