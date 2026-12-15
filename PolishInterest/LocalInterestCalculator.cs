using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Implementacja <see cref="IInterestCalculator"/> licząca lokalnie odsetki ustawowe i maksymalne wskazanego rodzaju
    /// (<see cref="InterestCalculationInput.InterestType"/>, domyślnie odsetki ustawowe za opóźnienie), na podstawie
    /// historii stóp referencyjnych NBP. Domyślnie stopy pochodzą z archiwum zaszytego w bibliotece
    /// (<see cref="EmbeddedRateProvider"/>, bez internetu); gdy <see cref="InterestCalculationInput.UseOnlineRates"/> jest
    /// ustawione, pobierane są z NBP (<see cref="NbpRateProvider"/>). Reguły liczenia opisuje <see cref="StatutoryInterestMath"/>.
    /// Termin płatności wypadający w dzień wolny jest przesuwany na następny dzień roboczy, chyba że wyłączy to
    /// <see cref="InterestCalculationInput.ShiftDeadlineForHolidays"/>.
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

            // Termin w dzień wolny przesuwamy na następny dzień roboczy (na zmiennej lokalnej, wejścia nie zmieniamy).
            DateTime deadline = input.DateStart.Date;
            if (input.ShiftDeadlineForHolidays)
                deadline = PolishHolidays.ShiftToNextBusinessDay(deadline);

            // Wpłata w terminie (najczęstszy przypadek; również w terminie przesuniętym) nie wymaga stóp, więc nie odpytujemy o nie źródła.
            if (deadline >= input.DateEnd.Date)
                return 0;

            IInterestRateProvider provider = input.UseOnlineRates ? _onlineRates : _embeddedRates;
            IReadOnlyList<InterestRatePeriod> rates = await provider.GetRatesAsync().ConfigureAwait(false);

            return StatutoryInterestMath.Calculate(input.Amount, deadline, input.DateEnd, rates, input.InterestType);
        }
    }
}
