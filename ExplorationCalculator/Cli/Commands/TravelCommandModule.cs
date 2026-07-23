using System.CommandLine;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Cli.Commands;

internal sealed class TravelCommandModule(CliOutput output, Func<ITravelService> serviceFactory) : ICliCommandModule
{
    public Command CreateCommand()
    {
        var command = new Command("travel", "Calculate travel distances and times.");
        command.Subcommands.Add(CreateMiles());
        command.Subcommands.Add(CreateDistance());
        command.Subcommands.Add(CreateTime());
        return command;
    }

    private Command CreateMiles()
    {
        var command = new Command("miles");
        var squares = new Option<int>("--squares") { Required = true };
        AddNonNegative(squares);
        command.Options.Add(squares);
        command.SetAction(parseResult => CliAction.Execute(output, () =>
        {
            output.Miles(serviceFactory().CalculateMilesTraveled(parseResult.GetValue(squares)));
            return 0;
        }));
        return command;
    }

    private Command CreateDistance()
    {
        var command = new Command("distance");
        var pace = new Option<TravelPace>("--pace", "-p") { Required = true };
        AddNamedEnumOnly(pace);
        var days = new Option<int>("--days") { DefaultValueFactory = _ => 0 };
        var hours = new Option<int>("--hours") { DefaultValueFactory = _ => 0 };
        var minutes = new Option<int>("--minutes") { DefaultValueFactory = _ => 0 };
        AddNonNegative(days); AddNonNegative(hours); AddNonNegative(minutes);
        command.Options.Add(pace); command.Options.Add(days); command.Options.Add(hours); command.Options.Add(minutes);
        command.SetAction(parseResult => CliAction.Execute(output, () =>
        {
            if (!parseResult.Tokens.Any(t => t.Value.StartsWith("--days", StringComparison.Ordinal)) &&
                !parseResult.Tokens.Any(t => t.Value.StartsWith("--hours", StringComparison.Ordinal)) &&
                !parseResult.Tokens.Any(t => t.Value.StartsWith("--minutes", StringComparison.Ordinal)))
                throw new ArgumentException("Specify at least one duration option.");
            output.Distance(serviceFactory().CalculateDistanceTraveled(parseResult.GetValue(pace), parseResult.GetValue(days), parseResult.GetValue(hours), parseResult.GetValue(minutes)));
            return 0;
        }));
        return command;
    }

    private Command CreateTime()
    {
        var command = new Command("time");
        var pace = new Option<TravelPace>("--pace", "-p") { Required = true };
        AddNamedEnumOnly(pace);
        var squares = new Option<int?>("--squares");
        var miles = new Option<int?>("--miles");
        var feet = new Option<int>("--feet") { DefaultValueFactory = _ => 0 };
        AddNonNegativeNullable(squares); AddNonNegativeNullable(miles);
        AddNonNegative(feet);
        command.Options.Add(pace); command.Options.Add(squares); command.Options.Add(miles); command.Options.Add(feet);
        command.SetAction(parseResult => CliAction.Execute(output, () =>
        {
            var squareValue = parseResult.GetValue(squares);
            var mileValue = parseResult.GetValue(miles);
            if ((squareValue is null) == (mileValue is null)) throw new ArgumentException("Specify exactly one of --squares or --miles.");
            if (squareValue is not null && parseResult.GetResult(feet) is not null) throw new ArgumentException("--feet requires --miles.");
            var service = serviceFactory();
            output.Time(squareValue is not null
                ? service.CalculateTravelTime(parseResult.GetValue(pace), squareValue.Value)
                : service.CalculateTravelTime(parseResult.GetValue(pace), mileValue!.Value, parseResult.GetValue(feet)));
            return 0;
        }));
        return command;
    }

    private static void AddNonNegative<T>(Option<T> option) where T : struct, IComparable<T>
        => option.Validators.Add(result => { if (result.GetValueOrDefault<T>().CompareTo(default) < 0) result.AddError($"{option.Name} must be non-negative."); });

    private static void AddNonNegativeNullable(Option<int?> option)
        => option.Validators.Add(result => { if (result.GetValueOrDefault<int?>() < 0) result.AddError($"{option.Name} must be non-negative."); });

    private static void AddNamedEnumOnly<T>(Option<T> option) where T : struct, Enum
        => option.Validators.Add(result =>
        {
            var token = result.Tokens.FirstOrDefault()?.Value;
            if (token is not null && int.TryParse(token, out _))
                result.AddError($"{option.Name} requires a named value.");
        });
}
