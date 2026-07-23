namespace ExplorationCalculator.Cli.Commands;

internal static class CliAction
{
    internal static int Execute(CliOutput output, Func<int> action)
    {
        try { return action(); }
        catch (Exception ex) { output.Error(ex.Message); return 1; }
    }
}
