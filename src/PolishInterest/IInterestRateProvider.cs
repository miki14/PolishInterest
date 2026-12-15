using System.Collections.Generic;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Dostarcza historię stóp referencyjnych NBP, z której liczone są odsetki ustawowe.
    /// </summary>
    public interface IInterestRateProvider
    {
        /// <summary>
        /// Zwraca wszystkie znane stopy posortowane rosnąco po dacie początku obowiązywania (bez powtórzeń dat).
        /// Za każdym razem czyta aktualny stan źródła - stopy może zmieniać osobny proces (np. aktualizacja w tle),
        /// więc wynik nie jest przechowywany w pamięci między wywołaniami.
        /// </summary>
        Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync();
    }
}
