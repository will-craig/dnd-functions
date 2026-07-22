using ExplorationCalculator.Domain.Enums;
using ExplorationCalculator.Services;

namespace ExplorationCalculator.Tests;

public class RollServiceTests
{
    private readonly RollService _service = new();
    [Theory] [InlineData(1, DiceType.D6)] [InlineData(5, DiceType.D20)] [InlineData(10, DiceType.D100)] public void RollDice_ShouldReturnCorrectNumberOfResults(int count, DiceType dice) => Assert.Equal(count, _service.RollDice(dice, count).Count());
    [Theory] [InlineData(DiceType.D4)] [InlineData(DiceType.D6)] [InlineData(DiceType.D8)] [InlineData(DiceType.D10)] [InlineData(DiceType.D12)] [InlineData(DiceType.D20)] [InlineData(DiceType.D100)] public void RollDice_ShouldReturnResultsWithinRange(DiceType dice) { foreach (var roll in _service.RollDice(dice, 1000)) Assert.InRange(roll, 1, (int)dice); }
    [Theory] [InlineData(0)] [InlineData(-1)] public void RollDice_ShouldRejectNonPositiveDiceCounts(int count) => Assert.Throws<ArgumentOutOfRangeException>(() => _service.RollDice(DiceType.D6, count).ToList());
}
