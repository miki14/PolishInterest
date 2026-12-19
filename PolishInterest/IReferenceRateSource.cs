using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Zewnętrzne źródło historii stóp referencyjnych NBP (np. strona lub plik NBP).
    /// Implementacja ma zwrócić całą historię, jaką udostępnia źródło, albo rzucić wyjątek, gdy nie da się jej pobrać
    /// lub zrozumieć - pusty wynik traktujemy jak błąd, nie jak "brak zmian".
    /// </summary>
    internal interface IReferenceRateSource
    {
        /// <summary>Krótka nazwa źródła, np. "NBP".</summary>
        string Name { get; }

        Task<IReadOnlyList<ReferenceRateEntry>> GetRatesAsync(CancellationToken cancellationToken = default);
    }
}
