using ExplorationCalculator;
using ExplorationCalculator.Cli;
using ExplorationCalculator.Services;

var output = new CliOutput(Console.Out, Console.Error);
var rollerService = new RollService();

return new CliApplication(
    output,
    rollerService,
    () => new TravelService(new ConfigLoader().Load().Distance),
    () =>
    {
        var config = new ConfigLoader().Load();
        return new EventService(config.Weather, config.Event, rollerService);
    })
    .Run(args);
