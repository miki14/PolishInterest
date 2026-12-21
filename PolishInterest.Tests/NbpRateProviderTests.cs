using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace PolishInterest.Tests
{
    public class NbpRateProviderTests
    {
        private sealed class FakeSource : IReferenceRateSource
        {
            private readonly Func<IReadOnlyList<ReferenceRateEntry>> _get;

            public FakeSource(Func<IReadOnlyList<ReferenceRateEntry>> get) => _get = get;

            public FakeSource(params ReferenceRateEntry[] entries) : this(() => entries) { }

            public int CallCount { get; private set; }

            public string Name => "Test";

            public Task<IReadOnlyList<ReferenceRateEntry>> GetRatesAsync(CancellationToken cancellationToken = default)
            {
                CallCount++;

                try
                {
                    return Task.FromResult(_get());
                }
                catch (Exception exception)
                {
                    return Task.FromException<IReadOnlyList<ReferenceRateEntry>>(exception);
                }
            }
        }

        private static ReferenceRateEntry Entry(int year, int month, int day, decimal percent)
            => new ReferenceRateEntry(new DateTime(year, month, day), percent);

        private static FakeSource ValidSource() => new FakeSource(Entry(2015, 3, 5, 1.5m), Entry(2025, 12, 4, 4.0m));

        [Fact]
        public async Task GetRatesAsync_ReturnsRatesFromSource()
        {
            var provider = new NbpRateProvider(ValidSource());

            var result = await provider.GetRatesAsync();

            Assert.Equal(
                new[] { new InterestRatePeriod(new DateTime(2015, 3, 5), 1.5m), new InterestRatePeriod(new DateTime(2025, 12, 4), 4.0m) },
                result.ToArray());
        }

        [Fact]
        public async Task GetRatesAsync_UnsortedSource_ReturnsRatesSortedByDate()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2025, 12, 4, 4.0m), Entry(2015, 3, 5, 1.5m)));

            var result = await provider.GetRatesAsync();

            Assert.Equal(new[] { 1.5m, 4.0m }, result.Select(x => x.ReferenceRatePercent).ToArray());
        }

        [Fact]
        public async Task GetRatesAsync_SecondCallWithinCacheDuration_DoesNotAskSourceAgain()
        {
            var source = ValidSource();
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));

            var first = await provider.GetRatesAsync();
            var second = await provider.GetRatesAsync();

            Assert.Equal(1, source.CallCount);
            Assert.Same(first, second);
        }

        [Fact]
        public async Task GetRatesAsync_AfterCacheExpires_AsksSourceAgain()
        {
            var source = ValidSource();
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1), () => now);

            await provider.GetRatesAsync();
            now = now.AddMinutes(59);
            await provider.GetRatesAsync();
            Assert.Equal(1, source.CallCount);

            now = now.AddMinutes(2);
            await provider.GetRatesAsync();

            Assert.Equal(2, source.CallCount);
        }

        [Fact]
        public async Task GetRatesAsync_ZeroCacheDuration_AsksSourceEveryTime()
        {
            var source = ValidSource();
            var provider = new NbpRateProvider(source, TimeSpan.Zero);

            await provider.GetRatesAsync();
            await provider.GetRatesAsync();

            Assert.Equal(2, source.CallCount);
        }

        [Fact]
        public async Task GetRatesAsync_SourceFailure_Propagates_AndNextCallRetries()
        {
            bool fail = true;
            var source = new FakeSource(() => fail
                ? throw new InvalidOperationException("NBP niedostępne")
                : new[] { Entry(2025, 12, 4, 4.0m) });
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());

            fail = false;
            var result = await provider.GetRatesAsync();

            Assert.Single(result);
            Assert.Equal(2, source.CallCount);
        }

        [Fact]
        public async Task GetRatesAsync_EmptyHistory_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource());

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());
        }

        [Fact]
        public async Task GetRatesAsync_InvalidDataIsNotCached()
        {
            var source = new FakeSource(Entry(2025, 12, 4, 40m));
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());

            Assert.Equal(2, source.CallCount);
        }

        [Fact]
        public async Task GetRatesAsync_RateAndStepAtLimits_AreAccepted()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2020, 1, 1, 22m), Entry(2020, 2, 1, 25m), Entry(2020, 3, 1, 22m)));

            var result = await provider.GetRatesAsync();

            Assert.Equal(3, result.Count);
        }

        [Fact]
        public async Task GetRatesAsync_ZeroRate_IsAccepted()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2020, 1, 1, 0m)));

            var result = await provider.GetRatesAsync();

            Assert.Single(result);
        }

        [Fact]
        public async Task GetRatesAsync_NegativeRate_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2020, 1, 1, -0.1m)));

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());
        }

        [Fact]
        public async Task GetRatesAsync_RateAboveLimit_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2020, 1, 1, 25.01m)));

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());
        }

        [Fact]
        public async Task GetRatesAsync_StepLargerThanThreePoints_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2020, 1, 1, 1.0m), Entry(2020, 2, 1, 4.5m)));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());

            Assert.Contains("2020-02-01", exception.Message);
        }

        [Fact]
        public async Task GetRatesAsync_DuplicateDates_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(Entry(2020, 1, 1, 1.0m), Entry(2020, 1, 1, 1.0m)));

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());
        }

        [Fact]
        public async Task GetRatesAsync_LombardRate_IsCopiedToPeriods()
        {
            var provider = new NbpRateProvider(new FakeSource(
                new ReferenceRateEntry(new DateTime(2015, 3, 5), 1.5m, 2.5m),
                new ReferenceRateEntry(new DateTime(2025, 12, 4), 4.0m)));

            var result = await provider.GetRatesAsync();

            Assert.Equal(
                new[] { new InterestRatePeriod(new DateTime(2015, 3, 5), 1.5m, 2.5m), new InterestRatePeriod(new DateTime(2025, 12, 4), 4.0m) },
                result.ToArray());
            Assert.Equal(2.5m, result[0].LombardRatePercent);
            Assert.Null(result[1].LombardRatePercent);
        }

        [Fact]
        public async Task GetRatesAsync_LombardRateAndStepAtLimits_AreAccepted()
        {
            var provider = new NbpRateProvider(new FakeSource(
                new ReferenceRateEntry(new DateTime(2020, 1, 1), 20m, 26m),
                new ReferenceRateEntry(new DateTime(2020, 2, 1), 21m, 30m),
                new ReferenceRateEntry(new DateTime(2020, 3, 1), 20m, 26m)));

            var result = await provider.GetRatesAsync();

            Assert.Equal(3, result.Count);
        }

        [Fact]
        public async Task GetRatesAsync_LombardRateAboveLimit_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(new ReferenceRateEntry(new DateTime(2020, 1, 1), 5m, 30.01m)));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());

            Assert.Contains("lombardow", exception.Message);
        }

        [Fact]
        public async Task GetRatesAsync_NegativeLombardRate_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(new ReferenceRateEntry(new DateTime(2020, 1, 1), 5m, -0.1m)));

            await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());
        }

        [Fact]
        public async Task GetRatesAsync_LombardStepLargerThanFourPoints_Throws()
        {
            var provider = new NbpRateProvider(new FakeSource(
                new ReferenceRateEntry(new DateTime(2020, 1, 1), 1.0m, 2.0m),
                new ReferenceRateEntry(new DateTime(2020, 2, 1), 2.0m, 6.5m)));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRatesAsync());

            Assert.Contains("2020-02-01", exception.Message);
        }

        // Źródło, które odpowiada dopiero, gdy test ustawi wynik - pozwala utrzymać pobranie "w toku".
        private sealed class PendingSource : IReferenceRateSource
        {
            public TaskCompletionSource<IReadOnlyList<ReferenceRateEntry>> Result { get; }
                = new TaskCompletionSource<IReadOnlyList<ReferenceRateEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);

            public int CallCount;

            public string Name => "Test";

            public Task<IReadOnlyList<ReferenceRateEntry>> GetRatesAsync(CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref CallCount);
                return Result.Task;
            }
        }

        [Fact]
        public async Task GetRatesAsync_ConcurrentCalls_ShareOneFetch()
        {
            var source = new PendingSource();
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));

            var first = provider.GetRatesAsync();
            var second = provider.GetRatesAsync();
            source.Result.SetResult(new[] { Entry(2025, 12, 4, 4.0m) });

            Assert.Same(await first, await second);
            Assert.Equal(1, source.CallCount);
        }

        [Fact]
        public async Task GetRatesAsync_ConcurrentCalls_ShareFailure()
        {
            var source = new PendingSource();
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));

            var first = provider.GetRatesAsync();
            var second = provider.GetRatesAsync();
            source.Result.SetException(new InvalidOperationException("NBP niedostępne"));

            await Assert.ThrowsAsync<InvalidOperationException>(() => first);
            await Assert.ThrowsAsync<InvalidOperationException>(() => second);
            Assert.Equal(1, source.CallCount);
        }

        [Fact]
        public async Task GetRatesAsync_CanceledCaller_DoesNotCancelSharedFetch()
        {
            var source = new PendingSource();
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));
            using var cancellation = new CancellationTokenSource();

            var canceled = provider.GetRatesAsync(cancellation.Token);
            var other = provider.GetRatesAsync();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled);

            source.Result.SetResult(new[] { Entry(2025, 12, 4, 4.0m) });

            Assert.Single(await other);
            Assert.Equal(1, source.CallCount);
        }

        [Fact]
        public void Constructor_NegativeCacheDuration_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NbpRateProvider(ValidSource(), TimeSpan.FromSeconds(-1)));
        }

        [Fact]
        public void Constructor_NullSource_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NbpRateProvider(null!));
        }

        [Fact]
        public void PublicConstructors_DoNotFetchAnythingUntilFirstCall()
        {
            // Konstruktory publiczne tworzą źródło NBP, ale nic nie pobierają (test nie wymaga internetu).
            Assert.NotNull(new NbpRateProvider());
            Assert.NotNull(new NbpRateProvider(TimeSpan.FromMinutes(5)));
            Assert.NotNull(new NbpRateProvider(TimeSpan.Zero));
        }

        [Fact]
        public void PublicConstructor_NegativeCacheDuration_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NbpRateProvider(TimeSpan.FromSeconds(-1)));
        }

        [Fact]
        public async Task GetRatesAsync_CancelableTokenThatIsNotCanceled_ReturnsRates()
        {
            var source = new PendingSource();
            var provider = new NbpRateProvider(source, TimeSpan.FromHours(1));
            using var cancellation = new CancellationTokenSource();

            var pending = provider.GetRatesAsync(cancellation.Token);
            source.Result.SetResult(new[] { Entry(2025, 12, 4, 4.0m) });

            Assert.Single(await pending);
            Assert.Equal(1, source.CallCount);
        }
    }
}
