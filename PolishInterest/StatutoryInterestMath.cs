using System;
using System.Collections.Generic;
using System.Globalization;

namespace PolishInterest
{
    /// <summary>
    /// Czysta arytmetyka odsetek ustawowych za opóźnienie (art. 481 KC): stopa referencyjna NBP + 5,5 p.p.
    /// Bez bazy i bez zależności - wszystkie dane dostaje w argumentach, więc da się ją w pełni pokryć testami.
    /// </summary>
    public static class StatutoryInterestMath
    {
        /// <summary>Stały dodatek do stopy referencyjnej NBP dla odsetek ustawowych za opóźnienie (punkty procentowe).</summary>
        public const decimal DelaySurchargePercent = 5.5m;

        /// <summary>
        /// Pierwszy dzień, od którego liczymy odsetki. Dla wcześniejszych okresów obowiązywała inna reguła ustalania stopy,
        /// więc zamiast liczyć błędnie, odmawiamy.
        /// </summary>
        public static readonly DateTime FirstSupportedDate = new DateTime(2016, 1, 1);

        /// <summary>
        /// Liczy odsetki od <paramref name="amount"/> za okres od dnia następującego po <paramref name="dateStart"/>
        /// (terminie płatności) do <paramref name="dateEnd"/> (dnia wpłaty) włącznie. Godziny w datach są ignorowane.
        /// </summary>
        /// <remarks>
        /// Okres jest dzielony na odcinki w dniach zmiany stopy i na granicy lat kalendarzowych. Odcinek daje
        /// <c>kwota × (stopa referencyjna + 5,5) / 100 × dni / dni_w_roku</c>, gdzie dni_w_roku to 365 albo 366
        /// zależnie od roku, w którym przypada odcinek. Odcinki o tej samej stopie (także po obu stronach 1 stycznia) sumujemy bez
        /// zaokrąglania, a dopiero sumę dla każdej stopy zaokrąglamy do groszy (połówki w górę) i sumujemy. Tak liczył gofin
        /// (zaokrąglanie osobno dla każdego okresu o stałej stopie), więc wyniki zgadzają się z jego odsetkami
        /// co do grosza także przy zmianie stopy w trakcie okresu.
        /// Zwraca 0, gdy <paramref name="dateStart"/> nie jest wcześniejsza niż <paramref name="dateEnd"/> albo kwota nie jest dodatnia.
        /// </remarks>
        /// <param name="rates">Stopy posortowane rosnąco po <see cref="InterestRatePeriod.ValidFrom"/>, bez powtórzeń dat.</param>
        /// <exception cref="BusinessException">
        /// Okres zaczyna się przed <see cref="FirstSupportedDate"/> albo brakuje stopy dla któregoś dnia okresu.
        /// </exception>
        /// <exception cref="ArgumentException">Lista stóp nie jest posortowana rosnąco lub ma powtórzone daty.</exception>
        public static decimal Calculate(decimal amount, DateTime dateStart, DateTime dateEnd, IReadOnlyList<InterestRatePeriod> rates)
        {
            if (rates == null)
                throw new ArgumentNullException(nameof(rates));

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

                DateTime lastDayOfYear = new DateTime(day.Year, 12, 31);
                if (lastDayOfYear < segmentEnd)
                    segmentEnd = lastDayOfYear;

                int daysInSegment = (segmentEnd - day).Days + 1;
                int daysInYear = DateTime.IsLeapYear(day.Year) ? 366 : 365;
                decimal annualRate = (rate.ReferenceRatePercent + DelaySurchargePercent) / 100m;

                rateSegmentTotal += amount * annualRate * daysInSegment / daysInYear;

                day = segmentEnd.AddDays(1);
            }

            total += RoundToCents(rateSegmentTotal);

            return total;
        }

        private static decimal RoundToCents(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        /// <summary>Indeks ostatniej stopy o dacie początku nie późniejszej niż <paramref name="day"/> albo -1, gdy takiej nie ma.</summary>
        private static int FindRateIndex(IReadOnlyList<InterestRatePeriod> rates, DateTime day)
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

        private static void EnsureSortedAscending(IReadOnlyList<InterestRatePeriod> rates)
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

        private static string Format(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
