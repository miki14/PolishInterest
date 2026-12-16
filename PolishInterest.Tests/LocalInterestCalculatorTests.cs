using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace PolishInterest.Tests
{
    public class LocalInterestCalculatorTests
    {
        // Ręczny zamiennik dostawcy stóp (zamiast biblioteki do mocków): liczy wywołania i potrafi zwrócić błąd.
        private sealed class FakeRateProvider : IInterestRateProvider
        {
            private readonly Func<Task<IReadOnlyList<InterestRatePeriod>>> _getRates;

            private FakeRateProvider(Func<Task<IReadOnlyList<InterestRatePeriod>>> getRates)
            {
                _getRates = getRates;
            }

            public int CallCount { get; private set; }

            public static FakeRateProvider With(params InterestRatePeriod[] rates)
                => new FakeRateProvider(() => Task.FromResult<IReadOnlyList<InterestRatePeriod>>(rates));

            public static FakeRateProvider Failing(Exception exception)
                => new FakeRateProvider(() => Task.FromException<IReadOnlyList<InterestRatePeriod>>(exception));

            public Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync()
            {
                CallCount++;
                return _getRates();
            }
        }

        // Termin 10.01.2021 to niedziela. Testy poniżej, które sprawdzają samą arytmetykę i wybór źródła stóp, liczą bez przesunięcia
        // terminu (ShiftDeadlineForHolidays = false), żeby kwoty zostały takie same jak przy liczeniu od terminu podanego dosłownie.

        [Fact]
        public async Task CalculateInterestAsync_UsesRatesFromProvider()
        {
            // 1000 × 5,6% × 30 / 365 = 4,60
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(4.60m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_PaymentOnTime_ReturnsZeroWithoutReadingRates()
        {
            var provider = FakeRateProvider.Failing(new InvalidOperationException("Dostawca stóp nie powinien być wywołany."));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 2, 9), DateEnd = new DateTime(2021, 2, 9) };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(0m, result);
            Assert.Equal(0, provider.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_NoRateForPeriod_ThrowsBusinessException()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 20), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };

            await Assert.ThrowsAsync<BusinessException>(() => calculator.CalculateInterestAsync(input));
        }

        [Fact]
        public void UseOnlineRates_IsFalseByDefault()
        {
            Assert.False(new InterestCalculationInput().UseOnlineRates);
        }

        [Fact]
        public async Task CalculateInterestAsync_UseOnlineRatesFalse_UsesEmbeddedProviderOnly()
        {
            // Stopa zaszyta 0,1% -> 5,6%: 1000 × 5,6% × 30 / 365 = 4,60; stopa z NBP 4,5% -> 10%: 8,22.
            var embedded = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var online = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 4.5m));
            var calculator = new LocalInterestCalculator(embedded, online);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(4.60m, result);
            Assert.Equal(1, embedded.CallCount);
            Assert.Equal(0, online.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_UseOnlineRatesTrue_UsesOnlineProviderOnly()
        {
            var embedded = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var online = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 4.5m));
            var calculator = new LocalInterestCalculator(embedded, online);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), UseOnlineRates = true, ShiftDeadlineForHolidays = false };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(8.22m, result);
            Assert.Equal(0, embedded.CallCount);
            Assert.Equal(1, online.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_UseOnlineRatesTrue_OnlineFailure_Throws_WithoutFallingBackToEmbedded()
        {
            var embedded = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var online = FakeRateProvider.Failing(new InvalidOperationException("NBP niedostępne"));
            var calculator = new LocalInterestCalculator(embedded, online);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), UseOnlineRates = true, ShiftDeadlineForHolidays = false };

            await Assert.ThrowsAsync<InvalidOperationException>(() => calculator.CalculateInterestAsync(input));

            Assert.Equal(0, embedded.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_SingleProviderConstructor_UsesItForBothModes()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var offline = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };
            var online = offline.Clone();
            online.UseOnlineRates = true;

            Assert.Equal(4.60m, await calculator.CalculateInterestAsync(offline));
            Assert.Equal(4.60m, await calculator.CalculateInterestAsync(online));
        }

        [Fact]
        public async Task CalculateInterestAsync_DefaultConstructor_UsesEmbeddedRatesWithoutNetwork()
        {
            // 1000 × 7% × 30 / 366 = 5,74 (stopa referencyjna 1,5% w styczniu 2016); termin 31.12.2015 to czwartek, więc nic się nie przesuwa.
            var calculator = new LocalInterestCalculator();
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2015, 12, 31), DateEnd = new DateTime(2016, 1, 30) };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(5.74m, result);
        }

        [Fact]
        public void Constructor_NullProvider_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new LocalInterestCalculator((IInterestRateProvider)null!));
            Assert.Throws<ArgumentNullException>(() => new LocalInterestCalculator(FakeRateProvider.With(), null!));
        }

        [Fact]
        public async Task CalculateInterestAsync_ProviderFailure_Propagates()
        {
            var provider = FakeRateProvider.Failing(new InvalidOperationException("baza niedostępna"));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };

            await Assert.ThrowsAsync<InvalidOperationException>(() => calculator.CalculateInterestAsync(input));
        }

        // Przesuwanie terminu płatności, gdy wypada w dzień wolny.

        [Fact]
        public void ShiftDeadlineForHolidays_IsTrueByDefault()
        {
            Assert.True(new InterestCalculationInput().ShiftDeadlineForHolidays);
        }

        [Fact]
        public void Clone_CopiesShiftDeadlineForHolidays()
        {
            var input = new InterestCalculationInput { ShiftDeadlineForHolidays = false };

            Assert.False(input.Clone().ShiftDeadlineForHolidays);
        }

        [Fact]
        public async Task CalculateInterestAsync_ShiftEnabled_CountsFromNextBusinessDayAfterDeadline()
        {
            // Termin w niedzielę 10.01.2021 przesuwa się na poniedziałek 11.01; odsetki za 12.01-9.02 (29 dni):
            // 1000 × 5,6% × 29 / 365 = 4,449... -> 4,45 (bez przesunięcia byłoby 4,60 za 30 dni).
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = true };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(4.45m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_ShiftEnabledByDefault()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9) };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(4.45m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_ShiftEnabled_PaymentOnShiftedDeadline_ReturnsZeroWithoutReadingRates()
        {
            // Termin w niedzielę 10.01.2021 upływa w poniedziałek 11.01, więc wpłata 11.01 jest w terminie.
            var provider = FakeRateProvider.Failing(new InvalidOperationException("Dostawca stóp nie powinien być wywołany."));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 1, 11), ShiftDeadlineForHolidays = true };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(0m, result);
            Assert.Equal(0, provider.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_ShiftDisabled_PaymentOnDayAfterDeadline_CountsOneDay()
        {
            // Bez przesunięcia ten sam przypadek (termin 10.01, wpłata 11.01) daje odsetki za jeden dzień: 1000 × 5,6% / 365 = 0,153... -> 0,15.
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 1, 11), ShiftDeadlineForHolidays = false };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(0.15m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_ShiftEnabled_DoesNotModifyInput()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9) };

            await calculator.CalculateInterestAsync(input);

            Assert.Equal(new DateTime(2021, 1, 10), input.DateStart);
        }

        [Fact]
        public async Task CalculateInterestAsync_ShiftEnabled_DeadlineOnBusinessDay_IsNotShifted()
        {
            // 11.01.2021 to poniedziałek, więc wynik jest taki sam z przesunięciem i bez: 1000 × 5,6% × 29 / 365 = 4,45.
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var shifted = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 11), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = true };
            var literal = shifted.Clone();
            literal.ShiftDeadlineForHolidays = false;

            Assert.Equal(4.45m, await calculator.CalculateInterestAsync(shifted));
            Assert.Equal(4.45m, await calculator.CalculateInterestAsync(literal));
        }

        // Rodzaje odsetek. Termin 10.01.2021 to niedziela, więc te testy liczą bez przesunięcia terminu.

        [Fact]
        public void InterestType_IsStatutoryDelayByDefault()
        {
            Assert.Equal(InterestType.StatutoryDelay, new InterestCalculationInput().InterestType);
        }

        [Fact]
        public void Clone_CopiesInterestType()
        {
            var input = new InterestCalculationInput { InterestType = InterestType.MaximumCapital };

            Assert.Equal(InterestType.MaximumCapital, input.Clone().InterestType);
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay, 460)]   // 1000 × 5,6% × 30 / 365
        [InlineData(InterestType.StatutoryCapital, 296)] // 1000 × 3,6% × 30 / 365
        [InlineData(InterestType.MaximumCapital, 592)]   // 1000 × 7,2% × 30 / 365
        [InlineData(InterestType.MaximumDelay, 921)]     // 1000 × 11,2% × 30 / 365
        public async Task CalculateInterestAsync_UsesInterestTypeFromInput(InterestType interestType, int expectedCents)
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput
            {
                Amount = 1000m,
                DateStart = new DateTime(2021, 1, 10),
                DateEnd = new DateTime(2021, 2, 9),
                InterestType = interestType,
                ShiftDeadlineForHolidays = false
            };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(expectedCents / 100m, result);
        }

        // Odsetki podatkowe: liczone ze stopy lombardowej, w pełnych złotych, zawsze przy 365 dniach w roku.
        // Termin 6.02.2016 to sobota: w prawie podatkowym przesuwa się na poniedziałek 8.02 także w 2016 r.

        private static InterestCalculationInput TaxInput(InterestType type, bool shift) => new InterestCalculationInput
        {
            Amount = 100000m,
            DateStart = new DateTime(2016, 2, 6),
            DateEnd = new DateTime(2016, 3, 8),
            InterestType = type,
            ShiftDeadlineForHolidays = shift
        };

        [Fact]
        public async Task CalculateInterestAsync_TaxInterest_ShiftsSaturdayDeadlineIn2016()
        {
            // Odsetki za 9.02-8.03 (29 dni): 100000 × 8% × 29 / 365 = 635,6 -> 636.
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2015, 3, 5), 1.5m, 2.5m));
            var calculator = new LocalInterestCalculator(provider);

            var result = await calculator.CalculateInterestAsync(TaxInput(InterestType.TaxBasic, shift: true));

            Assert.Equal(636m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_TaxInterest_ShiftDisabled_CountsFromLiteralDeadline()
        {
            // 31 dni: 100000 × 8% × 31 / 365 = 679,45 -> 679.
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2015, 3, 5), 1.5m, 2.5m));
            var calculator = new LocalInterestCalculator(provider);

            var result = await calculator.CalculateInterestAsync(TaxInput(InterestType.TaxBasic, shift: false));

            Assert.Equal(679m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_CivilInterest_DoesNotShiftSaturdayIn2016()
        {
            // W prawie cywilnym sobota przesuwa termin dopiero od 2017 r.: 31 dni, 100000 × 7% × 31 / 366 = 592,90.
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2015, 3, 5), 1.5m, 2.5m));
            var calculator = new LocalInterestCalculator(provider);

            var result = await calculator.CalculateInterestAsync(TaxInput(InterestType.StatutoryDelay, shift: true));

            Assert.Equal(592.90m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_TaxInterest_RatesWithoutLombard_ThrowsBusinessException()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2015, 3, 5), 1.5m));
            var calculator = new LocalInterestCalculator(provider);

            await Assert.ThrowsAsync<BusinessException>(() => calculator.CalculateInterestAsync(TaxInput(InterestType.TaxBasic, shift: true)));
        }
    }
}
