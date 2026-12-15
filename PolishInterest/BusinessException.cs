using System;

namespace PolishInterest
{
    /// <summary>
    /// Błąd wynikający z danych lub reguł liczenia odsetek (np. brak stopy dla któregoś dnia albo okres sprzed pierwszej
    /// obsługiwanej daty), a nie z awarii technicznej. Komunikat jest po polsku i nadaje się do pokazania użytkownikowi.
    /// </summary>
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }

        public BusinessException(string message, Exception innerException) : base(message, innerException) { }
    }
}
