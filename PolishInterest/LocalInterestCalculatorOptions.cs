using System;

namespace PolishInterest
{
    /// <summary>Ustawienia <see cref="LocalInterestCalculator"/>, wspólne dla wszystkich jego obliczeń.</summary>
    public sealed class LocalInterestCalculatorOptions
    {
        /// <summary>
        /// Czy pobierać aktualne stopy z NBP (static.nbp.pl) zamiast używać stóp zaszytych w bibliotece. Domyślnie <c>false</c>:
        /// biblioteka nie łączy się wtedy z internetem, ale zna tylko stopy z chwili wydania (zobacz
        /// <see cref="EmbeddedRateProvider.VerifiedUpTo"/>). Gdy <c>true</c>, stopy są pobierane przy pierwszym liczeniu
        /// (nie przy tworzeniu kalkulatora) i trzymane w pamięci przez <see cref="OnlineCacheDuration"/>; gdy NBP jest
        /// niedostępne lub poda błędne dane, liczenie kończy się wyjątkiem - nie wracamy po cichu do stóp zaszytych.
        /// </summary>
        public bool UseOnlineRates { get; set; }

        /// <summary>
        /// Jak długo trzymać w pamięci stopy pobrane z NBP, zanim zostaną pobrane ponownie; ma znaczenie tylko przy
        /// <see cref="UseOnlineRates"/>. Domyślnie <see cref="NbpRateProvider.DefaultCacheDuration"/>. Czas nie może być ujemny;
        /// <see cref="TimeSpan.Zero"/> wyłącza pamięć podręczną (każde liczenie odpytuje NBP).
        /// </summary>
        public TimeSpan OnlineCacheDuration { get; set; } = NbpRateProvider.DefaultCacheDuration;
    }
}
