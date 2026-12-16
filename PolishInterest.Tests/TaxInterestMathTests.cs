using System;
using Xunit;

namespace PolishInterest.Tests
{
    public class TaxInterestMathTests
    {
        // Kwoty w komentarzach liczone ręcznie: kwota × stawka / 100 × dni / 365 (zawsze 365), suma za wszystkie okresy zaokrąglona do pełnych złotych.
        // Stawka podstawowa = max(2 × stopa lombardowa + 2, 8); obniżona = 50%, podwyższona = 150% stawki podstawowej.
        private static InterestRatePeriod Rate(int year, int month, int day, decimal lombardPercent)
            => new InterestRatePeriod(new DateTime(year, month, day), 1.5m, lombardPercent);

        private static InterestRatePeriod[] Rates(params InterestRatePeriod[] rates) => rates;

        [Theory]
        [InlineData(4.25, 10.5, 5.25, 15.75)]  // 2 × 4,25 + 2 = 10,5
        [InlineData(6.5, 15.0, 7.5, 22.5)]     // 2 × 6,5 + 2 = 15 (stawka z 2023 r.)
        [InlineData(3.5, 9.0, 4.5, 13.5)]      // 2 × 3,5 + 2 = 9, tuż nad minimum
        [InlineData(3.0, 8.0, 4.0, 12.0)]      // 2 × 3 + 2 = 8, dokładnie minimum
        [InlineData(2.5, 8.0, 4.0, 12.0)]      // 2 × 2,5 + 2 = 7, podniesione do minimum 8
        [InlineData(0.0, 8.0, 4.0, 12.0)]      // przy zerowej stopie też minimum 8
        public void GetAnnualRatePercent_AppliesFormulaMinimumAndFactors(double lombard, double basic, double reduced, double increased)
        {
            Assert.Equal((decimal)basic, TaxInterestMath.GetAnnualRatePercent((decimal)lombard, InterestType.TaxBasic));
            Assert.Equal((decimal)reduced, TaxInterestMath.GetAnnualRatePercent((decimal)lombard, InterestType.TaxReduced));
            Assert.Equal((decimal)increased, TaxInterestMath.GetAnnualRatePercent((decimal)lombard, InterestType.TaxIncreased));
        }

        [Theory]
        [InlineData(InterestType.TaxBasic, 863)]      // 100000 × 10,5% × 30 / 365 = 863,0137
        [InlineData(InterestType.TaxReduced, 432)]    // 100000 × 5,25% × 30 / 365 = 431,5068
        [InlineData(InterestType.TaxIncreased, 1295)] // 100000 × 15,75% × 30 / 365 = 1294,5205
        public void SingleSegment_RoundsToWholeZlotys(InterestType interestType, int expected)
        {
            var rates = Rates(Rate(2020, 1, 1, 4.25m));

            var result = TaxInterestMath.Calculate(100000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, interestType);

            Assert.Equal((decimal)expected, result);
        }

        [Fact]
        public void LeapYear_StillDividesBy365()
        {
            // 100000 × 14% × 30 / 365 = 1150,68 -> 1151 (dzielenie przez 366, jak w odsetkach cywilnych, dałoby 1147,54 -> 1148).
            var rates = Rates(Rate(2020, 1, 1, 6.0m));

            var result = TaxInterestMath.Calculate(100000m, new DateTime(2024, 2, 1), new DateTime(2024, 3, 2), rates, InterestType.TaxBasic);

            Assert.Equal(1151m, result);
        }

        [Fact]
        public void PeriodAcrossNewYear_UsesTheSameRateAndDividesBy365()
        {
            // 21-31.12.2023 (11 dni) i 1-10.01.2024 (10 dni), razem 21 dni, wszystkie dzielone przez 365 (rok 2024 jest przestępny).
            // 100000 × 14% × 21 / 365 = 805,48 -> 805.
            var rates = Rates(Rate(2020, 1, 1, 6.0m));

            var result = TaxInterestMath.Calculate(100000m, new DateTime(2023, 12, 20), new DateTime(2024, 1, 10), rates, InterestType.TaxBasic);

            Assert.Equal(805m, result);
        }

        [Fact]
        public void BasicRateBelowMinimum_UsesEightPercent()
        {
            // Lombardowa 2,5% daje 7%, więc obowiązuje minimum 8%: 100000 × 8% × 30 / 365 = 657,53 -> 658.
            var rates = Rates(Rate(2015, 3, 5, 2.5m));

            var result = TaxInterestMath.Calculate(100000m, new DateTime(2015, 12, 31), new DateTime(2016, 1, 30), rates, InterestType.TaxBasic);

            Assert.Equal(658m, result);
        }

        [Fact]
        public void RateChangeInTheMiddle_RoundsOnlyTheSum()
        {
            // Lombardowa 4,50% do 4.03.2026 (stawka 11%) i 4,25% od 5.03.2026 (10,5%), kwota 1074:
            // 63 dni: 1074 × 11% × 63 / 365 = 20,39; 21 dni: 1074 × 10,5% × 21 / 365 = 6,49; suma 26,88 -> 27
            // (zaokrąglenie każdego okresu osobno dałoby 20 + 6 = 26).
            var rates = Rates(Rate(2025, 12, 4, 4.50m), Rate(2026, 3, 5, 4.25m));

            var result = TaxInterestMath.Calculate(1074m, new DateTime(2025, 12, 31), new DateTime(2026, 3, 25), rates, InterestType.TaxBasic);

            Assert.Equal(27m, result);
        }

        [Fact]
        public void HalfZlotyIsRoundedUp()
        {
            // 730 × 10,5% × 50 / 365 = 10,50 dokładnie -> 11 (zaokrąglenie bankierskie dałoby 10).
            var rates = Rates(Rate(2020, 1, 1, 4.25m));

            var result = TaxInterestMath.Calculate(730m, new DateTime(2021, 5, 10), new DateTime(2021, 6, 29), rates, InterestType.TaxBasic);

            Assert.Equal(11m, result);
        }

        [Fact]
        public void InterestStartsDayAfterStartDate_AndIncludesEndDate()
        {
            // Jeden dzień odsetek: 1000000 × 10,5% / 365 = 287,67 -> 288.
            var rates = Rates(Rate(2020, 1, 1, 4.25m));

            var result = TaxInterestMath.Calculate(1000000m, new DateTime(2021, 5, 10), new DateTime(2021, 5, 11), rates, InterestType.TaxBasic);

            Assert.Equal(288m, result);
        }

        [Fact]
        public void TimeOfDayIsIgnored()
        {
            var rates = Rates(Rate(2020, 1, 1, 4.25m));

            var withTime = TaxInterestMath.Calculate(100000m, new DateTime(2021, 1, 10, 23, 59, 0), new DateTime(2021, 2, 9, 0, 1, 0), rates, InterestType.TaxBasic);
            var withoutTime = TaxInterestMath.Calculate(100000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.TaxBasic);

            Assert.Equal(withoutTime, withTime);
        }

        [Fact]
        public void FirstSupportedDay_IsAllowed()
        {
            // Termin 31.12.2015 -> pierwszy dzień odsetek 1.01.2016; ta sama kwota co przy minimum 8% wyżej.
            var rates = Rates(Rate(2015, 3, 5, 2.5m));

            var result = TaxInterestMath.Calculate(100000m, new DateTime(2015, 12, 31), new DateTime(2016, 1, 30), rates, InterestType.TaxBasic);

            Assert.Equal(658m, result);
        }

        [Fact]
        public void PeriodStartingBeforeFirstSupportedDate_Throws()
        {
            var rates = Rates(Rate(2015, 3, 5, 2.5m));

            Assert.Throws<BusinessException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2015, 12, 30), new DateTime(2016, 1, 5), rates, InterestType.TaxBasic));
        }

        [Theory]
        [InlineData(2021, 5, 10, 2021, 5, 10)] // ten sam dzień
        [InlineData(2021, 5, 11, 2021, 5, 10)] // zapłata przed terminem
        public void PaymentNotAfterDeadline_ReturnsZero_WithoutNeedingRates(int y1, int m1, int d1, int y2, int m2, int d2)
        {
            var result = TaxInterestMath.Calculate(1000m, new DateTime(y1, m1, d1), new DateTime(y2, m2, d2), Rates(), InterestType.TaxBasic);

            Assert.Equal(0m, result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void NonPositiveAmount_ReturnsZero(int amount)
        {
            var rates = Rates(Rate(2020, 1, 1, 4.25m));

            var result = TaxInterestMath.Calculate(amount, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.TaxBasic);

            Assert.Equal(0m, result);
        }

        [Fact]
        public void NoRates_Throws()
        {
            Assert.Throws<BusinessException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), Rates(), InterestType.TaxBasic));
        }

        [Fact]
        public void RatesWithoutLombardRate_ThrowsBusinessExceptionMentioningLombard()
        {
            // Stopa referencyjna jest, ale bez lombardowej nie da się policzyć odsetek podatkowych.
            var rates = Rates(new InterestRatePeriod(new DateTime(2020, 1, 1), 1.5m));

            var exception = Assert.Throws<BusinessException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.TaxBasic));

            Assert.Contains("lombardowej", exception.Message);
        }

        [Fact]
        public void LombardRateMissingOnlyForLaterRate_Throws()
        {
            var rates = Rates(Rate(2020, 1, 1, 4.25m), new InterestRatePeriod(new DateTime(2021, 1, 20), 1.5m));

            Assert.Throws<BusinessException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.TaxBasic));
        }

        [Fact]
        public void FirstRateStartsAfterFirstInterestDay_Throws()
        {
            var rates = Rates(Rate(2021, 1, 20, 4.25m));

            Assert.Throws<BusinessException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, InterestType.TaxBasic));
        }

        [Fact]
        public void UnsortedRates_Throws()
        {
            var rates = Rates(Rate(2021, 3, 1, 4.5m), Rate(2021, 1, 1, 4.25m));

            Assert.Throws<ArgumentException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 2, 20), new DateTime(2021, 3, 10), rates, InterestType.TaxBasic));
        }

        [Fact]
        public void NullRates_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), null!, InterestType.TaxBasic));
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay)]
        [InlineData(InterestType.StatutoryCapital)]
        [InlineData(InterestType.MaximumCapital)]
        [InlineData(InterestType.MaximumDelay)]
        [InlineData((InterestType)99)]
        public void NonTaxInterestType_Throws(InterestType interestType)
        {
            var rates = Rates(Rate(2020, 1, 1, 4.25m));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => TaxInterestMath.Calculate(1000m, new DateTime(2021, 1, 10), new DateTime(2021, 2, 9), rates, interestType));
        }

        [Theory]
        [InlineData(InterestType.StatutoryDelay)]
        [InlineData((InterestType)99)]
        public void GetAnnualRatePercent_NonTaxInterestType_Throws(InterestType interestType)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TaxInterestMath.GetAnnualRatePercent(4.25m, interestType));
        }
    }
}
