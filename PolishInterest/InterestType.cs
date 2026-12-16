namespace PolishInterest
{
    /// <summary>
    /// Rodzaj odsetek. Odsetki z Kodeksu cywilnego (cztery pierwsze rodzaje) liczą się od stopy referencyjnej NBP:
    /// różnią się stałym dodatkiem do niej (punkty procentowe) oraz mnożnikiem, który stosujemy do sumy stopy i dodatku,
    /// a stopa zmienia się w dniu zmiany stopy NBP.
    /// Odsetki podatkowe (<see cref="TaxBasic"/>, <see cref="TaxReduced"/>, <see cref="TaxIncreased"/>) liczą się od podstawowej stopy lombardowej NBP
    /// według zasad Ordynacji podatkowej, które różnią się od cywilnych (rok zawsze 365 dni, zaokrąglenie sumy do pełnych złotych);
    /// zobacz <see cref="TaxInterestMath"/>.
    /// Odsetki w transakcjach handlowych (<see cref="CommercialTransaction"/>, <see cref="CommercialTransactionPublicHealthcare"/>)
    /// mają inną regułę: stopa referencyjna z pierwszego dnia półrocza obowiązuje przez całe półrocze; zobacz <see cref="CommercialInterestMath"/>.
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
        MaximumDelay = 3,

        /// <summary>
        /// Odsetki za zwłokę od zaległości podatkowych, stawka podstawowa (art. 56 § 1 Ordynacji podatkowej):
        /// 200% podstawowej stopy lombardowej + 2 p.p., nie mniej niż 8%.
        /// </summary>
        TaxBasic = 4,

        /// <summary>Odsetki podatkowe według stawki obniżonej (art. 56a Ordynacji podatkowej): 50% stawki podstawowej.</summary>
        TaxReduced = 5,

        /// <summary>Odsetki podatkowe według stawki podwyższonej (art. 56b Ordynacji podatkowej, VAT i akcyza): 150% stawki podstawowej.</summary>
        TaxIncreased = 6,

        /// <summary>
        /// Odsetki ustawowe za opóźnienie w transakcjach handlowych (art. 4 pkt 3 i art. 11b ustawy o przeciwdziałaniu nadmiernym
        /// opóźnieniom w transakcjach handlowych): stopa referencyjna z 1 stycznia (dla odsetek za styczeń-czerwiec) albo z 1 lipca
        /// (dla odsetek za lipiec-grudzień) + 10 p.p.; za półrocza do końca 2019 r. + 8 p.p.
        /// </summary>
        CommercialTransaction = 7,

        /// <summary>
        /// Odsetki w transakcjach handlowych, w których dłużnikiem jest publiczny podmiot leczniczy: stopa referencyjna z pierwszego dnia
        /// półrocza + 8 p.p. (art. 4 pkt 3 lit. a ustawy o przeciwdziałaniu nadmiernym opóźnieniom w transakcjach handlowych).
        /// </summary>
        CommercialTransactionPublicHealthcare = 8
    }
}
