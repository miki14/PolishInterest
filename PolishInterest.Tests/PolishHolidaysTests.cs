using System;
using Xunit;

namespace PolishInterest.Tests
{
    public class PolishHolidaysTests
    {
        [Theory]
        [InlineData(2016, 3, 27)]
        [InlineData(2017, 4, 16)]
        [InlineData(2018, 4, 1)]
        [InlineData(2019, 4, 21)]
        [InlineData(2020, 4, 12)]
        [InlineData(2021, 4, 4)]
        [InlineData(2022, 4, 17)]
        [InlineData(2023, 4, 9)]
        [InlineData(2024, 3, 31)]
        [InlineData(2025, 4, 20)]
        [InlineData(2026, 4, 5)]
        [InlineData(2027, 3, 28)]
        [InlineData(2028, 4, 16)]
        [InlineData(2029, 4, 1)]
        [InlineData(2030, 4, 21)]
        public void GetEasterSunday_ReturnsKnownDates(int year, int month, int day)
        {
            Assert.Equal(new DateTime(year, month, day), PolishHolidays.GetEasterSunday(year));
        }

        [Theory]
        [InlineData(2023, 1, 1)]   // Nowy Rok
        [InlineData(2023, 1, 6)]   // Objawienie Pańskie
        [InlineData(2023, 5, 1)]   // Święto Pracy
        [InlineData(2023, 5, 3)]   // Święto Konstytucji 3 Maja
        [InlineData(2023, 8, 15)]  // Wniebowzięcie NMP
        [InlineData(2023, 11, 1)]  // Wszystkich Świętych
        [InlineData(2023, 11, 11)] // Narodowe Święto Niepodległości
        [InlineData(2023, 12, 25)] // Boże Narodzenie
        [InlineData(2023, 12, 26)] // drugi dzień Bożego Narodzenia
        public void IsPublicHoliday_FixedHolidays(int year, int month, int day)
        {
            Assert.True(PolishHolidays.IsPublicHoliday(new DateTime(year, month, day)));
        }

        [Theory]
        [InlineData(2024, 3, 31)] // Wielkanoc
        [InlineData(2024, 4, 1)]  // poniedziałek wielkanocny
        [InlineData(2024, 5, 19)] // Zielone Świątki
        [InlineData(2024, 5, 30)] // Boże Ciało
        [InlineData(2025, 4, 20)]
        [InlineData(2025, 4, 21)]
        [InlineData(2025, 6, 8)]
        [InlineData(2025, 6, 19)]
        public void IsPublicHoliday_MovableHolidays(int year, int month, int day)
        {
            Assert.True(PolishHolidays.IsPublicHoliday(new DateTime(year, month, day)));
        }

        [Theory]
        [InlineData(2024, 5, 2)]
        [InlineData(2024, 3, 30)]  // Wielkanocna sobota nie jest świętem ustawowym (to zwykła sobota)
        [InlineData(2024, 4, 2)]
        [InlineData(2024, 6, 3)]
        [InlineData(2024, 12, 27)]
        [InlineData(2024, 3, 10)]  // zwykła niedziela nie jest "świętem", ale jest dniem wolnym (zobacz IsNonBusinessDay)
        public void IsPublicHoliday_OrdinaryDays_AreNotHolidays(int year, int month, int day)
        {
            Assert.False(PolishHolidays.IsPublicHoliday(new DateTime(year, month, day)));
        }

        [Fact]
        public void IsPublicHoliday_Epiphany_OnlyFrom2011()
        {
            Assert.False(PolishHolidays.IsPublicHoliday(new DateTime(2010, 1, 6)));
            Assert.True(PolishHolidays.IsPublicHoliday(new DateTime(2011, 1, 6)));
        }

        [Fact]
        public void IsPublicHoliday_ChristmasEve_OnlyFrom2025()
        {
            Assert.False(PolishHolidays.IsPublicHoliday(new DateTime(2024, 12, 24)));
            Assert.True(PolishHolidays.IsPublicHoliday(new DateTime(2025, 12, 24)));
        }

        [Fact]
        public void IsPublicHoliday_IndependenceCentenary_OnlyIn2018()
        {
            Assert.True(PolishHolidays.IsPublicHoliday(new DateTime(2018, 11, 12)));
            Assert.False(PolishHolidays.IsPublicHoliday(new DateTime(2019, 11, 12)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_November11In2018_MovesToTuesday13()
        {
            // 11.11.2018 to niedziela, a 12.11.2018 był jednorazowo dniem wolnym od pracy.
            Assert.Equal(new DateTime(2018, 11, 13), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2018, 11, 11)));
        }

        [Fact]
        public void IsPublicHoliday_IgnoresTimeOfDay()
        {
            Assert.True(PolishHolidays.IsPublicHoliday(new DateTime(2023, 11, 11, 23, 59, 59)));
        }

        [Fact]
        public void IsNonBusinessDay_Sunday_IsAlwaysNonBusiness()
        {
            Assert.True(PolishHolidays.IsNonBusinessDay(new DateTime(2016, 2, 7)));
            Assert.True(PolishHolidays.IsNonBusinessDay(new DateTime(2024, 3, 10)));
        }

        [Fact]
        public void IsNonBusinessDay_Saturday_OnlyFrom2017()
        {
            Assert.False(PolishHolidays.IsNonBusinessDay(new DateTime(2016, 2, 6)));
            Assert.False(PolishHolidays.IsNonBusinessDay(new DateTime(2016, 12, 31)));
            Assert.True(PolishHolidays.IsNonBusinessDay(new DateTime(2017, 2, 4)));
        }

        [Fact]
        public void IsNonBusinessDay_SaturdayAlwaysNonBusiness_AppliesBefore2017()
        {
            // W prawie podatkowym sobota przesuwa termin w każdym roku (druga wersja metody z parametrem).
            Assert.True(PolishHolidays.IsNonBusinessDay(new DateTime(2016, 2, 6), saturdayAlwaysNonBusiness: true));
            Assert.False(PolishHolidays.IsNonBusinessDay(new DateTime(2016, 2, 6), saturdayAlwaysNonBusiness: false));
            Assert.True(PolishHolidays.IsNonBusinessDay(new DateTime(2017, 2, 4), saturdayAlwaysNonBusiness: false));
        }

        [Fact]
        public void ShiftToNextBusinessDay_Saturday2016_SaturdayAlwaysNonBusiness_MovesToMonday()
        {
            Assert.Equal(new DateTime(2016, 2, 8), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2016, 2, 6), saturdayAlwaysNonBusiness: true));
            Assert.Equal(new DateTime(2016, 2, 6), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2016, 2, 6), saturdayAlwaysNonBusiness: false));
        }

        [Fact]
        public void IsNonBusinessDay_OrdinaryWeekday_IsBusinessDay()
        {
            Assert.False(PolishHolidays.IsNonBusinessDay(new DateTime(2024, 3, 12)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_BusinessDay_IsUnchanged()
        {
            Assert.Equal(new DateTime(2024, 3, 12), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2024, 3, 12)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_DropsTimeOfDay()
        {
            Assert.Equal(new DateTime(2024, 3, 12), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2024, 3, 12, 15, 30, 0)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_Sunday_MovesToMonday()
        {
            Assert.Equal(new DateTime(2024, 3, 11), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2024, 3, 10)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_Saturday2016_IsNotShifted()
        {
            Assert.Equal(new DateTime(2016, 2, 6), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2016, 2, 6)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_Saturday2017_MovesToMonday()
        {
            Assert.Equal(new DateTime(2017, 2, 6), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2017, 2, 4)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_ChristmasSeries2025_MovesToMonday29()
        {
            // 24.12.2025 (środa, od 2025 r. dzień wolny), 25 i 26 to święta, 27 sobota, 28 niedziela.
            Assert.Equal(new DateTime(2025, 12, 29), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2025, 12, 24)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_EasterSaturday_MovesToTuesday()
        {
            // Wielkanoc 2024 to 31.03; sobota 30.03, niedziela 31.03 i poniedziałek wielkanocny 1.04 są wolne.
            Assert.Equal(new DateTime(2024, 4, 2), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2024, 3, 30)));
        }

        [Fact]
        public void ShiftToNextBusinessDay_May3FridayLongWeekend_MovesToMonday()
        {
            // 3.05.2024 to piątek (święto), potem sobota i niedziela.
            Assert.Equal(new DateTime(2024, 5, 6), PolishHolidays.ShiftToNextBusinessDay(new DateTime(2024, 5, 3)));
        }
    }
}
