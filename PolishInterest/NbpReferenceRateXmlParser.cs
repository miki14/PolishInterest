using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace PolishInterest
{
    /// <summary>
    /// Czyta pliki XML z podstawowymi stopami procentowymi NBP (static.nbp.pl/dane/stopy):
    /// archiwum z całą historią (<c>stopy_procentowe_archiwum.xml</c>) i plik z bieżącymi stopami (<c>stopy_procentowe.xml</c>).
    /// Parser jest ścisły: brak stopy referencyjnej, zła data albo zły format liczby to <see cref="FormatException"/>,
    /// a nie pominięty wpis - lepiej zgłosić problem niż cicho zgubić stopę. Oprócz stopy referencyjnej czyta też podstawową
    /// stopę lombardową (<c>lom</c>); jej brak nie jest błędem (wpis dostaje wtedy <c>null</c>), ale zły format już tak.
    /// </summary>
    internal static class NbpReferenceRateXmlParser
    {
        private const string ReferenceRateId = "ref";
        private const string LombardRateId = "lom";

        /// <summary>Wszystkie stopy referencyjne z archiwum, posortowane rosnąco po dacie.</summary>
        public static IReadOnlyList<ReferenceRateEntry> ParseArchive(string xml)
        {
            XElement root = LoadRoot(xml, "stopy_procentowe_archiwum");
            var entries = new List<ReferenceRateEntry>();

            foreach (XElement group in root.Elements("pozycje"))
            {
                DateTime validFrom = ParseDate(RequiredAttribute(group, "obowiazuje_od"));

                XElement reference = group.Elements("pozycja").SingleOrDefault(x => (string?)x.Attribute("id") == ReferenceRateId)
                    ?? throw new FormatException(
                        $"W archiwum NBP brak stopy referencyjnej dla pozycji obowiązującej od {RequiredAttribute(group, "obowiazuje_od")}.");

                XElement? lombard = group.Elements("pozycja").SingleOrDefault(x => (string?)x.Attribute("id") == LombardRateId);
                decimal? lombardRate = lombard == null ? (decimal?)null : ParsePercent(RequiredAttribute(lombard, "oprocentowanie"));

                entries.Add(new ReferenceRateEntry(validFrom, ParsePercent(RequiredAttribute(reference, "oprocentowanie")), lombardRate));
            }

            return entries.OrderBy(x => x.ValidFrom).ToList();
        }

        /// <summary>
        /// Bieżąca stopa referencyjna z pliku z aktualnymi stopami razem ze stopą lombardową. Stopę lombardową bierzemy tylko wtedy,
        /// gdy obowiązuje od tego samego dnia co stopa referencyjna (NBP zmienia je razem); inaczej wpis ma <c>null</c> zamiast lombardowej.
        /// </summary>
        public static ReferenceRateEntry ParseCurrent(string xml)
        {
            XElement root = LoadRoot(xml, "stopy_procentowe");

            XElement reference = root.Descendants("pozycja").SingleOrDefault(x => (string?)x.Attribute("id") == ReferenceRateId)
                ?? throw new FormatException("W pliku z bieżącymi stopami NBP brak stopy referencyjnej.");

            DateTime validFrom = ParseDate(RequiredAttribute(reference, "obowiazuje_od"));

            XElement? lombard = root.Descendants("pozycja").SingleOrDefault(x => (string?)x.Attribute("id") == LombardRateId);
            decimal? lombardRate = null;

            if (lombard != null && ParseDate(RequiredAttribute(lombard, "obowiazuje_od")) == validFrom)
                lombardRate = ParsePercent(RequiredAttribute(lombard, "oprocentowanie"));

            return new ReferenceRateEntry(validFrom, ParsePercent(RequiredAttribute(reference, "oprocentowanie")), lombardRate);
        }

        private static XElement LoadRoot(string xml, string expectedRootName)
        {
            // Pliki NBP zaczynają się od znacznika BOM; DTD wyłączamy (nie ma po co go przetwarzać).
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

            using var stringReader = new StringReader(xml.TrimStart('\uFEFF'));
            using var reader = XmlReader.Create(stringReader, settings);

            // Dokument bez elementu głównego XDocument.Load odrzuca już wyjątkiem XmlException, więc Root nigdy nie jest null.
            XElement root = XDocument.Load(reader).Root!;

            if (root.Name.LocalName != expectedRootName)
                throw new FormatException($"Nieoczekiwany element główny pliku NBP: {root.Name.LocalName} (oczekiwano {expectedRootName}).");

            return root;
        }

        private static string RequiredAttribute(XElement element, string name)
        {
            return (string?)element.Attribute(name)
                ?? throw new FormatException($"Brak atrybutu {name} w elemencie {element.Name.LocalName}.");
        }

        private static DateTime ParseDate(string text)
        {
            if (!DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                throw new FormatException($"Nieprawidłowa data w pliku NBP: {text}.");

            return date;
        }

        private static decimal ParsePercent(string text)
        {
            // NBP zapisuje liczby z przecinkiem dziesiętnym, np. "3,75".
            if (!decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value))
                throw new FormatException($"Nieprawidłowa wartość stopy w pliku NBP: {text}.");

            return value;
        }
    }
}
