using System;

namespace PolishInterest
{
    /// <summary>
    /// Stopy NBP obowiązujące od <see cref="ValidFrom"/>, tak jak podaje je zewnętrzne źródło: stopa referencyjna oraz,
    /// jeśli źródło ją podaje, podstawowa stopa lombardowa (potrzebna do odsetek podatkowych).
    /// Data jest zawsze bez godziny (konstruktor odcina część czasu).
    /// </summary>
    internal sealed record ReferenceRateEntry
    {
        public ReferenceRateEntry(DateTime validFrom, decimal referenceRatePercent) : this(validFrom, referenceRatePercent, null) { }

        public ReferenceRateEntry(DateTime validFrom, decimal referenceRatePercent, decimal? lombardRatePercent)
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
        /// Podstawowa stopa oprocentowania kredytu lombardowego NBP w procentach (np. 4,25) albo <c>null</c>, gdy źródło jej nie podaje.
        /// </summary>
        public decimal? LombardRatePercent { get; }
    }
}
