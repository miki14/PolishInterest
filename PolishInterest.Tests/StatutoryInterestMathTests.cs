using System;
using Xunit;

namespace PolishInterest.Tests
{
    public class StatutoryInterestMathTests
    {
        // Kwoty w komentarzach liczone ręcznie: kwota × (stopa referencyjna + 5,5) / 100 × dni / dni_w_roku.
        private static InterestRatePeriod Rate(int year, int month, int day, decimal referencePercent)
            => new InterestRatePeriod(new DateTime(year, month, day), referencePercent);

        private static InterestRatePeriod[] Rates(params InterestRatePeriod[] rates) => rates;

        [Fact]
        public void SingleSegment_NonLeapYear_DividesBy365()
        {
            // 1000 × 5,6% × 30 / 365 = 4,6027...
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates);

            Assert.Equal(4.60m, result);
        }

        [Fact]
        public void SingleSegment_LeapYear_DividesBy366()
        {
            // 1000 × 11,25% × 30 / 366 = 9,2213... (przy dzieleniu przez 365 wyszłoby 9,25)
            var rates = Rates(Rate(2024, 1, 1, 5.75m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2024, 2, 1), new DateTime(2024, 3, 2), rates);

            Assert.Equal(9.22m, result);
        }

        [Fact]
        public void PeriodAcrossNewYear_UsesDaysInYearOfEachPart()
        {
            // 1000 × 11,5% × (11 / 365 + 10 / 366) = 6,6078... (11 dni 2023: 21-31 grudnia, 10 dni 2024: 1-10 stycznia)
            var rates = Rates(Rate(2022, 1, 1, 6.0m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2023, 12, 20), new DateTime(2024, 1, 10), rates);

            Assert.Equal(6.61m, result);
        }

        [Fact]
        public void PeriodAcrossRateChange_SplitsAtFirstDayOfNewRate()
        {
            // 8 dni (21-28 lutego) po 5,6% i 10 dni (1-10 marca) po 6,0%: 1000 × (0,056 × 8 + 0,06 × 10) / 365 = 2,8712...
            var rates = Rates(Rate(2021, 1, 1, 0.1m), Rate(2021, 3, 1, 0.5m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 2, 20), new DateTime(2021, 3, 10), rates);

            Assert.Equal(2.87m, result);
        }

        [Fact]
        public void InterestStartsDayAfterStartDate_AndIncludesEndDate()
        {
            // Jeden dzień odsetek: termin 10-go, wpłata 11-go. 1000 × 5,6% × 1 / 365 = 0,1534...
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 5, 10), new DateTime(2021, 5, 11), rates);

            Assert.Equal(0.15m, result);
        }

        [Fact]
        public void TimeOfDayIsIgnored()
        {
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            var withTime = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10, 23, 59, 0), new DateTime(2021, 2, 9, 0, 1, 0), rates);
            var withoutTime = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates);

            Assert.Equal(withoutTime, withTime);
        }

        [Fact]
        public void RoundsHalfAwayFromZero()
        {
            // 18,25 × 10% × 1 / 365 = 0,005 dokładnie - zaokrąglenie połówki w górę daje 0,01 (zaokrąglenie bankierskie dałoby 0,00)
            var rates = Rates(Rate(2021, 1, 1, 4.5m));

            var result = StatutoryInterestMath.Calculate(18.25m, new DateTime(2021, 5, 10), new DateTime(2021, 5, 11), rates);

            Assert.Equal(0.01m, result);
        }

        [Fact]
        public void RoundsEachRateSegmentSeparately_LikeGofin()
        {
            // Stopa 4,00% do 4.03.2026 (9,5%) i 3,75% od 5.03.2026 (9,25%), kwota 119,42:
            // 63 dni × 9,5% = 1,958... -> 1,96 oraz 21 dni × 9,25% = 0,635... -> 0,64, razem 2,60 (gdybyśmy zaokrąglali sumę raz, wyszłoby 2,59).
            var rates = Rates(Rate(2025, 12, 4, 4.00m), Rate(2026, 3, 5, 3.75m));

            var result = StatutoryInterestMath.Calculate(119.42m, new DateTime(2025, 12, 31), new DateTime(2026, 3, 25), rates);

            Assert.Equal(2.60m, result);
        }

        [Fact]
        public void SameRateAcrossNewYear_IsRoundedOnceForTheWholeRateSegment()
        {
            // Jedna stopa (11,5%) po obu stronach 1 stycznia: dzień 2023 = 0,3148 (/365), dzień 2024 = 0,3139 (/366), razem 0,6286 -> 0,63.
            // Zaokrąglenie osobno każdej części roku dawałoby 0,31 + 0,31 = 0,62, a gofin nie dzieli okresu o tej samej stopie.
            var rates = Rates(Rate(2022, 1, 1, 6.0m));

            var result = StatutoryInterestMath.Calculate(999m, new DateTime(2023, 12, 30), new DateTime(2024, 1, 1), rates);

            Assert.Equal(0.63m, result);
        }

        [Fact]
        public void FirstSupportedDay_IsAllowed()
        {
            // Termin 31.12.2015 -> pierwszy dzień odsetek 1.01.2016 (rok przestępny). 1000 × 7% × 11 / 366 = 2,1038...
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2015, 12, 31), new DateTime(2016, 1, 11), rates);

            Assert.Equal(2.10m, result);
        }

        [Fact]
        public void PeriodStartingBeforeFirstSupportedDate_Throws()
        {
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            Assert.Throws<BusinessException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2015, 12, 30), new DateTime(2016, 1, 5), rates));
        }

        [Theory]
        [InlineData(2021, 5, 10, 2021, 5, 10)] // ten sam dzień
        [InlineData(2021, 5, 11, 2021, 5, 10)] // wpłata przed terminem
        public void PaymentNotAfterDeadline_ReturnsZero_WithoutNeedingRates(int y1, int m1, int d1, int y2, int m2, int d2)
        {
            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(y1, m1, d1), new DateTime(y2, m2, d2), Rates());

            Assert.Equal(0m, result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void NonPositiveAmount_ReturnsZero(int amount)
        {
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            var result = StatutoryInterestMath.Calculate(amount, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates);

            Assert.Equal(0m, result);
        }

        [Fact]
        public void NoRates_Throws()
        {
            Assert.Throws<BusinessException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), Rates()));
        }

        [Fact]
        public void NullRates_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), null!));
        }

        [Fact]
        public void FirstRateStartsAfterFirstInterestDay_Throws()
        {
            var rates = Rates(Rate(2021, 1, 20, 0.1m));

            Assert.Throws<BusinessException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates));
        }

        [Fact]
        public void UnsortedRates_Throws()
        {
            var rates = Rates(Rate(2021, 3, 1, 0.5m), Rate(2021, 1, 1, 0.1m));

            Assert.Throws<ArgumentException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 2, 20), new DateTime(2021, 3, 10), rates));
        }

        [Fact]
        public void DuplicateRateDates_Throws()
        {
            var rates = Rates(Rate(2021, 1, 1, 0.1m), Rate(2021, 1, 1, 0.5m));

            Assert.Throws<ArgumentException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 2, 20), new DateTime(2021, 3, 10), rates));
        }

        [Fact]
        public void RateChangeAndNewYearInOnePeriod_SplitsAtBoth()
        {
            // Stopa 6,0% (11,5%) do 31.12.2023 i 5,75% (11,25%) od 1.01.2024.
            // Odcinki: 21-31.12.2023 (11 dni / 365) i 1-10.01.2024 (10 dni / 366): 1000 × (0,115 × 11 / 365 + 0,1125 × 10 / 366) = 3,4658 + 3,0738 = 6,5396...
            var rates = Rates(Rate(2022, 1, 1, 6.0m), Rate(2024, 1, 1, 5.75m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2023, 12, 20), new DateTime(2024, 1, 10), rates);

            Assert.Equal(6.54m, result);
        }

        // Rodzaje odsetek: kwota × (stopa referencyjna + dodatek) × mnożnik / 100 × dni / dni_w_roku, gdzie dodatek to 5,5 (za opóźnienie)
        // albo 3,5 (kapitałowe), a mnożnik to 1 (ustawowe) albo 2 (maksymalne). Oczekiwane kwoty w groszach, liczone ręcznie.

        [Theory]
        [InlineData(InterestType.StatutoryDelay, 460)]   // 1000 × 5,6% × 30 / 365 = 4,6027...
        [InlineData(InterestType.StatutoryCapital, 296)] // 1000 × 3,6% × 30 / 365 = 2,9589...
        [InlineData(InterestType.MaximumCapital, 592)]   // 1000 × 7,2% × 30 / 365 = 5,9178...
        [InlineData(InterestType.MaximumDelay, 921)]     // 1000 × 11,2% × 30 / 365 = 9,2055...
        public void InterestTypes_SingleSegment_NonLeapYear(InterestType interestType, int expectedCents)
        {
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, interestType);

            Assert.Equal(expectedCents / 100m, result);
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay, 922)]   // 1000 × 11,25% × 30 / 366 = 9,2213...
        [InlineData(InterestType.StatutoryCapital, 758)] // 1000 × 9,25% × 30 / 366 = 7,5819...
        [InlineData(InterestType.MaximumCapital, 1516)]  // 1000 × 18,5% × 30 / 366 = 15,1639...
        [InlineData(InterestType.MaximumDelay, 1844)]    // 1000 × 22,5% × 30 / 366 = 18,4426...
        public void InterestTypes_LeapYear_DivideBy366(InterestType interestType, int expectedCents)
        {
            var rates = Rates(Rate(2024, 1, 1, 5.75m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2024, 2, 1), new DateTime(2024, 3, 2), rates, interestType);

            Assert.Equal(expectedCents / 100m, result);
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay, 654)]   // 3,4658 + 3,0738
        [InlineData(InterestType.StatutoryCapital, 539)] // 1000 × (0,095 × 11 / 365 + 0,0925 × 10 / 366) = 2,8630 + 2,5273
        [InlineData(InterestType.MaximumCapital, 1078)]  // 1000 × (0,19 × 11 / 365 + 0,185 × 10 / 366) = 5,7260 + 5,0546
        [InlineData(InterestType.MaximumDelay, 1308)]    // 1000 × (0,23 × 11 / 365 + 0,225 × 10 / 366) = 6,9315 + 6,1475
        public void InterestTypes_RateChangeAndNewYearInOnePeriod_SplitAtBoth(InterestType interestType, int expectedCents)
        {
            // Stopa referencyjna 6,0% do 31.12.2023 i 5,75% od 1.01.2024; odcinki: 11 dni 2023 (/365) i 10 dni 2024 (/366).
            var rates = Rates(Rate(2022, 1, 1, 6.0m), Rate(2024, 1, 1, 5.75m));

            var result = StatutoryInterestMath.Calculate(1000m, new DateTime(2023, 12, 20), new DateTime(2024, 1, 10), rates, interestType);

            Assert.Equal(expectedCents / 100m, result);
        }

        [Fact]
        public void StatutoryCapital_RoundsEachRateSegmentSeparately()
        {
            // Stopa 4,00% do 4.03.2026 (7,5%) i 3,75% od 5.03.2026 (7,25%), kwota 119,42:
            // 63 dni × 7,5% = 1,5459... -> 1,55 oraz 21 dni × 7,25% = 0,4981... -> 0,50, razem 2,05 (zaokrąglenie sumy raz dałoby 2,04).
            var rates = Rates(Rate(2025, 12, 4, 4.00m), Rate(2026, 3, 5, 3.75m));

            var result = StatutoryInterestMath.Calculate(119.42m, new DateTime(2025, 12, 31), new DateTime(2026, 3, 25), rates, InterestType.StatutoryCapital);

            Assert.Equal(2.05m, result);
        }

        [Fact]
        public void CalculateWithoutInterestType_IsStatutoryDelay()
        {
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            var withoutType = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates);
            var withType = StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.StatutoryDelay);

            Assert.Equal(withType, withoutType);
            Assert.Equal(4.60m, withoutType);
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay)]
        [InlineData(InterestType.StatutoryCapital)]
        [InlineData(InterestType.MaximumCapital)]
        [InlineData(InterestType.MaximumDelay)]
        public void InterestTypes_PeriodStartingBeforeFirstSupportedDate_Throws(InterestType interestType)
        {
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            Assert.Throws<BusinessException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2015, 12, 30), new DateTime(2016, 1, 5), rates, interestType));
        }

        [Fact]
        public void TaxInterestType_Throws()
        {
            // Odsetki podatkowe liczy TaxInterestMath (inne zasady dni i zaokrąglania), więc ta metoda ich nie obsługuje.
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.TaxBasic));
        }

        [Fact]
        public void UnknownInterestType_Throws()
        {
            var rates = Rates(Rate(2021, 1, 1, 0.1m));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => StatutoryInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, (InterestType)99));
        }
    }
}
