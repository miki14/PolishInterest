using System;
using Xunit;

namespace PolishInterest.Tests
{
    public class CommercialInterestMathTests
    {
        // Kwoty w komentarzach liczone ręcznie: kwota × (stopa referencyjna z pierwszego dnia półrocza + dodatek) / 100 × dni / dni_w_roku.
        private static InterestRatePeriod Rate(int year, int month, int day, decimal referencePercent)
            => new InterestRatePeriod(new DateTime(year, month, day), referencePercent);

        private static InterestRatePeriod[] Rates(params InterestRatePeriod[] rates) => rates;

        // Stopy referencyjne NBP z lat 2025-2026 (1.07.2025: 5,25%, 4.12.2025: 4,00%, 5.03.2026: 3,75%),
        // czyli stawki handlowe 15,25% (II półrocze 2025), 14% (I półrocze 2026) i 13,75% (II półrocze 2026).
        private static InterestRatePeriod[] Rates2025To2026() => Rates(Rate(2025, 5, 8, 5.25m), Rate(2025, 12, 4, 4.00m), Rate(2026, 3, 5, 3.75m));

        [Fact]
        public void SecondHalf2026_UsesRateFromFirstOfJuly()
        {
            // 30 dni (11.07-9.08): 8000 × 13,75% × 30 / 365 = 90,41
            var result = CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026());

            Assert.Equal(90.41m, result);
        }

        [Fact]
        public void SecondHalf2026_PublicHealthcareDebtor_UsesEightPoints()
        {
            // 10000 × 11,75% × 30 / 365 = 96,58
            var result = CommercialInterestMath.Calculate(
                10000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026(), InterestType.CommercialTransactionPublicHealthcare);

            Assert.Equal(96.58m, result);
        }

        [Fact]
        public void FirstHalf2026_UsesRateFromFirstOfJanuary_AlthoughRateChangedInMarch()
        {
            // 45 dni (17.02-2.04): 20000 × 14% × 45 / 365 = 345,21
            var result = CommercialInterestMath.Calculate(20000m, new DateTime(2026, 2, 16), new DateTime(2026, 4, 2), Rates2025To2026());

            Assert.Equal(345.21m, result);
        }

        [Fact]
        public void PeriodAfterRateChangeInSameHalfYear_StillUsesRateFromFirstOfJanuary()
        {
            // Stopa spadła 5.03.2026 do 3,75%, ale za kwiecień nadal obowiązuje 14%: 11 dni, 10000 × 14% × 11 / 365 = 42,19
            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2026, 4, 9), new DateTime(2026, 4, 20), Rates2025To2026());

            Assert.Equal(42.19m, result);
        }

        [Fact]
        public void PeriodAcrossHalfYear_SplitsAtFirstOfJuly()
        {
            // 5 dni (26-30.06) po 14%: 10000 × 14% × 5 / 365 = 19,18 oraz 10 dni (1-10.07) po 13,75%: 37,67; razem 56,85
            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2026, 6, 25), new DateTime(2026, 7, 10), Rates2025To2026());

            Assert.Equal(56.85m, result);
        }

        [Fact]
        public void PeriodAcrossNewYear_SplitsAtFirstOfJanuary()
        {
            // 9 dni (23-31.12.2025) po 15,25%: 10000 × 15,25% × 9 / 365 = 37,60 oraz 8 dni (1-8.01.2026) po 14%: 30,68; razem 68,28
            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2025, 12, 22), new DateTime(2026, 1, 8), Rates2025To2026());

            Assert.Equal(68.28m, result);
        }

        [Fact]
        public void RoundsEachHalfYearSeparately()
        {
            // 101,15 zł: 5 dni po 14% = 0,1940 -> 0,19 oraz 10 dni po 13,75% = 0,3810 -> 0,38, razem 0,57
            // (zaokrąglenie sumy 0,5750 raz dałoby 0,58).
            var result = CommercialInterestMath.Calculate(101.15m, new DateTime(2026, 6, 25), new DateTime(2026, 7, 10), Rates2025To2026());

            Assert.Equal(0.57m, result);
        }

        [Fact]
        public void RoundsHalfAwayFromZero()
        {
            // Stopa referencyjna 0% daje stawkę 10%: 18,25 × 10% × 1 / 365 = 0,005 dokładnie -> 0,01 (zaokrąglenie bankierskie dałoby 0,00)
            var rates = Rates(Rate(2021, 1, 1, 0m));

            var result = CommercialInterestMath.Calculate(18.25m, new DateTime(2021, 5, 10), new DateTime(2021, 5, 11), rates);

            Assert.Equal(0.01m, result);
        }

        [Fact]
        public void RateChangesDuringHalfYearIn2020_DoNotAffectInterest()
        {
            // Stopa referencyjna spadała 18.03, 9.04 i 29.05.2020, a stawka za I półrocze 2020 to 11,5%.
            // 44 dni (3.03-15.04), rok przestępny: 10000 × 11,5% × 44 / 366 = 138,25
            var rates = Rates(Rate(2019, 1, 1, 1.5m), Rate(2020, 3, 18, 1.0m), Rate(2020, 4, 9, 0.5m), Rate(2020, 5, 29, 0.1m));

            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2020, 3, 2), new DateTime(2020, 4, 15), rates);

            Assert.Equal(138.25m, result);
        }

        [Fact]
        public void SecondHalf2020_UsesRateFromFirstOfJuly()
        {
            // Od 1.07.2020 stopa referencyjna 0,1% daje stawkę 10,1%; 30 dni, rok przestępny: 10000 × 10,1% × 30 / 366 = 82,79
            var rates = Rates(Rate(2019, 1, 1, 1.5m), Rate(2020, 5, 29, 0.1m));

            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2020, 7, 9), new DateTime(2020, 8, 8), rates);

            Assert.Equal(82.79m, result);
        }

        [Fact]
        public void LeapYear_DividesBy366()
        {
            // Stopa referencyjna 5,75% na 1.01.2024 daje 15,75%; 30 dni (15.02-15.03): 10000 × 15,75% × 30 / 366 = 129,10
            var rates = Rates(Rate(2023, 10, 5, 5.75m));

            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2024, 2, 14), new DateTime(2024, 3, 15), rates);

            Assert.Equal(129.10m, result);
        }

        [Fact]
        public void Before2020_UsesEightPointsForEveryDebtor()
        {
            // Stopa referencyjna 1,5% daje stawkę 9,5%; 31 dni (11.05-10.06.2019): 10000 × 9,5% × 31 / 365 = 80,68
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2019, 5, 10), new DateTime(2019, 6, 10), rates);

            Assert.Equal(80.68m, result);
        }

        [Fact]
        public void PeriodAcross2019And2020_ChangesSurchargeAtFirstOfJanuary2020()
        {
            // 11 dni (21-31.12.2019) po 9,5%: 10000 × 9,5% × 11 / 365 = 28,63 oraz 10 dni (1-10.01.2020) po 11,5%, rok przestępny: 31,42; razem 60,05
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2019, 12, 20), new DateTime(2020, 1, 10), rates);

            Assert.Equal(60.05m, result);
        }

        [Fact]
        public void PublicHealthcareDebtor_UsesEightPointsAlsoAfter2019()
        {
            // 11 dni po 9,5% (28,63) oraz 10 dni po 9,5% przy dzielniku 366: 10000 × 9,5% × 10 / 366 = 25,96; razem 54,59
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            var result = CommercialInterestMath.Calculate(
                10000m, new DateTime(2019, 12, 20), new DateTime(2020, 1, 10), rates, InterestType.CommercialTransactionPublicHealthcare);

            Assert.Equal(54.59m, result);
        }

        [Fact]
        public void RateStartingOnFirstOfJuly_IsTheRateOfThatHalfYear()
        {
            // Stopa 3,5% obowiązuje od 1.07.2026 (stawka 13,5%): 8000 × 13,5% × 30 / 365 = 88,77
            var rates = Rates(Rate(2026, 1, 1, 4.0m), Rate(2026, 7, 1, 3.5m));

            var result = CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), rates);

            Assert.Equal(88.77m, result);
        }

        [Fact]
        public void CalculateWithoutInterestType_IsCommercialTransaction()
        {
            var withoutType = CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026());
            var withType = CommercialInterestMath.Calculate(
                8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026(), InterestType.CommercialTransaction);

            Assert.Equal(withType, withoutType);
        }

        [Fact]
        public void InterestStartsDayAfterStartDate_AndIncludesEndDate()
        {
            // Jeden dzień odsetek: termin 10-go, wpłata 11-go. 10000 × 14% / 365 = 3,8356 -> 3,84
            var result = CommercialInterestMath.Calculate(10000m, new DateTime(2026, 2, 10), new DateTime(2026, 2, 11), Rates2025To2026());

            Assert.Equal(3.84m, result);
        }

        [Fact]
        public void TimeOfDayIsIgnored()
        {
            var withTime = CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10, 23, 59, 0), new DateTime(2026, 8, 9, 0, 1, 0), Rates2025To2026());
            var withoutTime = CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026());

            Assert.Equal(withoutTime, withTime);
        }

        [Fact]
        public void FirstSupportedDay_IsAllowed()
        {
            // Termin 31.12.2015 -> pierwszy dzień odsetek 1.01.2016 (rok przestępny), stawka 9,5%: 1000 × 9,5% × 11 / 366 = 2,86
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            var result = CommercialInterestMath.Calculate(1000m, new DateTime(2015, 12, 31), new DateTime(2016, 1, 11), rates);

            Assert.Equal(2.86m, result);
        }

        [Fact]
        public void PeriodStartingBeforeFirstSupportedDate_Throws()
        {
            var rates = Rates(Rate(2015, 3, 5, 1.5m));

            Assert.Throws<BusinessException>(
                () => CommercialInterestMath.Calculate(1000m, new DateTime(2015, 12, 30), new DateTime(2016, 1, 5), rates));
        }

        [Fact]
        public void NoRateForFirstDayOfHalfYear_Throws()
        {
            // Pierwsza stopa zaczyna obowiązywać 5.07.2026, a dla II półrocza potrzebna jest stopa z 1.07.2026.
            var rates = Rates(Rate(2026, 7, 5, 3.75m));

            Assert.Throws<BusinessException>(
                () => CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), rates));
        }

        [Fact]
        public void NoRates_Throws()
        {
            Assert.Throws<BusinessException>(
                () => CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates()));
        }

        [Theory]
        [InlineData(2026, 5, 10, 2026, 5, 10)] // ten sam dzień
        [InlineData(2026, 5, 11, 2026, 5, 10)] // wpłata przed terminem
        public void PaymentNotAfterDeadline_ReturnsZero_WithoutNeedingRates(int y1, int m1, int d1, int y2, int m2, int d2)
        {
            var result = CommercialInterestMath.Calculate(1000m, new DateTime(y1, m1, d1), new DateTime(y2, m2, d2), Rates());

            Assert.Equal(0m, result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void NonPositiveAmount_ReturnsZero(int amount)
        {
            var result = CommercialInterestMath.Calculate(amount, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026());

            Assert.Equal(0m, result);
        }

        [Fact]
        public void UnsortedRates_Throws()
        {
            var rates = Rates(Rate(2026, 3, 5, 3.75m), Rate(2025, 12, 4, 4.00m));

            Assert.Throws<ArgumentException>(
                () => CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), rates));
        }

        [Fact]
        public void DuplicateRateDates_Throws()
        {
            var rates = Rates(Rate(2026, 1, 1, 4.00m), Rate(2026, 1, 1, 3.75m));

            Assert.Throws<ArgumentException>(
                () => CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), rates));
        }

        [Fact]
        public void NullRates_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), null!));
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay)]
        [InlineData(InterestType.StatutoryCapital)]
        [InlineData(InterestType.MaximumCapital)]
        [InlineData(InterestType.MaximumDelay)]
        [InlineData((InterestType)99)]
        public void NotCommercialInterestType_Throws(InterestType interestType)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CommercialInterestMath.Calculate(8000m, new DateTime(2026, 7, 10), new DateTime(2026, 8, 9), Rates2025To2026(), interestType));
        }
    }
}
