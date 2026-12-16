using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace PolishInterest.Tests
{
    public class NbpReferenceRateSourceTests
    {
        private const string Archive = """
            <stopy_procentowe_archiwum>
                <pozycje obowiazuje_od="2015-03-05">
                    <pozycja id="ref" oprocentowanie="1,50" />
                </pozycje>
                <pozycje obowiazuje_od="2025-12-04">
                    <pozycja id="ref" oprocentowanie="4,00" />
                </pozycje>
            </stopy_procentowe_archiwum>
            """;

        private static string Current(string date, string rate) => $"""
            <stopy_procentowe>
                <tabela id="stoproc">
                    <pozycja id="ref" oprocentowanie="{rate}" obowiazuje_od="{date}" />
                </tabela>
            </stopy_procentowe>
            """;

        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Func<Uri, HttpResponseMessage> _respond;

            public List<string> RequestedUrls { get; } = new List<string>();

            public FakeHandler(Func<Uri, HttpResponseMessage> respond) => _respond = respond;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Uri uri = request.RequestUri ?? throw new InvalidOperationException("Żądanie bez adresu.");
                RequestedUrls.Add(uri.ToString());
                return Task.FromResult(_respond(uri));
            }
        }

        private static HttpResponseMessage Ok(string content) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content) };

        private static NbpReferenceRateSource CreateSource(FakeHandler handler) => new NbpReferenceRateSource(new HttpClient(handler));

        [Fact]
        public void Name_IsNbp()
        {
            Assert.Equal("NBP", new NbpReferenceRateSource().Name);
        }

        [Fact]
        public async Task GetRatesAsync_ReadsBothFiles_AndMergesNewerCurrentRate()
        {
            var handler = new FakeHandler(uri => uri.ToString() == NbpReferenceRateSource.ArchiveUrl
                ? Ok(Archive)
                : Ok(Current("2026-03-05", "3,75")));

            var result = await CreateSource(handler).GetRatesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, handler.RequestedUrls.Count);
            Assert.Contains(NbpReferenceRateSource.ArchiveUrl, handler.RequestedUrls);
            Assert.Contains(NbpReferenceRateSource.CurrentUrl, handler.RequestedUrls);
            Assert.Equal(new[] { 1.50m, 4.00m, 3.75m }, result.Select(x => x.ReferenceRatePercent).ToArray());
        }

        [Fact]
        public async Task GetRatesAsync_CurrentRateAlreadyInArchive_IsNotDuplicated()
        {
            var handler = new FakeHandler(uri => uri.ToString() == NbpReferenceRateSource.ArchiveUrl
                ? Ok(Archive)
                : Ok(Current("2025-12-04", "4,00")));

            var result = await CreateSource(handler).GetRatesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task GetRatesAsync_HttpError_Throws()
        {
            var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden));

            await Assert.ThrowsAsync<HttpRequestException>(() => CreateSource(handler).GetRatesAsync(TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task GetRatesAsync_HtmlInsteadOfXml_Throws()
        {
            var handler = new FakeHandler(_ => Ok("<html><body>Please enable JavaScript</body></html>"));

            await Assert.ThrowsAsync<FormatException>(() => CreateSource(handler).GetRatesAsync(TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task GetRatesAsync_ConflictingRatesForSameDate_Throws()
        {
            var handler = new FakeHandler(uri => uri.ToString() == NbpReferenceRateSource.ArchiveUrl
                ? Ok(Archive)
                : Ok(Current("2025-12-04", "3,75")));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateSource(handler).GetRatesAsync(TestContext.Current.CancellationToken));

            Assert.Contains("2025-12-04", exception.Message);
        }

        [Fact]
        public void Merge_CurrentRateOlderThanArchiveEnd_IsIgnored()
        {
            var archive = new[]
            {
                new ReferenceRateEntry(new DateTime(2015, 3, 5), 1.50m),
                new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m)
            };

            var result = NbpReferenceRateSource.Merge(archive, new ReferenceRateEntry(new DateTime(2020, 3, 18), 1.00m));

            Assert.Equal(archive, result.ToArray());
        }

        [Fact]
        public async Task GetRatesAsync_KeepsLombardRatesFromBothFiles()
        {
            const string archive = """
                <stopy_procentowe_archiwum>
                    <pozycje obowiazuje_od="2025-12-04">
                        <pozycja id="ref" oprocentowanie="4,00" />
                        <pozycja id="lom" oprocentowanie="4,50" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;
            const string current = """
                <stopy_procentowe>
                    <tabela id="stoproc">
                        <pozycja id="ref" oprocentowanie="3,75" obowiazuje_od="2026-03-05" />
                        <pozycja id="lom" oprocentowanie="4,25" obowiazuje_od="2026-03-05" />
                    </tabela>
                </stopy_procentowe>
                """;
            var handler = new FakeHandler(uri => uri.ToString() == NbpReferenceRateSource.ArchiveUrl ? Ok(archive) : Ok(current));

            var result = await CreateSource(handler).GetRatesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new decimal?[] { 4.50m, 4.25m }, result.Select(x => x.LombardRatePercent).ToArray());
        }

        [Fact]
        public void Merge_SameDateWithConflictingLombardRates_Throws()
        {
            var archive = new[] { new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.50m) };

            var exception = Assert.Throws<InvalidOperationException>(
                () => NbpReferenceRateSource.Merge(archive, new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.75m)));

            Assert.Contains("2025-12-04", exception.Message);
        }

        [Fact]
        public void Merge_SameDateArchiveWithoutLombard_TakesLombardFromCurrent()
        {
            var archive = new[] { new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m) };

            var result = NbpReferenceRateSource.Merge(archive, new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.50m));

            Assert.Equal(new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.50m), Assert.Single(result));
        }

        [Fact]
        public void Merge_SameDateCurrentWithoutLombard_KeepsArchiveLombard()
        {
            var archive = new[] { new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.50m) };

            var result = NbpReferenceRateSource.Merge(archive, new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m));

            Assert.Equal(new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.50m), Assert.Single(result));
        }

        [Fact]
        public void Merge_NewerCurrentRate_KeepsItsLombardRate()
        {
            var archive = new[] { new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.00m, 4.50m) };
            var current = new ReferenceRateEntry(new DateTime(2026, 3, 5), 3.75m, 4.25m);

            var result = NbpReferenceRateSource.Merge(archive, current);

            Assert.Equal(new[] { archive[0], current }, result.ToArray());
        }

        [Fact]
        public void Merge_EmptyArchive_ReturnsCurrentRate()
        {
            var current = new ReferenceRateEntry(new DateTime(2026, 3, 5), 3.75m);

            var result = NbpReferenceRateSource.Merge(new ReferenceRateEntry[0], current);

            Assert.Equal(new[] { current }, result.ToArray());
        }
    }
}
