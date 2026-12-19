using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Dostawca stóp referencyjnych pobieranych z NBP (pliki XML na static.nbp.pl). Pobrane dane są
    /// sprawdzane (zakres stóp, skoki, powtórzone daty), a przy awarii źródła albo błędnych danych zgłaszany jest wyjątek -
    /// dostawca nie cofa się po cichu do starszych stóp.
    /// </summary>
    /// <remarks>
    /// Pobrana historia jest przechowywana w pamięci przez <see cref="DefaultCacheDuration"/> (albo czas podany w konstruktorze),
    /// żeby przeliczanie wielu należności nie odpytywało NBP przy każdym liczeniu. Pamięć podręczna należy do instancji,
    /// więc dostawcę warto utworzyć raz i używać ponownie.
    /// </remarks>
    public sealed class NbpRateProvider : IInterestRateProvider
    {
        /// <summary>Domyślny czas, przez który pobrane stopy są trzymane w pamięci.</summary>
        public static readonly TimeSpan DefaultCacheDuration = TimeSpan.FromHours(1);

        private sealed class CacheEntry
        {
            public CacheEntry(IReadOnlyList<InterestRatePeriod> rates, DateTime fetchedAtUtc)
            {
                Rates = rates;
                FetchedAtUtc = fetchedAtUtc;
            }

            public IReadOnlyList<InterestRatePeriod> Rates { get; }

            public DateTime FetchedAtUtc { get; }
        }

        private readonly IReferenceRateSource _source;
        private readonly TimeSpan _cacheDuration;
        private readonly Func<DateTime> _utcNow;
        private readonly SemaphoreSlim _fetchLock = new SemaphoreSlim(1, 1);
        private volatile CacheEntry? _cache;

        /// <summary>Pobiera stopy z plików NBP na static.nbp.pl i trzyma je w pamięci przez <see cref="DefaultCacheDuration"/>.</summary>
        public NbpRateProvider() : this(new NbpReferenceRateSource(), DefaultCacheDuration) { }

        /// <summary>Pobiera stopy z plików NBP na static.nbp.pl i trzyma je w pamięci przez podany czas.</summary>
        /// <param name="cacheDuration">Jak długo trzymać pobrane stopy w pamięci; <see cref="TimeSpan.Zero"/> wyłącza pamięć podręczną.</param>
        /// <exception cref="ArgumentOutOfRangeException">Czas pamięci podręcznej jest ujemny.</exception>
        public NbpRateProvider(TimeSpan cacheDuration) : this(new NbpReferenceRateSource(), cacheDuration) { }

        internal NbpRateProvider(IReferenceRateSource source) : this(source, DefaultCacheDuration) { }

        /// <param name="source">Źródło stóp (np. <see cref="NbpReferenceRateSource"/>).</param>
        /// <param name="cacheDuration">Jak długo trzymać pobrane stopy w pamięci; <see cref="TimeSpan.Zero"/> wyłącza pamięć podręczną.</param>
        internal NbpRateProvider(IReferenceRateSource source, TimeSpan cacheDuration) : this(source, cacheDuration, () => DateTime.UtcNow) { }

        internal NbpRateProvider(IReferenceRateSource source, TimeSpan cacheDuration, Func<DateTime> utcNow)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (cacheDuration < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(cacheDuration), "Czas pamięci podręcznej nie może być ujemny.");

            _source = source;
            _cacheDuration = cacheDuration;
            _utcNow = utcNow;
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync()
        {
            if (_cacheDuration == TimeSpan.Zero)
                return await FetchAsync().ConfigureAwait(false);

            IReadOnlyList<InterestRatePeriod>? cached = GetFresh();
            if (cached != null)
                return cached;

            // Jedno pobranie naraz: równoległe wywołania czekają na wynik zamiast odpytywać NBP wiele razy.
            await _fetchLock.WaitAsync().ConfigureAwait(false);
            try
            {
                cached = GetFresh();
                if (cached != null)
                    return cached;

                IReadOnlyList<InterestRatePeriod> fetched = await FetchAsync().ConfigureAwait(false);
                _cache = new CacheEntry(fetched, _utcNow());

                return fetched;
            }
            finally
            {
                _fetchLock.Release();
            }
        }

        private IReadOnlyList<InterestRatePeriod>? GetFresh()
        {
            CacheEntry? entry = _cache;

            if (entry != null && _utcNow() - entry.FetchedAtUtc < _cacheDuration)
                return entry.Rates;

            return null;
        }

        private async Task<IReadOnlyList<InterestRatePeriod>> FetchAsync()
        {
            IReadOnlyList<ReferenceRateEntry> entries = await _source.GetRatesAsync().ConfigureAwait(false);

            return RateHistory.ToPeriods(entries, _source.Name);
        }
    }
}
