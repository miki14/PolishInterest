using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Liczy odsetki ustawowe od kwoty za podany okres. Abstrakcja nad kalkulatorem odsetek, dzięki której logikę
    /// korzystającą z odsetek (np. podział wpłaty) można testować bez bazy stóp.
    /// </summary>
    public interface IInterestCalculator
    {
        /// <summary>Liczy odsetki za okres i o rodzaju podanym w <paramref name="input"/>.</summary>
        /// <param name="input">Kwota, daty (termin płatności i dzień zapłaty) oraz rodzaj odsetek.</param>
        /// <param name="cancellationToken">Pozwala przerwać liczenie, np. czekanie na pobranie stóp z sieci.</param>
        /// <returns>
        /// Kwota odsetek zaokrąglona do groszy (dla odsetek podatkowych do pełnych złotych); <c>0</c>, gdy wpłata jest w terminie.
        /// </returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="input"/> ma wartość <c>null</c>.</exception>
        /// <exception cref="System.ArgumentException">Nie podano dnia wpłaty.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">Nieznany rodzaj odsetek.</exception>
        /// <exception cref="BusinessException">Dane lub okres nie pozwalają policzyć odsetek (np. brak stopy dla któregoś dnia).</exception>
        /// <exception cref="System.OperationCanceledException">Liczenie zostało anulowane.</exception>
        Task<decimal> CalculateInterestAsync(InterestCalculationInput input, CancellationToken cancellationToken = default);
    }
}
