using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Źródło stóp referencyjnych: pliki XML NBP na static.nbp.pl. Historię bierze z archiwum, a dodatkowo czyta plik
    /// z bieżącymi stopami - dzięki temu nowa stopa jest widoczna, nawet jeśli archiwum NBP zostanie uzupełnione z opóźnieniem,
    /// a rozbieżność między plikami jest zgłaszana jako błąd.
    /// </summary>
    internal sealed class NbpReferenceRateSource : IReferenceRateSource
    {
        public const string ArchiveUrl = "https://static.nbp.pl/dane/stopy/stopy_procentowe_archiwum.xml";
        public const string CurrentUrl = "https://static.nbp.pl/dane/stopy/stopy_procentowe.xml";

        private static readonly HttpClient DefaultClient = CreateDefaultClient();

        private readonly HttpClient _httpClient;

        public NbpReferenceRateSource() : this(DefaultClient) { }

        public NbpReferenceRateSource(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public string Name => "NBP";

        public async Task<IReadOnlyList<ReferenceRateEntry>> GetRatesAsync(CancellationToken cancellationToken = default)
        {
            string archiveXml = await DownloadAsync(ArchiveUrl, cancellationToken).ConfigureAwait(false);
            string currentXml = await DownloadAsync(CurrentUrl, cancellationToken).ConfigureAwait(false);

            IReadOnlyList<ReferenceRateEntry> archive = NbpReferenceRateXmlParser.ParseArchive(archiveXml);
            ReferenceRateEntry current = NbpReferenceRateXmlParser.ParseCurrent(currentXml);

            return Merge(archive, current);
        }

        /// <summary>
        /// Łączy historię z archiwum z bieżącą stopą. Bieżąca stopa nowsza niż ostatnia w archiwum jest dopisywana;
        /// bieżąca stopa starsza niż ostatnia w archiwum jest pomijana (plik bieżący jest nieaktualny);
        /// bieżąca stopa z tą samą datą co ostatnia w archiwum musi mieć tę samą wartość, inaczej to błąd.
        /// To samo dotyczy stopy lombardowej, gdy znamy ją po obu stronach; jeśli wpis z archiwum jej nie ma, a bieżący plik
        /// ją podaje, dopisujemy ją do wpisu z archiwum.
        /// </summary>
        /// <exception cref="InvalidOperationException">Pliki NBP podają różne stopy dla tej samej daty.</exception>
        public static IReadOnlyList<ReferenceRateEntry> Merge(IReadOnlyList<ReferenceRateEntry> archive, ReferenceRateEntry current)
        {
            var merged = archive.ToList();

            ReferenceRateEntry? sameDate = merged.FirstOrDefault(x => x.ValidFrom == current.ValidFrom);

            if (sameDate != null)
            {
                if (sameDate.ReferenceRatePercent != current.ReferenceRatePercent)
                {
                    throw new InvalidOperationException(
                        $"Pliki NBP podają różne stopy referencyjne od {current.ValidFrom:yyyy-MM-dd}: " +
                        $"archiwum {sameDate.ReferenceRatePercent}%, plik bieżący {current.ReferenceRatePercent}%.");
                }

                if (sameDate.LombardRatePercent.HasValue && current.LombardRatePercent.HasValue
                    && sameDate.LombardRatePercent.Value != current.LombardRatePercent.Value)
                {
                    throw new InvalidOperationException(
                        $"Pliki NBP podają różne stopy lombardowe od {current.ValidFrom:yyyy-MM-dd}: " +
                        $"archiwum {sameDate.LombardRatePercent}%, plik bieżący {current.LombardRatePercent}%.");
                }

                if (!sameDate.LombardRatePercent.HasValue && current.LombardRatePercent.HasValue)
                {
                    merged[merged.IndexOf(sameDate)] = new ReferenceRateEntry(
                        sameDate.ValidFrom, sameDate.ReferenceRatePercent, current.LombardRatePercent);
                }

                return merged;
            }

            if (merged.Count == 0 || current.ValidFrom > merged.Max(x => x.ValidFrom))
                merged.Add(current);

            return merged.OrderBy(x => x.ValidFrom).ToList();
        }

        private async Task<string> DownloadAsync(string url, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        }

        private static HttpClient CreateDefaultClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PolishInterest/1.0");
            return client;
        }
    }
}
