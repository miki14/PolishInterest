using System;

namespace PolishInterest
{
    /// <summary>
    /// Stopy NBP obowiązujące od <see cref="ValidFrom"/> (włącznie) do dnia poprzedzającego następny wpis: stopa referencyjna
    /// (odsetki z Kodeksu cywilnego) oraz, jeśli jest znana, podstawowa stopa lombardowa (odsetki podatkowe).
    /// Data jest zawsze bez godziny (konstruktor odcina część czasu).
    /// </summary>
    public sealed record InterestRatePeriod
    {
        /// <summary>Tworzy okres ze stopą referencyjną, bez stopy lombardowej (odsetków podatkowych nie da się wtedy policzyć).</summary>
        /// <param name="validFrom">Pierwszy dzień obowiązywania stopy (część z godziną jest odcinana).</param>
        /// <param name="referenceRatePercent">Stopa referencyjna NBP w procentach.</param>
        public InterestRatePeriod(DateTime validFrom, decimal referenceRatePercent) : this(validFrom, referenceRatePercent, null) { }

        /// <summary>Tworzy okres ze stopą referencyjną i (opcjonalnie) podstawową stopą lombardową.</summary>
        /// <param name="validFrom">Pierwszy dzień obowiązywania stóp (część z godziną jest odcinana).</param>
        /// <param name="referenceRatePercent">Stopa referencyjna NBP w procentach.</param>
        /// <param name="lombardRatePercent">Podstawowa stopa lombardowa NBP w procentach albo <c>null</c>, gdy nie jest znana.</param>
        public InterestRatePeriod(DateTime validFrom, decimal referenceRatePercent, decimal? lombardRatePercent)
        {
            ValidFrom = validFrom.Date;
            ReferenceRatePercent = referenceRatePercent;
            LombardRatePercent = lombardRatePercent;
        }

        /// <summary>Pierwszy dzień obowiązywania stóp.</summary>
        public DateTime ValidFrom { get; }

        /// <summary>Stopa referencyjna NBP w procentach (np. 3,75).</summary>
        public decimal ReferenceRatePercent { get; }

        /// <summary>
        /// Podstawowa stopa oprocentowania kredytu lombardowego NBP w procentach (np. 4,25) albo <c>null</c>, gdy nie jest znana.
        /// Bez niej nie da się policzyć odsetek podatkowych.
        /// </summary>
        public decimal? LombardRatePercent { get; }
    }
}
