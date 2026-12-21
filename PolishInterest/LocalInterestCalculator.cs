using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PolishInterest
{
    /// <summary>
    /// Implementacja <see cref="IInterestCalculator"/> licząca lokalnie odsetki wskazanego rodzaju
    /// (<see cref="InterestCalculationInput.InterestType"/>, domyślnie odsetki ustawowe za opóźnienie), na podstawie
    /// historii stóp NBP: referencyjnej (odsetki z Kodeksu cywilnego i w transakcjach handlowych) albo lombardowej (odsetki podatkowe). Domyślnie stopy pochodzą z archiwum zaszytego w bibliotece
    /// (<see cref="EmbeddedRateProvider"/>, bez internetu); gdy <see cref="LocalInterestCalculatorOptions.UseOnlineRates"/> jest
    /// ustawione przy tworzeniu kalkulatora, pobierane są z NBP (<see cref="NbpRateProvider"/>). Odsetki podatkowe liczy
    /// <see cref="TaxInterestMath"/>, odsetki w transakcjach handlowych <see cref="CommercialInterestMath"/>,
    /// a pozostałe <see cref="StatutoryInterestMath"/> (tam też opis reguł liczenia).
    /// Termin płatności wypadający w dzień wolny jest przesuwany na następny dzień roboczy, chyba że wyłączy to
    /// <see cref="InterestCalculationInput.ShiftDeadlineForHolidays"/>; dla odsetek podatkowych sobota przesuwa termin w każdym roku.
    /// </summary>
    /// <remarks>
    /// Źródło stóp jest ustawiane raz, przy tworzeniu kalkulatora. Pamięć podręczna pobranych z NBP stóp należy do instancji
    /// kalkulatora, więc kalkulator warto utworzyć raz i używać ponownie (np. jako singleton), zamiast tworzyć nowy
    /// przy każdym liczeniu. Stopy z NBP są pobierane przy pierwszym liczeniu i odświeżane po upływie
    /// <see cref="LocalInterestCalculatorOptions.OnlineCacheDuration"/>, więc długo działający kalkulator nie liczy po starych stawkach.
    /// </remarks>
    public class LocalInterestCalculator : IInterestCalculator
    {
        private readonly IInterestRateProvider _rates;

        /// <summary>Stopy zaszyte w bibliotece, bez internetu.</summary>
        public LocalInterestCalculator() : this(new LocalInterestCalculatorOptions()) { }

        /// <summary>Stopy zaszyte w bibliotece albo pobierane z NBP, zależnie od <paramref name="options"/>.</summary>
        public LocalInterestCalculator(LocalInterestCalculatorOptions options) : this(CreateProvider(options)) { }

        // Konstruktor główny przeniósłby dokumentację tego konstruktora do opisu klasy, a publiczne konstruktory mają mieć własne opisy.
#pragma warning disable IDE0290
        /// <summary>Własny dostawca stóp (np. do testów albo innego źródła danych).</summary>
        public LocalInterestCalculator(IInterestRateProvider rateProvider)
        {
            _rates = rateProvider ?? throw new ArgumentNullException(nameof(rateProvider));
        }
#pragma warning restore IDE0290

        private static IInterestRateProvider CreateProvider(LocalInterestCalculatorOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            if (!options.UseOnlineRates)
                return new EmbeddedRateProvider();

            if (options.OnlineCacheDuration < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(options), "Czas pamięci podręcznej nie może być ujemny.");

            // Dostawca nie pobiera niczego w konstruktorze; pierwsze pobranie nastąpi przy pierwszym liczeniu odsetek.
            return new NbpRateProvider(new NbpReferenceRateSource(), options.OnlineCacheDuration);
        }

        /// <inheritdoc/>
        public async Task<decimal> CalculateInterestAsync(InterestCalculationInput input, CancellationToken cancellationToken = default)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            // Sprawdzamy przed skrótem dla wpłaty w terminie, żeby błędne dane nie dawały po cichu zera.
            if (input.DateEnd == default)
                throw new ArgumentException("Nie podano dnia wpłaty (DateEnd).", nameof(input));

            if (!Enum.IsDefined(typeof(InterestType), input.InterestType))
                throw new ArgumentOutOfRangeException(nameof(input), input.InterestType, "Nieznany rodzaj odsetek.");

            cancellationToken.ThrowIfCancellationRequested();

            bool isTaxInterest = IsTaxInterest(input.InterestType);

            // Termin w dzień wolny przesuwamy na następny dzień roboczy (na zmiennej lokalnej, wejścia nie zmieniamy).
            // W prawie podatkowym sobota przesuwa termin też przed 2017 r.
            DateTime deadline = input.DateStart.Date;
            if (input.ShiftDeadlineForHolidays)
                deadline = PolishHolidays.ShiftToNextBusinessDay(deadline, saturdayAlwaysNonBusiness: isTaxInterest);

            // Wpłata w terminie (najczęstszy przypadek; również w terminie przesuniętym) nie wymaga stóp, więc nie odpytujemy o nie źródła.
            if (deadline >= input.DateEnd.Date)
                return 0;

            IReadOnlyList<InterestRatePeriod> rates = await _rates.GetRatesAsync(cancellationToken).ConfigureAwait(false);

            if (isTaxInterest)
                return TaxInterestMath.Calculate(input.Amount, deadline, input.DateEnd, rates, input.InterestType);

            if (CommercialInterestMath.IsCommercial(input.InterestType))
                return CommercialInterestMath.Calculate(input.Amount, deadline, input.DateEnd, rates, input.InterestType);

            return StatutoryInterestMath.Calculate(input.Amount, deadline, input.DateEnd, rates, input.InterestType);
        }

        private static bool IsTaxInterest(InterestType interestType)
        {
            return interestType == InterestType.TaxBasic
                || interestType == InterestType.TaxReduced
                || interestType == InterestType.TaxIncreased;
        }
    }
}
