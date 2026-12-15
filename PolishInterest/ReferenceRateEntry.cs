using System;

namespace PolishInterest
{
    /// <summary>
    /// Stopa referencyjna NBP obowiązująca od <see cref="ValidFrom"/>, tak jak podaje ją zewnętrzne źródło.
    /// Data jest zawsze bez godziny (konstruktor odcina część czasu).
    /// </summary>
    public sealed record ReferenceRateEntry
    {
        public ReferenceRateEntry(DateTime validFrom, decimal referenceRatePercent)
        {
            ValidFrom = validFrom.Date;
            ReferenceRatePercent = referenceRatePercent;
        }

        /// <summary>Pierwszy dzień obowiązywania stopy.</summary>
        public DateTime ValidFrom { get; }

        /// <summary>Stopa referencyjna NBP w procentach (np. 3,75).</summary>
        public decimal ReferenceRatePercent { get; }
    }
}
