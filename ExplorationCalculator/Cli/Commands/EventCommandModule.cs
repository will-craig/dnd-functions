using System.CommandLine;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Cli.Commands;

internal sealed class EventCommandModule(CliOutput output, Func<IEventService> serviceFactory) : ICliCommandModule
{
    public Command CreateCommand()
    {
        var command = new Command("event", "Generate or list weather and encounters.");
        command.Subcommands.Add(CreateWeather());
        command.Subcommands.Add(CreateEncounter());
        return command;
    }

    private Command CreateWeather()
    {
        var command = new Command("weather");
        var generate = new Command("generate");
        var modifier = new Option<DiceModifier?>("--modifier") { Description = "Advantage or disadvantage." };
        modifier.Validators.Add(result =>
        {
            var token = result.Tokens.FirstOrDefault()?.Value;
            if (token is not null && int.TryParse(token, out _))
                result.AddError("--modifier requires a named modifier.");
        });
        generate.Options.Add(modifier);
        generate.SetAction(parseResult => CliAction.Execute(output, () => { output.Weather(serviceFactory().GenerateWeather(parseResult.GetValue(modifier))); return 0; }));
        var list = new Command("list");
        list.SetAction(_ => CliAction.Execute(output, () => { output.Weathers(serviceFactory().GetWeather()); return 0; }));
        command.Subcommands.Add(generate); command.Subcommands.Add(list);
        return command;
    }

    private Command CreateEncounter()
    {
        var command = new Command("encounter");
        var generate = new Command("generate");
        var roll = new Option<int?>("--roll");
        roll.Validators.Add(result => { var value = result.GetValueOrDefault<int?>(); if (value is < 1 or > 20) result.AddError("--roll must be between 1 and 20."); });
        generate.Options.Add(roll);
        generate.SetAction(parseResult => CliAction.Execute(output, () => { output.Encounter(serviceFactory().GenerateEncounter(parseResult.GetValue(roll))); return 0; }));
        var list = new Command("list");
        list.SetAction(_ => CliAction.Execute(output, () => { output.Encounters(serviceFactory().GetEncounters()); return 0; }));
        command.Subcommands.Add(generate); command.Subcommands.Add(list);
        return command;
    }
}
