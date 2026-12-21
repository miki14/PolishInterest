using System;
using System.Collections.Generic;

namespace PolishInterest
{
    /// <summary>
    /// Czysta arytmetyka odsetek ustawowych za opóźnienie w transakcjach handlowych (ustawa o przeciwdziałaniu nadmiernym
    /// opóźnieniom w transakcjach handlowych): stopa referencyjna NBP plus dodatek, z tym że stopę bierzemy z pierwszego dnia
    /// półrocza (1 stycznia albo 1 lipca) i obowiązuje ona przez całe to półrocze, niezależnie od zmian stopy w jego trakcie.
    /// Bez bazy i bez zależności - wszystkie dane dostaje w argumentach, więc da się ją w pełni pokryć testami.
    /// </summary>
    public static class CommercialInterestMath
    {
        /// <summary>Dodatek do stopy referencyjnej NBP od 2020-01-01, gdy dłużnikiem nie jest publiczny podmiot leczniczy (punkty procentowe).</summary>
        public const decimal SurchargePercent = 10m;

        /// <summary>
        /// Dodatek do stopy referencyjnej NBP, gdy dłużnikiem jest publiczny podmiot leczniczy, oraz dla każdego dłużnika za półrocza
        /// przed 2020-01-01 (punkty procentowe).
        /// </summary>
        public const decimal ReducedSurchargePercent = 8m;

        /// <summary>Pierwszy dzień, od którego obowiązuje dodatek <see cref="SurchargePercent"/> (wcześniej dla wszystkich dłużników obowiązywał <see cref="ReducedSurchargePercent"/>).</summary>
        public static readonly DateTime IncreasedSurchargeFrom = new(2020, 1, 1);

        /// <summary>
        /// Liczy odsetki od <paramref name="amount"/> za okres od dnia następującego po <paramref name="dateStart"/>
        /// (terminie płatności) do <paramref name="dateEnd"/> (dnia wpłaty) włącznie, jak dla rodzaju
        /// <see cref="InterestType.CommercialTransaction"/>. Godziny w datach są ignorowane.
        /// </summary>
        /// <inheritdoc cref="Calculate(decimal, DateTime, DateTime, IReadOnlyList{InterestRatePeriod}, InterestType)"/>
        public static decimal Calculate(decimal amount, DateTime dateStart, DateTime dateEnd, IReadOnlyList<InterestRatePeriod> rates)
            => Calculate(amount, dateStart, dateEnd, rates, InterestType.CommercialTransaction);

        /// <summary>
        /// Liczy odsetki wskazanego rodzaju (<see cref="InterestType.CommercialTransaction"/> albo
        /// <see cref="InterestType.CommercialTransactionPublicHealthcare"/>) od <paramref name="amount"/> za okres od dnia następującego
        /// po <paramref name="dateStart"/> (terminie płatności) do <paramref name="dateEnd"/> (dnia wpłaty) włącznie. Godziny w datach są ignorowane.
        /// </summary>
        /// <remarks>
        /// Okres jest dzielony na części na granicach półroczy (30 czerwca / 1 lipca i 31 grudnia / 1 stycznia). Część należąca do
        /// danego półrocza daje <c>kwota × (stopa referencyjna z pierwszego dnia półrocza + dodatek) / 100 × dni / dni_w_roku</c>,
        /// gdzie dni_w_roku to 365 albo 366 zależnie od roku, a stopa jest ta sama także wtedy, gdy okres zaczyna się w środku półrocza.
        /// Stopa, która zaczyna obowiązywać dokładnie 1 stycznia albo 1 lipca, jest stopą tego półrocza. Dodatek zależy od dnia,
        /// za który naliczamy odsetki (nie od daty zawarcia umowy): <see cref="InterestType.CommercialTransaction"/> daje
        /// <see cref="ReducedSurchargePercent"/> za półrocza do końca 2019 r. i <see cref="SurchargePercent"/> od 2020-01-01,
        /// a <see cref="InterestType.CommercialTransactionPublicHealthcare"/> zawsze <see cref="ReducedSurchargePercent"/>.
        /// Odsetki każdej części zaokrąglamy do groszy (połówki w górę) i sumujemy; ustawa nie podaje zasad zaokrąglania,
        /// więc stosujemy te same co dla odsetek z Kodeksu cywilnego (osobno dla każdego okresu o stałej stopie).
        /// Zwraca 0, gdy <paramref name="dateStart"/> nie jest wcześniejsza niż <paramref name="dateEnd"/> albo kwota nie jest dodatnia.
        /// </remarks>
        /// <param name="amount">Kwota, od której liczymy odsetki; gdy nie jest dodatnia, wynik to 0.</param>
        /// <param name="dateStart">Termin płatności; odsetki liczymy od następnego dnia. Godziny są ignorowane.</param>
        /// <param name="dateEnd">Dzień wpłaty, liczony włącznie. Godziny są ignorowane.</param>
        /// <param name="rates">Stopy posortowane rosnąco po <see cref="InterestRatePeriod.ValidFrom"/>, bez powtórzeń dat.</param>
        /// <param name="interestType">Rodzaj odsetek: <see cref="InterestType.CommercialTransaction"/> albo <see cref="InterestType.CommercialTransactionPublicHealthcare"/>.</param>
        /// <exception cref="BusinessException">
        /// Okres zaczyna się przed <see cref="StatutoryInterestMath.FirstSupportedDate"/> albo brakuje stopy obowiązującej w pierwszym dniu
        /// któregoś z półroczy okresu.
        /// </exception>
        /// <exception cref="ArgumentException">Lista stóp nie jest posortowana rosnąco lub ma powtórzone daty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Rodzaj odsetek nie jest odsetkami w transakcjach handlowych.</exception>
        public static decimal Calculate(decimal amount, DateTime dateStart, DateTime dateEnd, IReadOnlyList<InterestRatePeriod> rates, InterestType interestType)
        {
            if (rates == null)
                throw new ArgumentNullException(nameof(rates));

            if (!IsCommercial(interestType))
                throw new ArgumentOutOfRangeException(nameof(interestType), interestType, "Rodzaj odsetek nie jest odsetkami w transakcjach handlowych.");

            DateTime start = dateStart.Date;
            DateTime end = dateEnd.Date;

            if (start >= end || amount <= 0)
            {
                // Termin płatności nie jest wcześniejszy niż wpłata (albo nie ma od czego liczyć) - odsetek nie ma.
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
                bool firstHalf = day.Month <= 6;
                DateTime halfYearStart = new(day.Year, firstHalf ? 1 : 7, 1);
                DateTime halfYearEnd = firstHalf ? new DateTime(day.Year, 6, 30) : new DateTime(day.Year, 12, 31);
                DateTime segmentEnd = halfYearEnd < end ? halfYearEnd : end;

                int rateIndex = StatutoryInterestMath.FindRateIndex(rates, halfYearStart);

                if (rateIndex < 0)
                {
                    throw new BusinessException(
                        $"Brak stopy referencyjnej NBP obowiązującej w dniu {StatutoryInterestMath.Format(halfYearStart)}, " +
                        "potrzebnej do ustalenia odsetek w transakcjach handlowych za to półrocze, w dostarczonych danych o stopach.");
                }

                decimal surchargePercent = GetSurchargePercent(interestType, halfYearStart);
                decimal annualRate = (rates[rateIndex].ReferenceRatePercent + surchargePercent) / 100m;

                int daysInSegment = (segmentEnd - day).Days + 1;
                int daysInYear = DateTime.IsLeapYear(day.Year) ? 366 : 365;

                total += StatutoryInterestMath.RoundToCents(amount * annualRate * daysInSegment / daysInYear);

                day = segmentEnd.AddDays(1);
            }

            return total;
        }

        /// <summary>Czy rodzaj odsetek to odsetki w transakcjach handlowych (a nie odsetki z Kodeksu cywilnego).</summary>
        internal static bool IsCommercial(InterestType interestType)
            => interestType == InterestType.CommercialTransaction || interestType == InterestType.CommercialTransactionPublicHealthcare;

        private static decimal GetSurchargePercent(InterestType interestType, DateTime halfYearStart)
        {
            if (interestType == InterestType.CommercialTransactionPublicHealthcare)
                return ReducedSurchargePercent;

            return halfYearStart >= IncreasedSurchargeFrom ? SurchargePercent : ReducedSurchargePercent;
        }
    }
}
