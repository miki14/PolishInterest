using System;
using System.Collections.Generic;
using System.Threading;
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

            public CancellationToken LastToken { get; private set; }

            public static FakeRateProvider With(params InterestRatePeriod[] rates)
                => new FakeRateProvider(() => Task.FromResult<IReadOnlyList<InterestRatePeriod>>(rates));

            public static FakeRateProvider Failing(Exception exception)
                => new FakeRateProvider(() => Task.FromException<IReadOnlyList<InterestRatePeriod>>(exception));

            public Task<IReadOnlyList<InterestRatePeriod>> GetRatesAsync(CancellationToken cancellationToken = default)
            {
                CallCount++;
                LastToken = cancellationToken;
                return _getRates();
            }
        }

        [Fact]
        public async Task CalculateInterestAsync_NullInput_Throws()
        {
            var calculator = new LocalInterestCalculator(FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m)));

            await Assert.ThrowsAsync<ArgumentNullException>(() => calculator.CalculateInterestAsync(null!));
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
        public async Task CalculateInterestAsync_PassesCancellationTokenToProvider()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 11), DateEnd = new DateTime(2021, 2, 9) };
            using var cancellation = new CancellationTokenSource();

            await calculator.CalculateInterestAsync(input, cancellation.Token);

            Assert.Equal(cancellation.Token, provider.LastToken);
        }

        [Fact]
        public async Task CalculateInterestAsync_CanceledToken_ThrowsWithoutReadingRates()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 11), DateEnd = new DateTime(2021, 2, 9) };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => calculator.CalculateInterestAsync(input, new CancellationToken(canceled: true)));
            Assert.Equal(0, provider.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_MissingDateEnd_Throws()
        {
            var calculator = new LocalInterestCalculator();
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 11) };

            await Assert.ThrowsAsync<ArgumentException>(() => calculator.CalculateInterestAsync(input));
        }

        [Fact]
        public async Task CalculateInterestAsync_UnknownInterestType_ThrowsAlsoForPaymentOnTime()
        {
            var calculator = new LocalInterestCalculator();
            var input = new InterestCalculationInput
            {
                Amount = 1000m,
                DateStart = new DateTime(2021, 2, 9),
                DateEnd = new DateTime(2021, 2, 9),
                InterestType = (InterestType)99
            };

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => calculator.CalculateInterestAsync(input));
        }

        // Wybór źródła stóp ustawia się raz, przy tworzeniu kalkulatora (LocalInterestCalculatorOptions).

        [Fact]
        public void Options_Defaults_AreEmbeddedRatesAndDefaultCacheDuration()
        {
            var options = new LocalInterestCalculatorOptions();

            Assert.False(options.UseOnlineRates);
            Assert.Equal(NbpRateProvider.DefaultCacheDuration, options.OnlineCacheDuration);
        }

        [Fact]
        public async Task CalculateInterestAsync_OptionsWithoutOnlineRates_UsesEmbeddedRates()
        {
            // Stopa referencyjna 1,5% w styczniu 2016 daje 7%; 1000 × 7% × 30 / 366 = 5,74. Bez internetu.
            var calculator = new LocalInterestCalculator(new LocalInterestCalculatorOptions { UseOnlineRates = false });
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2015, 12, 31), DateEnd = new DateTime(2016, 1, 30) };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(5.74m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_OnlineOptions_DoNotContactNbpWhenCreatedOrWhenPaymentIsOnTime()
        {
            // Stopy z NBP są pobierane dopiero przy pierwszym liczeniu, które ich potrzebuje; wpłata w terminie ich nie potrzebuje.
            var calculator = new LocalInterestCalculator(new LocalInterestCalculatorOptions { UseOnlineRates = true });
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 2, 9), DateEnd = new DateTime(2021, 2, 9) };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(0m, result);
        }

        [Fact]
        public void Constructor_NullOptions_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new LocalInterestCalculator((LocalInterestCalculatorOptions)null!));
        }

        [Fact]
        public void Constructor_OnlineOptionsWithNegativeCacheDuration_Throws()
        {
            var options = new LocalInterestCalculatorOptions { UseOnlineRates = true, OnlineCacheDuration = TimeSpan.FromSeconds(-1) };

            Assert.Throws<ArgumentOutOfRangeException>(() => new LocalInterestCalculator(options));
        }

        [Fact]
        public async Task CalculateInterestAsync_CustomProvider_FailureIsNotHidden()
        {
            // Awaria źródła stóp (np. NBP) kończy się wyjątkiem, bez cichego powrotu do innych stóp.
            var provider = FakeRateProvider.Failing(new InvalidOperationException("NBP niedostępne"));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };

            await Assert.ThrowsAsync<InvalidOperationException>(() => calculator.CalculateInterestAsync(input));
        }

        [Fact]
        public async Task CalculateInterestAsync_ProviderCalledOncePerCalculation_AndNotForPaymentOnTime()
        {
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var late = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9), ShiftDeadlineForHolidays = false };
            var onTime = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 2, 9), DateEnd = new DateTime(2021, 2, 9) };

            await calculator.CalculateInterestAsync(late);
            await calculator.CalculateInterestAsync(late);
            await calculator.CalculateInterestAsync(onTime);

            Assert.Equal(2, provider.CallCount);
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

        // Odsetki w transakcjach handlowych: stopa z pierwszego dnia półrocza na całe półrocze.

        private static FakeRateProvider RatesFor2025To2026()
            => FakeRateProvider.With(
                new InterestRatePeriod(new DateTime(2025, 5, 8), 5.25m),
                new InterestRatePeriod(new DateTime(2025, 12, 4), 4.00m),
                new InterestRatePeriod(new DateTime(2026, 3, 5), 3.75m));

        [Fact]
        public async Task CalculateInterestAsync_CommercialTransaction_UsesHalfYearRate()
        {
            // Termin w piątek 10.07.2026; 30 dni po 13,75%: 8000 × 13,75% × 30 / 365 = 90,41
            var calculator = new LocalInterestCalculator(RatesFor2025To2026());
            var input = new InterestCalculationInput
            {
                Amount = 8000m,
                DateStart = new DateTime(2026, 7, 10),
                DateEnd = new DateTime(2026, 8, 9),
                InterestType = InterestType.CommercialTransaction
            };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(90.41m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_CommercialTransactionPublicHealthcare_UsesEightPoints()
        {
            // 10000 × 11,75% × 30 / 365 = 96,58
            var calculator = new LocalInterestCalculator(RatesFor2025To2026());
            var input = new InterestCalculationInput
            {
                Amount = 10000m,
                DateStart = new DateTime(2026, 7, 10),
                DateEnd = new DateTime(2026, 8, 9),
                InterestType = InterestType.CommercialTransactionPublicHealthcare
            };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(96.58m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_CommercialTransaction_ShiftsDeadlineFromSaturday()
        {
            // Termin w sobotę 20.06.2026 przesuwa się na poniedziałek 22.06; odsetki za 23-30.06 (8 dni po 14%: 30,68) i 1-10.07 (10 dni po 13,75%: 37,67) = 68,35
            var calculator = new LocalInterestCalculator(RatesFor2025To2026());
            var input = new InterestCalculationInput
            {
                Amount = 10000m,
                DateStart = new DateTime(2026, 6, 20),
                DateEnd = new DateTime(2026, 7, 10),
                InterestType = InterestType.CommercialTransaction
            };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(68.35m, result);
        }

        [Fact]
        public async Task CalculateInterestAsync_CommercialTransaction_PaymentOnTime_ReturnsZeroWithoutReadingRates()
        {
            var provider = FakeRateProvider.Failing(new InvalidOperationException("Dostawca stóp nie powinien być wywołany."));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput
            {
                Amount = 8000m,
                DateStart = new DateTime(2026, 7, 10),
                DateEnd = new DateTime(2026, 7, 10),
                InterestType = InterestType.CommercialTransaction
            };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(0m, result);
            Assert.Equal(0, provider.CallCount);
        }

        [Fact]
        public async Task CalculateInterestAsync_CommercialTransaction_DefaultConstructor_UsesEmbeddedRates()
        {
            // Stopy zaszyte w bibliotece: 3,75% od 5.03.2026, czyli stawka 13,75% w II półroczu 2026: 8000 × 13,75% × 30 / 365 = 90,41
            var calculator = new LocalInterestCalculator();
            var input = new InterestCalculationInput
            {
                Amount = 8000m,
                DateStart = new DateTime(2026, 7, 10),
                DateEnd = new DateTime(2026, 8, 9),
                InterestType = InterestType.CommercialTransaction
            };

            var result = await calculator.CalculateInterestAsync(input);

            Assert.Equal(90.41m, result);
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
