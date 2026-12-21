using System;
using System.Collections.Generic;
using System.Globalization;

namespace PolishInterest
{
    /// <summary>
    /// Czysta arytmetyka odsetek ustawowych i maksymalnych z Kodeksu cywilnego (rodzaje opisuje <see cref="InterestType"/>),
    /// liczonych od stopy referencyjnej NBP; domyślnie odsetek ustawowych za opóźnienie (art. 481 KC): stopa referencyjna + 5,5 p.p.
    /// Bez bazy i bez zależności - wszystkie dane dostaje w argumentach, więc da się ją w pełni pokryć testami.
    /// </summary>
    public static class StatutoryInterestMath
    {
        /// <summary>Stały dodatek do stopy referencyjnej NBP dla odsetek ustawowych za opóźnienie (punkty procentowe).</summary>
        public const decimal DelaySurchargePercent = 5.5m;

        /// <summary>Stały dodatek do stopy referencyjnej NBP dla odsetek ustawowych kapitałowych (punkty procentowe).</summary>
        public const decimal CapitalSurchargePercent = 3.5m;

        /// <summary>Mnożnik, który daje odsetki maksymalne z odsetek ustawowych (odpowiednio kapitałowych albo za opóźnienie).</summary>
        public const decimal MaximumMultiplier = 2m;

        /// <summary>
        /// Pierwszy dzień, od którego liczymy odsetki. Dla wcześniejszych okresów obowiązywała inna reguła ustalania stopy,
        /// więc zamiast liczyć błędnie, odmawiamy.
        /// </summary>
        public static readonly DateTime FirstSupportedDate = new(2016, 1, 1);

        /// <summary>
        /// Liczy odsetki od <paramref name="amount"/> za okres od dnia następującego po <paramref name="dateStart"/>
        /// (terminie płatności) do <paramref name="dateEnd"/> (dnia wpłaty) włącznie. Godziny w datach są ignorowane.
        /// </summary>
        /// <remarks>
        /// Okres jest dzielony na odcinki w dniach zmiany stopy i na granicy lat kalendarzowych. Odcinek daje
        /// <c>kwota × (stopa referencyjna + dodatek) × mnożnik / 100 × dni / dni_w_roku</c>, gdzie dodatek i mnożnik zależą od rodzaju
        /// odsetek (zobacz <see cref="InterestType"/>; dla odsetek ustawowych za opóźnienie dodatek to 5,5, a mnożnik 1),
        /// a dni_w_roku to 365 albo 366 zależnie od roku, w którym przypada odcinek. Odcinki o tej samej stopie (także po obu stronach 1 stycznia) sumujemy bez
        /// zaokrąglania, a dopiero sumę dla każdej stopy zaokrąglamy do groszy (połówki w górę) i sumujemy. Zaokrąglamy więc osobno każdy okres o stałej stopie,
        /// a nie osobno każdy odcinek (np. po obu stronach 1 stycznia).
        /// Zwraca 0, gdy <paramref name="dateStart"/> nie jest wcześniejsza niż <paramref name="dateEnd"/> albo kwota nie jest dodatnia.
        /// </remarks>
        /// <param name="amount">Kwota, od której liczymy odsetki; gdy nie jest dodatnia, wynik to 0.</param>
        /// <param name="dateStart">Termin płatności; odsetki liczymy od następnego dnia. Godziny są ignorowane.</param>
        /// <param name="dateEnd">Dzień wpłaty, liczony włącznie. Godziny są ignorowane.</param>
        /// <param name="rates">Stopy posortowane rosnąco po <see cref="InterestRatePeriod.ValidFrom"/>, bez powtórzeń dat.</param>
        /// <exception cref="BusinessException">
        /// Okres zaczyna się przed <see cref="FirstSupportedDate"/> albo brakuje stopy dla któregoś dnia okresu.
        /// </exception>
        /// <exception cref="ArgumentException">Lista stóp nie jest posortowana rosnąco lub ma powtórzone daty.</exception>
        public static decimal Calculate(decimal amount, DateTime dateStart, DateTime dateEnd, IReadOnlyList<InterestRatePeriod> rates)
            => Calculate(amount, dateStart, dateEnd, rates, InterestType.StatutoryDelay);

        /// <summary>
        /// Liczy odsetki wskazanego rodzaju; reguły takie same jak w przeciążeniu bez rodzaju, które liczy odsetki ustawowe za opóźnienie.
        /// </summary>
        /// <param name="amount">Kwota, od której liczymy odsetki; gdy nie jest dodatnia, wynik to 0.</param>
        /// <param name="dateStart">Termin płatności; odsetki liczymy od następnego dnia. Godziny są ignorowane.</param>
        /// <param name="dateEnd">Dzień wpłaty, liczony włącznie. Godziny są ignorowane.</param>
        /// <param name="rates">Stopy posortowane rosnąco po <see cref="InterestRatePeriod.ValidFrom"/>, bez powtórzeń dat.</param>
        /// <param name="interestType">Rodzaj odsetek: decyduje o dodatku do stopy referencyjnej i o mnożniku.</param>
        /// <exception cref="ArgumentOutOfRangeException">Nieznany rodzaj odsetek albo rodzaj podatkowy lub handlowy (te liczą <see cref="TaxInterestMath"/> i <see cref="CommercialInterestMath"/>).</exception>
        /// <inheritdoc cref="Calculate(decimal, DateTime, DateTime, IReadOnlyList{InterestRatePeriod})"/>
        public static decimal Calculate(decimal amount, DateTime dateStart, DateTime dateEnd, IReadOnlyList<InterestRatePeriod> rates, InterestType interestType)
        {
            if (rates == null)
                throw new ArgumentNullException(nameof(rates));

            GetSurchargeAndMultiplier(interestType, out decimal surchargePercent, out decimal multiplier);

            DateTime start = dateStart.Date;
            DateTime end = dateEnd.Date;

            if (start >= end || amount <= 0)
            {
                // Termin płatności nie jest wcześniejszy niż wpłata (albo nie ma od czego liczyć) - odsetek nie ma.
                return 0;
            }

            EnsureSortedAscending(rates);

            DateTime day = start.AddDays(1);

            if (day < FirstSupportedDate)
            {
                throw new BusinessException(
                    $"Odsetki są liczone od {Format(FirstSupportedDate)}, a okres zaczyna się {Format(day)}.");
            }

            decimal total = 0m;
            decimal rateSegmentTotal = 0m;
            int currentRateIndex = -1;

            while (day <= end)
            {
                int rateIndex = FindRateIndex(rates, day);

                if (rateIndex < 0)
                {
                    throw new BusinessException(
                        $"Brak stopy referencyjnej NBP obowiązującej w dniu {Format(day)} w dostarczonych danych o stopach.");
                }

                if (rateIndex != currentRateIndex)
                {
                    // Zmiana stopy: odsetki za poprzedni okres o stałej stopie zaokrąglamy do groszy i zaczynamy następny.
                    total += RoundToCents(rateSegmentTotal);
                    rateSegmentTotal = 0m;
                    currentRateIndex = rateIndex;
                }

                InterestRatePeriod rate = rates[rateIndex];

                DateTime segmentEnd = end;

                if (rateIndex + 1 < rates.Count)
                {
                    DateTime lastDayOfRate = rates[rateIndex + 1].ValidFrom.AddDays(-1);
                    if (lastDayOfRate < segmentEnd)
                        segmentEnd = lastDayOfRate;
                }

                DateTime lastDayOfYear = new(day.Year, 12, 31);
                if (lastDayOfYear < segmentEnd)
                    segmentEnd = lastDayOfYear;

                int daysInSegment = (segmentEnd - day).Days + 1;
                int daysInYear = DateTime.IsLeapYear(day.Year) ? 366 : 365;
                decimal annualRate = (rate.ReferenceRatePercent + surchargePercent) * multiplier / 100m;

                rateSegmentTotal += amount * annualRate * daysInSegment / daysInYear;

                day = segmentEnd.AddDays(1);
            }

            total += RoundToCents(rateSegmentTotal);

            return total;
        }

        private static void GetSurchargeAndMultiplier(InterestType interestType, out decimal surchargePercent, out decimal multiplier)
        {
            switch (interestType)
            {
                case InterestType.StatutoryDelay:
                    surchargePercent = DelaySurchargePercent;
                    multiplier = 1m;
                    break;
                case InterestType.StatutoryCapital:
                    surchargePercent = CapitalSurchargePercent;
                    multiplier = 1m;
                    break;
                case InterestType.MaximumCapital:
                    surchargePercent = CapitalSurchargePercent;
                    multiplier = MaximumMultiplier;
                    break;
                case InterestType.MaximumDelay:
                    surchargePercent = DelaySurchargePercent;
                    multiplier = MaximumMultiplier;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(interestType), interestType, "Rodzaj odsetek nie jest obsługiwany przez tę metodę (odsetki podatkowe liczy TaxInterestMath, a w transakcjach handlowych CommercialInterestMath).");
            }
        }

        internal static decimal RoundToCents(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        /// <summary>Indeks ostatniej stopy o dacie początku nie późniejszej niż <paramref name="day"/> albo -1, gdy takiej nie ma.</summary>
        internal static int FindRateIndex(IReadOnlyList<InterestRatePeriod> rates, DateTime day)
        {
            int found = -1;

            for (int i = 0; i < rates.Count; i++)
            {
                if (rates[i].ValidFrom > day)
                    break;

                found = i;
            }

            return found;
        }

        internal static void EnsureSortedAscending(IReadOnlyList<InterestRatePeriod> rates)
        {
            for (int i = 1; i < rates.Count; i++)
            {
                if (rates[i].ValidFrom <= rates[i - 1].ValidFrom)
                {
                    throw new ArgumentException(
                        $"Stopy odsetek muszą być posortowane rosnąco i bez powtórzeń dat (naruszenie przy {Format(rates[i].ValidFrom)}).",
                        nameof(rates));
                }
            }
        }

        internal static string Format(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
