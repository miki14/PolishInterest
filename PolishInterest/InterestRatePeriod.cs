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
        public InterestRatePeriod(DateTime validFrom, decimal referenceRatePercent) : this(validFrom, referenceRatePercent, null) { }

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
