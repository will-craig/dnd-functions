using System.Security.Cryptography;
using ExplorationCalculator.Domain.Enums;

namespace ExplorationCalculator.Services;

public interface IDiceRoller
{
    public IEnumerable<int> RollDice(int number, DiceType dice);
}

public class DiceRoller : IDiceRoller
{
    public IEnumerable<int> RollDice(int number, DiceType dice)
    {
        if (number < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "Number of dice must be at least 1.");
        }

        for (var i = 0; i < number; i++)
        {
            yield return CreateDice(dice);
        }
    }
    
    private int CreateDice(DiceType dice) => RandomNumberGenerator.GetInt32(1, (int)dice + 1);
}
