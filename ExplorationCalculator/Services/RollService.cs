using System.Security.Cryptography;
using ExplorationCalculator.Domain.Enums;

namespace ExplorationCalculator.Services;

public interface IRollService
{
    IEnumerable<int> RollDice(DiceType dice, int number);
    int RollDice(DiceType dice);
}

public class RollService : IRollService
{
    public int RollDice(DiceType dice) => CreateDice(dice);
    public IEnumerable<int> RollDice(DiceType dice, int number)
    {
        if (number < 1) throw new ArgumentOutOfRangeException(nameof(number), "Number of dice must be at least 1.");
        for (var i = 0; i < number; i++) yield return CreateDice(dice);
    }
    private int CreateDice(DiceType dice) => RandomNumberGenerator.GetInt32(1, (int)dice + 1);
}
