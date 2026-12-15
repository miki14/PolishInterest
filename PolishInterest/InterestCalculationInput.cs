using System;

namespace PolishInterest
{
    /// <summary>Dane wejściowe liczenia odsetek: kwota oraz okres od terminu płatności do dnia wpłaty.</summary>
    public class InterestCalculationInput
    {
        /// <summary>Kwota, od której liczymy odsetki.</summary>
        public decimal Amount { get; set; }

        /// <summary>Termin płatności; odsetki naliczamy od dnia następnego.</summary>
        public DateTime DateStart { get; set; }

        /// <summary>Dzień wpłaty; odsetki naliczamy włącznie z tym dniem.</summary>
        public DateTime DateEnd { get; set; }

        public InterestCalculationInput Clone()
        {
            return (InterestCalculationInput)MemberwiseClone();
        }
    }
}
