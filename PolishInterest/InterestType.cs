namespace PolishInterest
{
    /// <summary>
    /// Rodzaj odsetek wynikających z Kodeksu cywilnego. Wszystkie rodzaje liczone są od stopy referencyjnej NBP:
    /// różnią się stałym dodatkiem do niej (punkty procentowe) oraz mnożnikiem, który stosujemy do sumy stopy i dodatku.
    /// </summary>
    public enum InterestType
    {
        /// <summary>Odsetki ustawowe za opóźnienie (art. 481 § 2 KC): stopa referencyjna + 5,5 p.p. Rodzaj domyślny.</summary>
        StatutoryDelay = 0,

        /// <summary>Odsetki ustawowe, czyli kapitałowe (art. 359 § 2 KC): stopa referencyjna + 3,5 p.p.</summary>
        StatutoryCapital = 1,

        /// <summary>Odsetki maksymalne (art. 359 § 2¹ KC): dwukrotność odsetek ustawowych, czyli 2 × (stopa referencyjna + 3,5 p.p.).</summary>
        MaximumCapital = 2,

        /// <summary>Odsetki maksymalne za opóźnienie (art. 481 § 2¹ KC): dwukrotność odsetek ustawowych za opóźnienie, czyli 2 × (stopa referencyjna + 5,5 p.p.).</summary>
        MaximumDelay = 3
    }
}
