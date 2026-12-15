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

        [Fact]
        public async Task CalculateInterestAsync_UsesRatesFromProvider()
        {
            // 1000 × 5,6% × 30 / 365 = 4,60
            var provider = FakeRateProvider.With(new InterestRatePeriod(new DateTime(2021, 1, 1), 0.1m));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9) };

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
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9) };

            await Assert.ThrowsAsync<BusinessException>(() => calculator.CalculateInterestAsync(input));
        }

        [Fact]
        public async Task CalculateInterestAsync_ProviderFailure_Propagates()
        {
            var provider = FakeRateProvider.Failing(new InvalidOperationException("baza niedostępna"));
            var calculator = new LocalInterestCalculator(provider);
            var input = new InterestCalculationInput { Amount = 1000m, DateStart = new DateTime(2021, 1, 10), DateEnd = new DateTime(2021, 2, 9) };

            await Assert.ThrowsAsync<InvalidOperationException>(() => calculator.CalculateInterestAsync(input));
        }
    }
}
