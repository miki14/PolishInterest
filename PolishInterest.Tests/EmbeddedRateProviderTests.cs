using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace PolishInterest.Tests
{
    public class EmbeddedRateProviderTests
    {
        [Fact]
        public async Task GetRatesAsync_ReturnsFullHistory_SortedWithoutDuplicateDates()
        {
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            Assert.Equal(new DateTime(1998, 2, 26), rates[0].ValidFrom);

            for (int i = 1; i < rates.Count; i++)
                Assert.True(rates[i].ValidFrom > rates[i - 1].ValidFrom, $"Wpis {rates[i].ValidFrom:yyyy-MM-dd} nie jest późniejszy od poprzedniego.");
        }

        [Fact]
        public async Task GetRatesAsync_IncludesRateFromMarch2026()
        {
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            var last = rates[^1];

            Assert.True(last.ValidFrom >= new DateTime(2026, 3, 5), $"Ostatnia zaszyta stopa jest z {last.ValidFrom:yyyy-MM-dd}.");
        }

        [Fact]
        public async Task GetRatesAsync_RateValidOnFirstSupportedDate_IsKnown()
        {
            // Stopa obowiązująca 1.01.2016 zaczyna się jeszcze w 2015 r.; bez niej nie da się policzyć pierwszych dni 2016.
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            var rate = rates.Last(x => x.ValidFrom <= StatutoryInterestMath.FirstSupportedDate);

            Assert.Equal(1.5m, rate.ReferenceRatePercent);
        }

        [Fact]
        public async Task GetRatesAsync_EveryEntryHasLombardRate()
        {
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            Assert.All(rates, rate => Assert.True(rate.LombardRatePercent.HasValue, $"Wpis {rate.ValidFrom:yyyy-MM-dd} nie ma stopy lombardowej."));
        }

        [Fact]
        public async Task GetRatesAsync_LombardRates_MatchKnownValues()
        {
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            Assert.Equal(27m, rates[0].LombardRatePercent);
            Assert.Equal(2.5m, rates.Last(x => x.ValidFrom <= StatutoryInterestMath.FirstSupportedDate).LombardRatePercent);
            Assert.Equal(4.25m, rates.Last(x => x.ValidFrom <= new DateTime(2026, 3, 5)).LombardRatePercent);
        }

        [Fact]
        public async Task TaxInterest_FirstDaysOf2016_UsesEmbeddedRatesAndMinimumRate()
        {
            // Lombardowa 2,5% daje 7%, więc obowiązuje minimum 8%: 100000 × 8% × 30 / 365 = 657,53 -> 658.
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            var result = TaxInterestMath.Calculate(100000m, new DateTime(2015, 12, 31), new DateTime(2016, 1, 30), rates, InterestType.TaxBasic);

            Assert.Equal(658m, result);
        }

        [Fact]
        public async Task TaxInterest_AcrossLombardRateChange_UsesEmbeddedRates()
        {
            // Lombardowa 4,50% do 4.03.2026 (stawka 11%, 63 dni) i 4,25% od 5.03.2026 (10,5%, 21 dni), kwota 1074: 20,39 + 6,49 = 26,88 -> 27.
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            var result = TaxInterestMath.Calculate(1074m, new DateTime(2025, 12, 31), new DateTime(2026, 3, 25), rates, InterestType.TaxBasic);

            Assert.Equal(27m, result);
        }

        [Fact]
        public async Task GetRatesAsync_CalledTwice_ReturnsSameList()
        {
            var provider = new EmbeddedRateProvider();

            var first = await provider.GetRatesAsync();
            var second = await new EmbeddedRateProvider().GetRatesAsync();

            Assert.Same(first, second);
        }

        [Fact]
        public async Task GetRatesAsync_ReturnedListCannotBeModified()
        {
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            var list = Assert.IsType<IList<InterestRatePeriod>>(rates, exactMatch: false);

            Assert.Throws<NotSupportedException>(() => list[0] = new InterestRatePeriod(new DateTime(1998, 2, 26), 0m));
        }

        [Fact]
        public async Task VerifiedUpTo_IsNotLongBeforeLastRate()
        {
            // Archiwum NBP może zawierać stopę ogłoszoną, która zacznie obowiązywać dopiero po dniu sprawdzenia. Dużo późniejsza
            // data niż ten dzień oznacza jednak, że archiwum podmieniono bez aktualizacji VerifiedUpTo.
            var rates = await new EmbeddedRateProvider().GetRatesAsync();

            Assert.True(rates[^1].ValidFrom <= EmbeddedRateProvider.VerifiedUpTo.AddDays(31));
        }

        [Fact]
        public async Task Calculate_FirstDaysOf2016_UsesEmbeddedRates()
        {
            // Stopa referencyjna 1,5% -> 7% za opóźnienie, rok przestępny: 1000 × 7% × 30 / 366 = 5,7377...
            var provider = new EmbeddedRateProvider();
            var rates = await provider.GetRatesAsync();

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2015, 12, 31), new DateTime(2016, 1, 30), rates);

            Assert.Equal(5.74m, result);
        }

        [Fact]
        public async Task GetRatesAsync_CanceledToken_ThrowsOperationCanceled()
        {
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new EmbeddedRateProvider().GetRatesAsync(cancellation.Token));
        }
    }
}
