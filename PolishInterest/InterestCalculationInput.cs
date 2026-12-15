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

        /// <summary>
        /// Czy pobrać aktualne stopy z NBP (static.nbp.pl) zamiast użyć stóp zaszytych w bibliotece. Domyślnie <c>false</c>:
        /// biblioteka nie łączy się wtedy z internetem, ale zna tylko stopy z chwili wydania (zobacz
        /// <see cref="EmbeddedRateProvider.VerifiedUpTo"/>). Gdy <c>true</c>, a NBP jest niedostępne lub poda błędne dane,
        /// liczenie kończy się wyjątkiem - nie wracamy po cichu do stóp zaszytych.
        /// </summary>
        public bool UseOnlineRates { get; set; }

        public InterestCalculationInput Clone()
        {
            return (InterestCalculationInput)MemberwiseClone();
        }
    }
}
