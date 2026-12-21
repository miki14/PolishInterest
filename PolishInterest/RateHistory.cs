using System;
using System.Collections.Generic;
using System.Linq;

namespace PolishInterest
{
    /// <summary>
    /// Zamienia historię stóp ze źródła (plik zaszyty w bibliotece albo NBP) na listę gotową dla arytmetyki odsetek
    /// i po drodze sprawdza, czy dane wyglądają wiarygodnie. Lepiej zgłosić błąd niż liczyć odsetki z uszkodzonych stóp.
    /// </summary>
    internal static class RateHistory
    {
        /// <summary>Największa dopuszczalna stopa referencyjna (w historii NBP maksimum to 24%).</summary>
        internal const decimal MaxRatePercent = 25m;

        /// <summary>Największa dopuszczalna zmiana stopy między kolejnymi wpisami (w historii NBP maksimum to 2,5 p.p.).</summary>
        internal const decimal MaxStepPercent = 3m;

        /// <summary>Największa dopuszczalna podstawowa stopa lombardowa (w historii NBP maksimum to 27%).</summary>
        internal const decimal MaxLombardRatePercent = 30m;

        /// <summary>Największa dopuszczalna zmiana stopy lombardowej między kolejnymi wpisami (w historii NBP maksimum to 3,5 p.p.).</summary>
        internal const decimal MaxLombardStepPercent = 4m;

        /// <exception cref="InvalidOperationException">
        /// Historia jest pusta, ma stopę referencyjną poza zakresem 0-25%, zmianę większą niż 3 p.p. między kolejnymi wpisami albo powtórzoną datę;
        /// a gdy wpisy mają stopę lombardową: stopę poza zakresem 0-30% albo zmianę większą niż 4 p.p. między kolejnymi wpisami.
        /// </exception>
        internal static IReadOnlyList<InterestRatePeriod> ToPeriods(IReadOnlyList<ReferenceRateEntry> entries, string sourceName)
        {
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));

            if (entries.Count == 0)
                throw new InvalidOperationException($"Źródło {sourceName} nie podało żadnej stopy referencyjnej.");

            List<ReferenceRateEntry> sorted = entries.OrderBy(x => x.ValidFrom).ToList();
            var periods = new List<InterestRatePeriod>(sorted.Count);
            ReferenceRateEntry? previous = null;

            foreach (ReferenceRateEntry entry in sorted)
            {
                if (entry.ReferenceRatePercent < 0 || entry.ReferenceRatePercent > MaxRatePercent)
                {
                    throw new InvalidOperationException(
                        $"Źródło {sourceName} podało stopę referencyjną {entry.ReferenceRatePercent}% od {entry.ValidFrom:yyyy-MM-dd} " +
                        $"(dopuszczalny zakres to 0-{MaxRatePercent}%).");
                }

                if (previous != null)
                {
                    if (entry.ValidFrom == previous.ValidFrom)
                    {
                        throw new InvalidOperationException(
                            $"Źródło {sourceName} podało więcej niż jedną stopę referencyjną od {entry.ValidFrom:yyyy-MM-dd}.");
                    }

                    if (Math.Abs(entry.ReferenceRatePercent - previous.ReferenceRatePercent) > MaxStepPercent)
                    {
                        throw new InvalidOperationException(
                            $"Źródło {sourceName} podało zmianę stopy referencyjnej z {previous.ReferenceRatePercent}% na " +
                            $"{entry.ReferenceRatePercent}% od {entry.ValidFrom:yyyy-MM-dd} (dopuszczalna zmiana to najwyżej {MaxStepPercent} p.p.).");
                    }
                }

                if (entry.LombardRatePercent.HasValue)
                {
                    decimal lombard = entry.LombardRatePercent.Value;

                    if (lombard < 0 || lombard > MaxLombardRatePercent)
                    {
                        throw new InvalidOperationException(
                            $"Źródło {sourceName} podało stopę lombardową {lombard}% od {entry.ValidFrom:yyyy-MM-dd} " +
                            $"(dopuszczalny zakres to 0-{MaxLombardRatePercent}%).");
                    }

                    decimal? previousLombard = previous?.LombardRatePercent;

                    if (previousLombard.HasValue && Math.Abs(lombard - previousLombard.Value) > MaxLombardStepPercent)
                    {
                        throw new InvalidOperationException(
                            $"Źródło {sourceName} podało zmianę stopy lombardowej z {previousLombard.Value}% na " +
                            $"{lombard}% od {entry.ValidFrom:yyyy-MM-dd} (dopuszczalna zmiana to najwyżej {MaxLombardStepPercent} p.p.).");
                    }
                }

                periods.Add(new InterestRatePeriod(entry.ValidFrom, entry.ReferenceRatePercent, entry.LombardRatePercent));
                previous = entry;
            }

            // Lista bywa współdzielona (zaszyte stopy, pamięć podręczna), więc oddajemy ją tylko do odczytu.
            return periods.AsReadOnly();
        }
    }
}
