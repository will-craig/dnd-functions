using ExplorationCalculator.Config.Model;
using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Domain.Model;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Tests;

public class TravelServiceTests
{
    private static TravelService CreateService(int milesPerDay = 24, int milesPerHour = 3, int feetPerMinute = 300, Action<Dictionary<TravelPeriod, Distance>>? configurePace = null)
    {
        var paceOptions = Enum.GetValues<TravelPace>().ToDictionary(pace => pace, _ => CreatePaceOptions(milesPerDay, milesPerHour, feetPerMinute, configurePace));
        return new TravelService(new DistanceConfig { Pace = paceOptions, Map = new MapScale { Square = 1, Miles = 1 } });
    }
    [Theory]
    [InlineData(TravelPace.Fast, 1, 0, 0, 30L, 0)] [InlineData(TravelPace.Normal, 0, 1, 1, 3L, 300)] [InlineData(TravelPace.Fast, 1, 1, 14, 35L, 320)] [InlineData(TravelPace.Slow, 0, 2, 0, 4L, 0)] [InlineData(TravelPace.Normal, 0, 0, 0, 0L, 0)] [InlineData(TravelPace.Normal, 0, 0, 60, 3L, 2160)]
    public void CalculateDistanceTraveled_ReturnsMilesAndRemainder(TravelPace pace, int days, int hours, int minutes, long expectedMiles, int expectedFeet)
    {
        var service = CreateService(pace == TravelPace.Fast ? 30 : pace == TravelPace.Slow ? 18 : 24, pace == TravelPace.Fast ? 4 : pace == TravelPace.Slow ? 2 : 3, pace == TravelPace.Fast ? 400 : pace == TravelPace.Slow ? 200 : 300);
        var result = service.CalculateDistanceTraveled(pace, days, hours, minutes); Assert.Equal(new TravelDistance(expectedMiles, expectedFeet), result); Assert.InRange(result.Feet, 0, 5_279);
    }
    [Theory] [InlineData(-1, 0, 0, "days")] [InlineData(0, -1, 0, "hours")] [InlineData(0, 0, -1, "minutes")]
    public void CalculateDistanceTraveled_RejectsNegativeInputs(int days, int hours, int minutes, string parameter) { var e = Assert.Throws<ArgumentOutOfRangeException>(() => CreateService().CalculateDistanceTraveled(TravelPace.Normal, days, hours, minutes)); Assert.Equal(parameter, e.ParamName); }
    [Fact] public void CalculateDistanceTraveled_RejectsUndefinedPace() { var e = Assert.Throws<ArgumentOutOfRangeException>(() => CreateService().CalculateDistanceTraveled((TravelPace)99)); Assert.Equal("pace", e.ParamName); }
    [Fact] public void CalculateDistanceTraveled_ThrowsOnOverflow() { Assert.Throws<OverflowException>(() => CreateService(int.MaxValue, int.MaxValue, int.MaxValue).CalculateDistanceTraveled(TravelPace.Normal, int.MaxValue, int.MaxValue, int.MaxValue)); }
    [Fact] public void CalculateDistanceTraveled_SupportsLongMilesResults() { var r = CreateService().CalculateDistanceTraveled(TravelPace.Normal, 0, int.MaxValue); Assert.Equal((long)int.MaxValue * 3, r.Miles); Assert.Equal(0, r.Feet); }
    [Fact] public void CalculateDistanceTraveled_RejectsNonPositiveConfiguredRate() { var e = Assert.Throws<InvalidOperationException>(() => CreateService(configurePace: p => p[TravelPeriod.Minute] = new() { Amount = -1, Description = "feet" }).CalculateDistanceTraveled(TravelPace.Normal, 0, 0, 1)); Assert.Contains("positive Minute rate", e.Message); }
    [Fact] public void CalculateDistanceTraveled_RejectsMissingRequiredConfiguredPeriod() { var e = Assert.Throws<InvalidOperationException>(() => CreateService(configurePace: p => p.Remove(TravelPeriod.Hour)).CalculateDistanceTraveled(TravelPace.Normal, 0, 1)); Assert.Contains("missing the required Hour rate", e.Message); }
    [Fact] public void CalculateDistanceTraveled_RejectsNonPositiveConfiguredDayRate() { var e = Assert.Throws<InvalidOperationException>(() => CreateService(configurePace: p => p[TravelPeriod.Day] = new() { Amount = 0, Description = "miles" }).CalculateDistanceTraveled(TravelPace.Normal, 1)); Assert.Contains("positive Day rate", e.Message); }
    [Fact] public void CalculateDistanceTraveled_RejectsMissingConfiguredDayRate() { var e = Assert.Throws<InvalidOperationException>(() => CreateService(configurePace: p => p.Remove(TravelPeriod.Day)).CalculateDistanceTraveled(TravelPace.Normal, 1)); Assert.Contains("missing the required Day rate", e.Message); }
    [Theory] [InlineData(0, 0)] [InlineData(1, 1)] [InlineData(3, 3)] public void CalculateMilesTraveled_UsesMapScale(int squares, decimal expected) => Assert.Equal(expected, CreateService().CalculateMilesTraveled(squares));
    [Fact] public void CalculateMilesTraveled_RejectsNegativeSquares() { Assert.Equal("squares", Assert.Throws<ArgumentOutOfRangeException>(() => CreateService().CalculateMilesTraveled(-1)).ParamName); }
    [Fact] public void CalculateMilesTraveled_RejectsInvalidMapScale() { var c = new DistanceConfig { Pace = Enum.GetValues<TravelPace>().ToDictionary(p => p, _ => CreatePaceOptions(24, 3, 300, null)), Map = new MapScale { Square = 0, Miles = 1 } }; var e = Assert.Throws<InvalidOperationException>(() => new TravelService(c).CalculateMilesTraveled(1)); Assert.Contains("Map scale", e.Message); }
    [Theory] [InlineData(TravelPace.Normal, 0, 1, 30, 4, 3720)] [InlineData(TravelPace.Fast, 1, 2, 0, 38, 0)] public void CalculateDistanceTraveled_ConvertsAllDurationUnits(TravelPace pace, int days, int hours, int minutes, long miles, int feet) => Assert.Equal(new TravelDistance(miles, feet), CreateService(pace == TravelPace.Fast ? 30 : 24, pace == TravelPace.Fast ? 4 : 3, pace == TravelPace.Fast ? 400 : 300).CalculateDistanceTraveled(pace, days, hours, minutes));
    [Theory] [InlineData(TravelPace.Normal, 24, 0, 1, 0, 0)] [InlineData(TravelPace.Normal, 3, 0, 0, 1, 0)] [InlineData(TravelPace.Normal, 1, 0, 0, 0, 18)] [InlineData(TravelPace.Fast, 0, 400, 0, 0, 1)] public void CalculateTravelTime_FromMilesAndFeetReturnsExactOrRoundedUp(TravelPace pace, int miles, int feet, int days, int hours, int minutes) => Assert.Equal(new TimeSpan(days, hours, minutes, 0), CreateService(pace == TravelPace.Fast ? 30 : 24, pace == TravelPace.Fast ? 4 : 3, pace == TravelPace.Fast ? 400 : 300).CalculateTravelTime(pace, miles, feet));
    [Fact] public void CalculateTravelTime_FromSquaresUsesMapScale() => Assert.Equal(new TimeSpan(0, 1, 18, 0), CreateService().CalculateTravelTime(TravelPace.Normal, 4));
    [Theory] [InlineData(-1, 0)] [InlineData(0, -1)] public void CalculateTravelTime_RejectsNegativeDistance(int miles, int feet) => Assert.Throws<ArgumentOutOfRangeException>(() => CreateService().CalculateTravelTime(TravelPace.Normal, miles, feet));
    [Fact] public void CalculateTravelTime_RejectsMissingOrNonPositiveRates() { Assert.Contains("missing the required Minute rate", Assert.Throws<InvalidOperationException>(() => CreateService(configurePace: p => p.Remove(TravelPeriod.Minute)).CalculateTravelTime(TravelPace.Normal, 1, 0)).Message); Assert.Contains("positive Minute rate", Assert.Throws<InvalidOperationException>(() => CreateService(configurePace: p => p[TravelPeriod.Minute] = new() { Amount = 0, Description = "feet" }).CalculateTravelTime(TravelPace.Normal, 1, 0)).Message); Assert.Throws<ArgumentOutOfRangeException>(() => CreateService().CalculateTravelTime((TravelPace)99, 1, 0)); }
    private static Dictionary<TravelPeriod, Distance> CreatePaceOptions(int day, int hour, int minute, Action<Dictionary<TravelPeriod, Distance>>? configure) { var p = new Dictionary<TravelPeriod, Distance> { [TravelPeriod.Minute] = new() { Amount = minute, Description = "feet" }, [TravelPeriod.Hour] = new() { Amount = hour, Description = "miles" }, [TravelPeriod.Day] = new() { Amount = day, Description = "miles" } }; configure?.Invoke(p); return p; }
}
