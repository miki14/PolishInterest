using System;

namespace PolishInterest
{
    /// <summary>
    /// Błąd wynikający z danych lub reguł liczenia odsetek (np. brak stopy dla któregoś dnia albo okres sprzed pierwszej
    /// obsługiwanej daty), a nie z awarii technicznej. Komunikat jest po polsku i nadaje się do pokazania użytkownikowi.
    /// </summary>
    public class BusinessException : Exception
    {
        /// <summary>Tworzy wyjątek z komunikatem dla użytkownika.</summary>
        /// <param name="message">Komunikat po polsku, nadający się do pokazania użytkownikowi.</param>
        public BusinessException(string message) : base(message) { }

        /// <summary>Tworzy wyjątek z komunikatem dla użytkownika i wyjątkiem, który go wywołał.</summary>
        /// <param name="message">Komunikat po polsku, nadający się do pokazania użytkownikowi.</param>
        /// <param name="innerException">Wyjątek, który spowodował ten błąd.</param>
        public BusinessException(string message, Exception innerException) : base(message, innerException) { }
    }
}
