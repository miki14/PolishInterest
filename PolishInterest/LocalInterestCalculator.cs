using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Implementacja <see cref="IInterestCalculator"/> licząca lokalnie odsetki wskazanego rodzaju
    /// (<see cref="InterestCalculationInput.InterestType"/>, domyślnie odsetki ustawowe za opóźnienie), na podstawie
    /// historii stóp NBP: referencyjnej (odsetki z Kodeksu cywilnego) albo lombardowej (odsetki podatkowe). Domyślnie stopy pochodzą z archiwum zaszytego w bibliotece
    /// (<see cref="EmbeddedRateProvider"/>, bez internetu); gdy <see cref="InterestCalculationInput.UseOnlineRates"/> jest
    /// ustawione, pobierane są z NBP (<see cref="NbpRateProvider"/>). Odsetki podatkowe liczy
    /// <see cref="TaxInterestMath"/>, a pozostałe <see cref="StatutoryInterestMath"/> (tam też opis reguł liczenia).
    /// Termin płatności wypadający w dzień wolny jest przesuwany na następny dzień roboczy, chyba że wyłączy to
    /// <see cref="InterestCalculationInput.ShiftDeadlineForHolidays"/>; dla odsetek podatkowych sobota przesuwa termin w każdym roku.
    /// </summary>
    /// <remarks>
    /// Pamięć podręczna pobranych z NBP stóp należy do instancji kalkulatora, więc kalkulator warto utworzyć raz
    /// i używać ponownie (np. jako singleton), zamiast tworzyć nowy przy każdym liczeniu.
    /// </remarks>
    public class LocalInterestCalculator : IInterestCalculator
    {
        private readonly IInterestRateProvider _embeddedRates;
        private readonly IInterestRateProvider _onlineRates;

        /// <summary>Stopy zaszyte w bibliotece oraz, na żądanie, pobierane z NBP.</summary>
        public LocalInterestCalculator() : this(new EmbeddedRateProvider(), new NbpRateProvider()) { }

        /// <summary>Jeden dostawca stóp używany zawsze, niezależnie od <see cref="InterestCalculationInput.UseOnlineRates"/>.</summary>
        public LocalInterestCalculator(IInterestRateProvider rateProvider) : this(rateProvider, rateProvider) { }

        /// <param name="embeddedRates">Dostawca stóp używany domyślnie (bez internetu).</param>
        /// <param name="onlineRates">Dostawca stóp używany, gdy <see cref="InterestCalculationInput.UseOnlineRates"/> jest ustawione.</param>
        public LocalInterestCalculator(IInterestRateProvider embeddedRates, IInterestRateProvider onlineRates)
        {
            _embeddedRates = embeddedRates ?? throw new ArgumentNullException(nameof(embeddedRates));
            _onlineRates = onlineRates ?? throw new ArgumentNullException(nameof(onlineRates));
        }

        public async Task<decimal> CalculateInterestAsync(InterestCalculationInput input)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            bool isTaxInterest = IsTaxInterest(input.InterestType);

            // Termin w dzień wolny przesuwamy na następny dzień roboczy (na zmiennej lokalnej, wejścia nie zmieniamy).
            // W prawie podatkowym sobota przesuwa termin też przed 2017 r.
            DateTime deadline = input.DateStart.Date;
            if (input.ShiftDeadlineForHolidays)
                deadline = PolishHolidays.ShiftToNextBusinessDay(deadline, saturdayAlwaysNonBusiness: isTaxInterest);

            // Wpłata w terminie (najczęstszy przypadek; również w terminie przesuniętym) nie wymaga stóp, więc nie odpytujemy o nie źródła.
            if (deadline >= input.DateEnd.Date)
                return 0;

            IInterestRateProvider provider = input.UseOnlineRates ? _onlineRates : _embeddedRates;
            IReadOnlyList<InterestRatePeriod> rates = await provider.GetRatesAsync().ConfigureAwait(false);

            return isTaxInterest
                ? TaxInterestMath.Calculate(input.Amount, deadline, input.DateEnd, rates, input.InterestType)
                : StatutoryInterestMath.Calculate(input.Amount, deadline, input.DateEnd, rates, input.InterestType);
        }

        private static bool IsTaxInterest(InterestType interestType)
        {
            return interestType == InterestType.TaxBasic
                || interestType == InterestType.TaxReduced
                || interestType == InterestType.TaxIncreased;
        }
    }
}
