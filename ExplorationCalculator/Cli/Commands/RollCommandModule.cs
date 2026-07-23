using System.CommandLine;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Cli.Commands;

internal sealed class RollCommandModule(CliOutput output, IRollService rollService) : ICliCommandModule
{
    public Command CreateCommand()
    {
        var command = new Command("roll", "Roll dice.");
        var dice = new Option<DiceType>("--dice", "-d") { Required = true };
        dice.Validators.Add(result =>
        {
            var token = result.Tokens.FirstOrDefault()?.Value;
            if (token is not null && int.TryParse(token, out _))
                result.AddError("--dice requires a named dice type (for example, D20).");
        });
        var number = new Option<int>("--number", "-n") { DefaultValueFactory = _ => 1 };
        number.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<int>() < 1)
                result.AddError("--number must be at least 1.");
        });
        command.Options.Add(dice);
        command.Options.Add(number);
        command.SetAction(parseResult => CliAction.Execute(output, () =>
        {
            output.Rolls(rollService.RollDice(parseResult.GetValue(dice), parseResult.GetValue(number))); return 0;
        }));
        return command;
    }
}
