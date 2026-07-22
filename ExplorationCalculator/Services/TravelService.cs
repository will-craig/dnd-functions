using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;

namespace ExplorationCalculator.Services;

public interface ITravelService
{
    TravelDistance CalculateDistanceTraveled(TravelPace pace, int days = 0, int hours = 0, int minutes = 0);
    decimal CalculateMilesTraveled(int squares);
    TimeSpan CalculateTravelTime(TravelPace pace, int squares);
    TimeSpan CalculateTravelTime(TravelPace pace, int distanceMiles, int distanceFeet);
}

public class TravelService : ITravelService
{
    private const int FeetPerMile = 5_280;
    private readonly DistanceConfig _config;
    private readonly decimal _milesPerSquare;
    public TravelService(DistanceConfig config)
    {
        if (config.Map.Square <= 0 || config.Map.Miles < 0) throw new InvalidOperationException("Map scale must have a positive Square and non-negative Miles.");
        _config = config; _milesPerSquare = config.Map.MilesPerSquare;
    }
    public decimal CalculateMilesTraveled(int squares) { ArgumentOutOfRangeException.ThrowIfNegative(squares); return checked(squares * _milesPerSquare); }
    public TravelDistance CalculateDistanceTraveled(TravelPace pace, int days = 0, int hours = 0, int minutes = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(days); ArgumentOutOfRangeException.ThrowIfNegative(hours); ArgumentOutOfRangeException.ThrowIfNegative(minutes);
        var rates = GetRates(pace); var wholeMiles = checked((long)days * rates.Day + (long)hours * rates.Hour); var minuteFeet = checked((long)minutes * rates.Minute);
        return new TravelDistance(checked(wholeMiles + minuteFeet / FeetPerMile), checked((int)(minuteFeet % FeetPerMile)));
    }
    public TimeSpan CalculateTravelTime(TravelPace pace, int squares) => TimeFromFeet(checked(CalculateMilesTraveled(squares) * FeetPerMile), GetRates(pace));
    public TimeSpan CalculateTravelTime(TravelPace pace, int distanceMiles, int distanceFeet)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceMiles); ArgumentOutOfRangeException.ThrowIfNegative(distanceFeet);
        return TimeFromFeet(checked((decimal)distanceMiles * FeetPerMile + distanceFeet), GetRates(pace));
    }
    private static TimeSpan TimeFromFeet(decimal feet, (int Day, int Hour, int Minute) rates)
    {
        var days = decimal.Floor(feet / (rates.Day * FeetPerMile)); feet -= days * rates.Day * FeetPerMile;
        var hours = decimal.Floor(feet / (rates.Hour * FeetPerMile)); feet -= hours * rates.Hour * FeetPerMile;
        var minutes = feet <= 0 ? 0 : decimal.Ceiling(feet / rates.Minute);
        return new TimeSpan(checked((int)days), checked((int)hours), checked((int)minutes), 0);
    }
    private (int Day, int Hour, int Minute) GetRates(TravelPace pace)
    {
        if (!Enum.IsDefined(pace)) throw new ArgumentOutOfRangeException(nameof(pace));
        if (!_config.Pace.TryGetValue(pace, out var options)) throw new InvalidOperationException($"No distance configuration for pace {pace}.");
        int Rate(TravelPeriod period)
        {
            if (!options.TryGetValue(period, out var distance)) throw new InvalidOperationException($"Pace {pace} is missing the required {period} rate.");
            if (distance.Amount <= 0) throw new InvalidOperationException($"Pace {pace} requires a positive {period} rate.");
            return distance.Amount;
        }
        return (Rate(TravelPeriod.Day), Rate(TravelPeriod.Hour), Rate(TravelPeriod.Minute));
    }
}
