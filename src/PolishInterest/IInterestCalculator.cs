using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Liczy odsetki ustawowe od kwoty za podany okres. Abstrakcja nad kalkulatorem odsetek, dzięki której logikę
    /// korzystającą z odsetek (np. podział wpłaty) można testować bez bazy stóp.
    /// </summary>
    public interface IInterestCalculator
    {
        Task<decimal> CalculateInterestAsync(InterestCalculationInput input);
    }
}
