using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Dostawca stóp referencyjnych NBP z archiwum zaszytego w bibliotece. Działa bez dostępu do internetu,
    /// ale zna tylko stopy z chwili wydania wersji biblioteki - zobacz <see cref="VerifiedUpTo"/>.
    /// </summary>
    public sealed class EmbeddedRateProvider : IInterestRateProvider
    {
        /// <summary>Nazwa zasobu z archiwum stóp NBP wbudowanego w bibliotekę.</summary>
        public const string ResourceName = "PolishInterest.Data.stopy_procentowe_archiwum.xml";

        /// <summary>
        /// Dzień, do którego (włącznie) zaszyte stopy zostały sprawdzone z NBP. Odsetki liczone za okres po tej dacie
        /// mogą pominąć zmianę stopy, której ta wersja biblioteki jeszcze nie zna; wtedy trzeba zaktualizować bibliotekę
        /// albo liczyć ze stopami pobranymi z NBP (<see cref="LocalInterestCalculatorOptions.UseOnlineRates"/>).
        /// Wartość jest ustawiana przy każdej aktualizacji zaszytych stóp.
        /// </summary>
        public static readonly DateTime VerifiedUpTo = new DateTime(2026, 12, 19);

        // Zaszyte dane się nie zmieniają, więc wystarczy wczytać je i sprawdzić raz.
        private static readonly Lazy<IReadOnlyList<InterestRatePeriod>> Rates =
            new Lazy<IReadOnlyList<InterestRatePeriod>>(Load);

        /// <inheritdoc/>
        public Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync(CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
                return Task.FromCanceled<IReadOnlyList<InterestRatePeriod>>(cancellationToken);

            try
            {
                return Task.FromResult(Rates.Value);
            }
            catch (Exception exception)
            {
                return Task.FromException<IReadOnlyList<InterestRatePeriod>>(exception);
            }
        }

        private static IReadOnlyList<InterestRatePeriod> Load()
        {
            using Stream stream = typeof(EmbeddedRateProvider).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"W bibliotece brakuje zasobu ze stopami NBP ({ResourceName}).");

            using var reader = new StreamReader(stream, Encoding.UTF8);

            IReadOnlyList<ReferenceRateEntry> entries = NbpReferenceRateXmlParser.ParseArchive(reader.ReadToEnd());

            return RateHistory.ToPeriods(entries, "zaszyte w bibliotece");
        }
    }
}
