using System.Collections.Generic;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Implementacja <see cref="IInterestCalculator"/> licząca odsetki ustawowe za opóźnienie lokalnie, na podstawie
    /// historii stóp referencyjnych NBP (bez zewnętrznych stron). Reguły liczenia opisuje <see cref="StatutoryInterestMath"/>.
    /// </summary>
    public class LocalInterestCalculator : IInterestCalculator
    {
        private readonly IInterestRateProvider _rateProvider;

        public LocalInterestCalculator(IInterestRateProvider rateProvider)
        {
            _rateProvider = rateProvider;
        }

        public async Task<decimal> CalculateInterestAsync(InterestCalculationInput input)
        {
            // Wpłata w terminie (najczęstszy przypadek) nie wymaga stóp, więc nie odpytujemy o nie źródła.
            if (input.DateStart.Date >= input.DateEnd.Date)
                return 0;

            IReadOnlyList<InterestRatePeriod> rates = await _rateProvider.GetRatesAsync().ConfigureAwait(false);

            return StatutoryInterestMath.Calculate(input.Amount, input.DateStart, input.DateEnd, rates);
        }
    }
}
