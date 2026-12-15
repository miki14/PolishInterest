using System;

namespace PolishInterest
{
    /// <summary>Dane wejściowe liczenia odsetek: kwota oraz okres od terminu płatności do dnia wpłaty.</summary>
    public class InterestCalculationInput
    {
        /// <summary>Kwota, od której liczymy odsetki.</summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Termin płatności; odsetki naliczamy od dnia następnego. Gdy termin wypada w dzień wolny od pracy, a
        /// <see cref="ShiftDeadlineForHolidays"/> jest włączone, odsetki naliczamy od dnia następnego po przesuniętym terminie.
        /// </summary>
        public DateTime DateStart { get; set; }

        /// <summary>Dzień wpłaty; odsetki naliczamy włącznie z tym dniem.</summary>
        public DateTime DateEnd { get; set; }

        /// <summary>
        /// Rodzaj liczonych odsetek (zobacz <see cref="PolishInterest.InterestType"/>). Domyślnie odsetki ustawowe za opóźnienie
        /// (<see cref="PolishInterest.InterestType.StatutoryDelay"/>).
        /// </summary>
        public InterestType InterestType { get; set; } = InterestType.StatutoryDelay;

        /// <summary>
        /// Czy pobrać aktualne stopy z NBP (static.nbp.pl) zamiast użyć stóp zaszytych w bibliotece. Domyślnie <c>false</c>:
        /// biblioteka nie łączy się wtedy z internetem, ale zna tylko stopy z chwili wydania (zobacz
        /// <see cref="EmbeddedRateProvider.VerifiedUpTo"/>). Gdy <c>true</c>, a NBP jest niedostępne lub poda błędne dane,
        /// liczenie kończy się wyjątkiem - nie wracamy po cichu do stóp zaszytych.
        /// </summary>
        public bool UseOnlineRates { get; set; }

        /// <summary>
        /// Czy przesunąć termin płatności, gdy wypada w dzień wolny od pracy (art. 115 KC): termin upływa wtedy następnego dnia
        /// roboczego, czyli takiego, który nie jest świętem, niedzielą ani (od 2017 r.) sobotą (zobacz <see cref="PolishHolidays"/>).
        /// Domyślnie <c>true</c>, bo tak stanowią przepisy. Gdy <c>false</c>, odsetki liczymy od dnia następnego po terminie
        /// podanym w <see cref="DateStart"/>, bez żadnych przesunięć.
        /// </summary>
        public bool ShiftDeadlineForHolidays { get; set; } = true;

        public InterestCalculationInput Clone()
        {
            return (InterestCalculationInput)MemberwiseClone();
        }
    }
}
