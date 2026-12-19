using System;

namespace PolishInterest
{
    /// <summary>
    /// Polski kalendarz dni wolnych od pracy liczony w kodzie (bez zewnętrznych danych i bez zależności) oraz przesuwanie
    /// terminu na następny dzień roboczy zgodnie z art. 115 KC: gdy koniec terminu przypada na dzień ustawowo wolny od pracy,
    /// termin upływa następnego dnia, który nie jest dniem wolnym.
    /// </summary>
    /// <remarks>
    /// Kalendarz odpowiada przepisom obowiązującym od 2011 r. (od tego roku 6 stycznia jest dniem wolnym); 24 grudnia jest
    /// dniem wolnym dopiero od 2025 r. Dla wcześniejszych lat wyniki nie są gwarantowane. Niedziele są dniami wolnymi
    /// zawsze, a sobota przesuwa termin dopiero od 1 stycznia 2017 r. (wcześniej art. 115 KC wymieniał tylko dni ustawowo wolne
    /// od pracy, a sobota do nich nie należała).
    /// </remarks>
    internal static class PolishHolidays
    {
        // Pierwszy rok, w którym 6 stycznia (Objawienie Pańskie) jest dniem ustawowo wolnym od pracy.
        private const int EpiphanyFirstYear = 2011;

        // Pierwszy rok, w którym 24 grudnia (Wigilia) jest dniem ustawowo wolnym od pracy.
        private const int ChristmasEveFirstYear = 2025;

        // Od tego dnia sobota też przesuwa termin płatności.
        private static readonly DateTime SaturdayRuleStartDate = new DateTime(2017, 1, 1);

        /// <summary>Niedziela Wielkanocna w danym roku (kalendarz gregoriański, algorytm Meeusa/Jonesa/Butchera).</summary>
        public static DateTime GetEasterSunday(int year)
        {
            int a = year % 19;
            int b = year / 100;
            int c = year % 100;
            int d = b / 4;
            int e = b % 4;
            int f = (b + 8) / 25;
            int g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30;
            int i = c / 4;
            int k = c % 4;
            int l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31;
            int day = (h + l - 7 * m + 114) % 31 + 1;

            return new DateTime(year, month, day);
        }

        /// <summary>
        /// Czy dzień jest świętem ustawowo wolnym od pracy (stałym lub ruchomym). Niedziele i soboty zwykłe nie są tu liczone;
        /// do tego służy <see cref="IsNonBusinessDay"/>. Godziny w dacie są ignorowane.
        /// </summary>
        public static bool IsPublicHoliday(DateTime date)
        {
            DateTime day = date.Date;

            if (IsFixedHoliday(day))
                return true;

            // Święta ruchome liczone od Wielkanocy: niedziela i poniedziałek wielkanocny, Zielone Świątki, Boże Ciało.
            DateTime easter = GetEasterSunday(day.Year);

            return day == easter
                || day == easter.AddDays(1)
                || day == easter.AddDays(49)
                || day == easter.AddDays(60);
        }

        /// <summary>
        /// Czy dzień przesuwa koniec terminu: święto ustawowo wolne od pracy, niedziela albo (od 1 stycznia 2017 r.) sobota.
        /// Godziny w dacie są ignorowane.
        /// </summary>
        public static bool IsNonBusinessDay(DateTime date) => IsNonBusinessDay(date, saturdayAlwaysNonBusiness: false);

        /// <summary>
        /// Jak <see cref="IsNonBusinessDay(DateTime)"/>, ale z możliwością uznania każdej soboty za dzień wolny, także przed 2017 r.
        /// Tak jest w prawie podatkowym (art. 12 § 5 Ordynacji podatkowej), gdzie sobota przesuwała termin również w 2016 r.
        /// </summary>
        /// <param name="saturdayAlwaysNonBusiness"><c>true</c>: sobota jest dniem wolnym w każdym roku; <c>false</c>: dopiero od 1 stycznia 2017 r.</param>
        public static bool IsNonBusinessDay(DateTime date, bool saturdayAlwaysNonBusiness)
        {
            DateTime day = date.Date;

            if (day.DayOfWeek == DayOfWeek.Sunday)
                return true;

            if (day.DayOfWeek == DayOfWeek.Saturday && (saturdayAlwaysNonBusiness || day >= SaturdayRuleStartDate))
                return true;

            return IsPublicHoliday(day);
        }

        /// <summary>
        /// Zwraca podany dzień, jeśli nie jest dniem wolnym, a w przeciwnym razie pierwszy następny dzień, który nie jest dniem
        /// wolnym (także gdy dni wolne następują po sobie, np. 24-28 grudnia 2025 r. daje poniedziałek 29 grudnia).
        /// Godziny w dacie są ignorowane (zwracana jest sama data).
        /// </summary>
        public static DateTime ShiftToNextBusinessDay(DateTime date) => ShiftToNextBusinessDay(date, saturdayAlwaysNonBusiness: false);

        /// <summary>
        /// Jak <see cref="ShiftToNextBusinessDay(DateTime)"/>, ale z możliwością uznania każdej soboty za dzień wolny, także przed 2017 r.
        /// (zobacz <see cref="IsNonBusinessDay(DateTime, bool)"/>).
        /// </summary>
        public static DateTime ShiftToNextBusinessDay(DateTime date, bool saturdayAlwaysNonBusiness)
        {
            DateTime day = date.Date;

            while (IsNonBusinessDay(day, saturdayAlwaysNonBusiness))
                day = day.AddDays(1);

            return day;
        }

        private static bool IsFixedHoliday(DateTime day)
        {
            switch (day.Month)
            {
                case 1:
                    return day.Day == 1 || (day.Day == 6 && day.Year >= EpiphanyFirstYear);
                case 5:
                    return day.Day == 1 || day.Day == 3;
                case 8:
                    return day.Day == 15;
                case 11:
                    return day.Day == 1 || day.Day == 11;
                case 12:
                    return day.Day == 25 || day.Day == 26 || (day.Day == 24 && day.Year >= ChristmasEveFirstYear);
                default:
                    return false;
            }
        }
    }
}
