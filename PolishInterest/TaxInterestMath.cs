using System;
using System.Collections.Generic;

namespace PolishInterest
{
    /// <summary>
    /// Czysta arytmetyka odsetek za zwłokę od zaległości podatkowych (Ordynacja podatkowa). Bez bazy i bez zależności -
    /// wszystkie dane dostaje w argumentach, więc da się ją w pełni pokryć testami. Rodzaje odsetek:
    /// <see cref="InterestType.TaxBasic"/>, <see cref="InterestType.TaxReduced"/> i <see cref="InterestType.TaxIncreased"/>.
    /// </summary>
    /// <remarks>
    /// Zasady różnią się od odsetek z Kodeksu cywilnego (<see cref="StatutoryInterestMath"/>):
    /// <list type="bullet">
    /// <item><description>Stawka podstawowa to 200% podstawowej stopy lombardowej NBP plus 2 p.p., nie mniej niż 8% (art. 56 § 1).
    /// Stawka obniżona to 50% (art. 56a), a podwyższona 150% stawki podstawowej (art. 56b); minimum 8% dotyczy stawki podstawowej.</description></item>
    /// <item><description>Odsetki za okres o stałej stawce to <c>kwota × dni × stawka / 100 / 365</c>. Rok liczymy zawsze jako 365 dni,
    /// także przestępny (wzór z rozporządzenia Ministra Finansów w sprawie naliczania odsetek za zwłokę).</description></item>
    /// <item><description>Stawka zmienia się od dnia zmiany stopy lombardowej (art. 56c). Odsetki liczymy odrębnie za każdy okres
    /// o stałej stawce, a zaokrąglamy dopiero sumę, do pełnych złotych: końcówki poniżej 50 groszy pomijamy, od 50 groszy
    /// podwyższamy (art. 63 § 1).</description></item>
    /// <item><description>Dni liczymy od dnia następującego po terminie płatności do dnia zapłaty włącznie.</description></item>
    /// </list>
    /// Poza zakresem: art. 54 Ordynacji podatkowej (nienaliczanie odsetek poniżej progu zależnego od opłaty pocztowej), warunki
    /// stosowania stawki obniżonej i podwyższonej (wybiera wywołujący), odsetki od zaliczek na podatek i opłata prolongacyjna.
    /// </remarks>
    public static class TaxInterestMath
    {
        /// <summary>Mnożnik podstawowej stopy lombardowej w stawce podstawowej (200%).</summary>
        public const decimal LombardMultiplier = 2m;

        /// <summary>Dodatek do podwojonej stopy lombardowej w stawce podstawowej (punkty procentowe).</summary>
        public const decimal BaseSurchargePercent = 2m;

        /// <summary>Najniższa dopuszczalna stawka podstawowa (procent w stosunku rocznym).</summary>
        public const decimal MinimumBaseRatePercent = 8m;

        /// <summary>Jaką część stawki podstawowej stanowi stawka obniżona (50%).</summary>
        public const decimal ReducedFactor = 0.5m;

        /// <summary>Jaką część stawki podstawowej stanowi stawka podwyższona (150%).</summary>
        public const decimal IncreasedFactor = 1.5m;

        /// <summary>Liczba dni w roku we wzorze na odsetki podatkowe (zawsze 365, także w roku przestępnym).</summary>
        public const int DaysInYear = 365;

        /// <summary>
        /// Roczna stawka odsetek podatkowych w procentach dla podanej podstawowej stopy lombardowej, np. 4,25 daje 10,5 dla stawki
        /// podstawowej, 5,25 dla obniżonej i 15,75 dla podwyższonej; przy niskiej stopie lombardowej stawka podstawowa wynosi 8.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Rodzaj odsetek nie jest podatkowy.</exception>
        public static decimal GetAnnualRatePercent(decimal lombardRatePercent, InterestType interestType)
        {
            decimal factor = GetFactor(interestType);
            decimal baseRate = Math.Max(lombardRatePercent * LombardMultiplier + BaseSurchargePercent, MinimumBaseRatePercent);

            return baseRate * factor;
        }

        /// <summary>
        /// Liczy odsetki od <paramref name="amount"/> za okres od dnia następującego po <paramref name="dateStart"/>
        /// (terminie płatności) do <paramref name="dateEnd"/> (dnia zapłaty) włącznie. Godziny w datach są ignorowane.
        /// Wynik jest zaokrąglony do pełnych złotych. Zwraca 0, gdy <paramref name="dateStart"/> nie jest wcześniejsza niż
        /// <paramref name="dateEnd"/> albo kwota nie jest dodatnia.
        /// </summary>
        /// <param name="amount">Kwota zaległości, od której liczymy odsetki; gdy nie jest dodatnia, wynik to 0.</param>
        /// <param name="dateStart">Termin płatności; odsetki liczymy od następnego dnia. Godziny są ignorowane.</param>
        /// <param name="dateEnd">Dzień zapłaty, liczony włącznie. Godziny są ignorowane.</param>
        /// <param name="rates">Stopy posortowane rosnąco po <see cref="InterestRatePeriod.ValidFrom"/>, bez powtórzeń dat; muszą zawierać stopę lombardową.</param>
        /// <param name="interestType">Jeden z rodzajów podatkowych: <see cref="InterestType.TaxBasic"/>, <see cref="InterestType.TaxReduced"/> albo <see cref="InterestType.TaxIncreased"/>.</param>
        /// <exception cref="BusinessException">
        /// Okres zaczyna się przed <see cref="StatutoryInterestMath.FirstSupportedDate"/>, brakuje stóp dla któregoś dnia okresu
        /// albo stopa obowiązująca w tym dniu nie ma podstawowej stopy lombardowej.
        /// </exception>
        /// <exception cref="ArgumentException">Lista stóp nie jest posortowana rosnąco lub ma powtórzone daty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Rodzaj odsetek nie jest podatkowy.</exception>
        public static decimal Calculate(decimal amount, DateTime dateStart, DateTime dateEnd, IReadOnlyList<InterestRatePeriod> rates, InterestType interestType)
        {
            if (rates == null)
                throw new ArgumentNullException(nameof(rates));

            // Sprawdza rodzaj odsetek, zanim cokolwiek zwrócimy.
            GetFactor(interestType);

            DateTime start = dateStart.Date;
            DateTime end = dateEnd.Date;

            if (start >= end || amount <= 0)
            {
                // Termin płatności nie jest wcześniejszy niż zapłata (albo nie ma od czego liczyć) - odsetek nie ma.
                return 0;
            }

            StatutoryInterestMath.EnsureSortedAscending(rates);

            DateTime day = start.AddDays(1);

            if (day < StatutoryInterestMath.FirstSupportedDate)
            {
                throw new BusinessException(
                    $"Odsetki są liczone od {StatutoryInterestMath.Format(StatutoryInterestMath.FirstSupportedDate)}, a okres zaczyna się {StatutoryInterestMath.Format(day)}.");
            }

            decimal total = 0m;

            while (day <= end)
            {
                int rateIndex = StatutoryInterestMath.FindRateIndex(rates, day);

                if (rateIndex < 0)
                {
                    throw new BusinessException(
                        $"Brak stopy NBP obowiązującej w dniu {StatutoryInterestMath.Format(day)} w dostarczonych danych o stopach.");
                }

                decimal lombardRate = rates[rateIndex].LombardRatePercent
                    ?? throw new BusinessException(
                        $"Brak podstawowej stopy lombardowej NBP obowiązującej w dniu {StatutoryInterestMath.Format(day)} w dostarczonych danych o stopach.");

                DateTime segmentEnd = end;

                if (rateIndex + 1 < rates.Count)
                {
                    DateTime lastDayOfRate = rates[rateIndex + 1].ValidFrom.AddDays(-1);
                    if (lastDayOfRate < segmentEnd)
                        segmentEnd = lastDayOfRate;
                }

                int daysInSegment = (segmentEnd - day).Days + 1;
                decimal annualRate = GetAnnualRatePercent(lombardRate, interestType) / 100m;

                total += amount * annualRate * daysInSegment / DaysInYear;

                day = segmentEnd.AddDays(1);
            }

            // Zaokrąglamy dopiero sumę za wszystkie okresy, do pełnych złotych (połówki w górę).
            return Math.Round(total, 0, MidpointRounding.AwayFromZero);
        }

        private static decimal GetFactor(InterestType interestType)
        {
            return interestType switch
            {
                InterestType.TaxBasic => 1m,
                InterestType.TaxReduced => ReducedFactor,
                InterestType.TaxIncreased => IncreasedFactor,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(interestType), interestType, "Odsetki podatkowe obsługują tylko rodzaje TaxBasic, TaxReduced i TaxIncreased."),
            };
        }
    }
}
