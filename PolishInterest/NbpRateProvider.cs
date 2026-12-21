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
    /// więc dostawcę warto utworzyć raz i używać ponownie. Równoległe wywołania czekają na jedno, wspólne pobranie i dostają
    /// jego wynik albo błąd; po błędzie następne wywołanie pobiera od nowa. Anulowanie przez jednego wywołującego kończy
    /// tylko jego czekanie, a wspólne pobranie trwa dalej dla pozostałych.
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
        private readonly object _sync = new object();
        private Task<IReadOnlyList<InterestRatePeriod>>? _pendingFetch;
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
        public async Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_cacheDuration == TimeSpan.Zero)
                return await FetchAsync(cancellationToken).ConfigureAwait(false);

            IReadOnlyList<InterestRatePeriod>? cached = GetFresh();
            if (cached != null)
                return cached;

            Task<IReadOnlyList<InterestRatePeriod>> pending;

            // Jedno pobranie naraz: równoległe wywołania dostają to samo zadanie, więc także jego błąd, zamiast po kolei
            // odpytywać NBP od nowa. Zakończone zadanie (również błędem) zastępujemy nowym.
            lock (_sync)
            {
                cached = GetFresh();
                if (cached != null)
                    return cached;

                if (_pendingFetch == null || _pendingFetch.IsCompleted)
                {
                    // Task.Run: pobieranie nie może wykonywać się pod blokadą, nawet w swojej synchronicznej części.
                    _pendingFetch = Task.Run(FetchAndCacheAsync);
                }

                pending = _pendingFetch;
            }

            return await WaitOrCancelAsync(pending, cancellationToken).ConfigureAwait(false);
        }

        // Czeka na wspólne pobranie; anulowanie przerywa samo czekanie, nie pobranie.
        private static async Task<IReadOnlyList<InterestRatePeriod>> WaitOrCancelAsync(
            Task<IReadOnlyList<InterestRatePeriod>> fetch, CancellationToken cancellationToken)
        {
            if (cancellationToken.CanBeCanceled)
            {
                var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                using (cancellationToken.Register(() => canceled.TrySetResult(true)))
                {
                    if (await Task.WhenAny(fetch, canceled.Task).ConfigureAwait(false) != fetch)
                        throw new OperationCanceledException(cancellationToken);
                }
            }

            return await fetch.ConfigureAwait(false);
        }

        private async Task<IReadOnlyList<InterestRatePeriod>> FetchAndCacheAsync()
        {
            // Pobranie jest wspólne, więc nie dostaje tokenu żadnego z wywołujących; ogranicza je limit czasu klienta HTTP.
            IReadOnlyList<InterestRatePeriod> fetched = await FetchAsync(CancellationToken.None).ConfigureAwait(false);
            _cache = new CacheEntry(fetched, _utcNow());

            return fetched;
        }

        private IReadOnlyList<InterestRatePeriod>? GetFresh()
        {
            CacheEntry? entry = _cache;

            if (entry != null && _utcNow() - entry.FetchedAtUtc < _cacheDuration)
                return entry.Rates;

            return null;
        }

        private async Task<IReadOnlyList<InterestRatePeriod>> FetchAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<ReferenceRateEntry> entries = await _source.GetRatesAsync(cancellationToken).ConfigureAwait(false);

            return RateHistory.ToPeriods(entries, _source.Name);
        }
    }
}
