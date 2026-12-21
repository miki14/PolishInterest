using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Dostarcza historię stóp referencyjnych NBP, z której liczone są odsetki ustawowe.
    /// Biblioteka ma dwie gotowe implementacje: <see cref="EmbeddedRateProvider"/> (stopy zaszyte w bibliotece)
    /// i <see cref="NbpRateProvider"/> (stopy pobierane z NBP).
    /// </summary>
    public interface IInterestRateProvider
    {
        /// <summary>
        /// Zwraca wszystkie znane stopy posortowane rosnąco po dacie początku obowiązywania (bez powtórzeń dat).
        /// Implementacja może przechowywać wynik w pamięci, ale musi pilnować, żeby nie był przestarzały
        /// (np. <see cref="NbpRateProvider"/> odświeża go po upływie czasu pamięci podręcznej).
        /// </summary>
        /// <param name="cancellationToken">Pozwala przerwać czekanie na stopy.</param>
        Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync(CancellationToken cancellationToken = default);
    }
}
