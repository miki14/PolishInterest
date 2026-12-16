using System;
using System.Linq;
using System.Xml;
using Xunit;

namespace PolishInterest.Tests
{
    public class NbpReferenceRateXmlParserTests
    {
        // Skrócone próbki prawdziwych plików z static.nbp.pl/dane/stopy (struktura i zapis liczb jak w oryginale).
        private const string ArchiveSample = """
            <?xml version="1.0" encoding="utf-8"?>
            <stopy_procentowe_archiwum xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema"
                data_publikacji="2015-03-04">
                <pozycje
                    obowiazuje_od="2015-03-05">
                    <pozycja
                        id="ref"
                        oprocentowanie="1,50" />
                    <pozycja
                        id="lom"
                        oprocentowanie="2,50" />
                    <pozycja
                        id="dep"
                        oprocentowanie="0,50" />
                    <pozycja
                        id="red"
                        oprocentowanie="1,75" />
                </pozycje>
                <pozycje
                    obowiazuje_od="2014-10-09">
                    <pozycja
                        id="ref"
                        oprocentowanie="2,00" />
                    <pozycja
                        id="lom"
                        oprocentowanie="3,00" />
                </pozycje>
                <pozycje
                    obowiazuje_od="2026-03-05">
                    <pozycja
                        id="ref"
                        oprocentowanie="3,75" />
                    <pozycja
                        id="lom"
                        oprocentowanie="4,25" />
                    <pozycja
                        id="dys"
                        oprocentowanie="3,85" />
                </pozycje>
            </stopy_procentowe_archiwum>
            """;

        private const string CurrentSample = """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <stopy_procentowe data_publikacji="2026-03-05">
                <tabela
                    id="stoproc"
                    naglowek="Stopa procentowa:"
                    header="NBP base rates:">
                    <pozycja
                        id="ref"
                        nazwa="Stopa referencyjna"
                        name="Reference rate (minimum money market intervention rate)"
                        odnosnik="1"
                        oprocentowanie="3,75"
                        trend = "spadek"
                        obowiazuje_od="2026-03-05" />
                    <pozycja
                        id="lom"
                        nazwa="Stopa lombardowa"
                        oprocentowanie="4,25"
                        trend = "spadek"
                        obowiazuje_od="2026-03-05" />
                </tabela>
                <tabela
                    id="storo"
                    naglowek="Stopa rezerwy obowiązkowej:">
                    <pozycja
                        id="rowred"
                        nazwa="Oprocentowanie środków rezerwy obowiązkowej"
                        oprocentowanie="3,75"
                        obowiazuje_od="2026-03-05" />
                </tabela>
            </stopy_procentowe>
            """;

        [Fact]
        public void ParseArchive_ReturnsReferenceAndLombardRates_SortedByDate()
        {
            var result = NbpReferenceRateXmlParser.ParseArchive(ArchiveSample);

            var expected = new[]
            {
                new ReferenceRateEntry(new DateTime(2014, 10, 9), 2.00m, 3.00m),
                new ReferenceRateEntry(new DateTime(2015, 3, 5), 1.50m, 2.50m),
                new ReferenceRateEntry(new DateTime(2026, 3, 5), 3.75m, 4.25m)
            };

            Assert.Equal(expected, result.ToArray());
        }

        [Fact]
        public void ParseArchive_IgnoresLeadingByteOrderMark()
        {
            var result = NbpReferenceRateXmlParser.ParseArchive("\uFEFF" + ArchiveSample);

            Assert.Equal(3, result.Count);
        }

        [Fact]
        public void ParseCurrent_ReturnsReferenceRateWithItsDate()
        {
            var result = NbpReferenceRateXmlParser.ParseCurrent("\uFEFF" + CurrentSample);

            Assert.Equal(new ReferenceRateEntry(new DateTime(2026, 3, 5), 3.75m, 4.25m), result);
        }

        [Fact]
        public void ParseArchive_MissingLombardRate_GivesNullLombardRate()
        {
            const string xml = """
                <stopy_procentowe_archiwum>
                    <pozycje obowiazuje_od="2015-03-05">
                        <pozycja id="ref" oprocentowanie="1,50" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;

            var result = NbpReferenceRateXmlParser.ParseArchive(xml);

            Assert.Equal(new ReferenceRateEntry(new DateTime(2015, 3, 5), 1.50m), Assert.Single(result));
            Assert.Null(result[0].LombardRatePercent);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("")]
        [InlineData("2,5,0")]
        public void ParseArchive_InvalidLombardRate_Throws(string lombard)
        {
            string xml = $"""
                <stopy_procentowe_archiwum>
                    <pozycje obowiazuje_od="2015-03-05">
                        <pozycja id="ref" oprocentowanie="1,50" />
                        <pozycja id="lom" oprocentowanie="{lombard}" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;

            Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseArchive(xml));
        }

        [Fact]
        public void ParseCurrent_MissingLombardRate_GivesNullLombardRate()
        {
            const string xml = """
                <stopy_procentowe>
                    <tabela id="stoproc">
                        <pozycja id="ref" oprocentowanie="3,75" obowiazuje_od="2026-03-05" />
                    </tabela>
                </stopy_procentowe>
                """;

            var result = NbpReferenceRateXmlParser.ParseCurrent(xml);

            Assert.Equal(3.75m, result.ReferenceRatePercent);
            Assert.Null(result.LombardRatePercent);
        }

        [Fact]
        public void ParseCurrent_LombardRateFromDifferentDate_IsIgnored()
        {
            // Stopa lombardowa obowiązująca od innego dnia niż referencyjna nie pasuje do tego wpisu, więc jej nie przypisujemy.
            const string xml = """
                <stopy_procentowe>
                    <tabela id="stoproc">
                        <pozycja id="ref" oprocentowanie="3,75" obowiazuje_od="2026-03-05" />
                        <pozycja id="lom" oprocentowanie="4,50" obowiazuje_od="2025-12-04" />
                    </tabela>
                </stopy_procentowe>
                """;

            var result = NbpReferenceRateXmlParser.ParseCurrent(xml);

            Assert.Null(result.LombardRatePercent);
        }

        [Fact]
        public void ParseCurrent_InvalidLombardRate_Throws()
        {
            const string xml = """
                <stopy_procentowe>
                    <tabela id="stoproc">
                        <pozycja id="ref" oprocentowanie="3,75" obowiazuje_od="2026-03-05" />
                        <pozycja id="lom" oprocentowanie="abc" obowiazuje_od="2026-03-05" />
                    </tabela>
                </stopy_procentowe>
                """;

            Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseCurrent(xml));
        }

        [Fact]
        public void ParseArchive_MissingReferenceRate_Throws()
        {
            const string xml = """
                <stopy_procentowe_archiwum>
                    <pozycje obowiazuje_od="2015-03-05">
                        <pozycja id="lom" oprocentowanie="2,50" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;

            var exception = Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseArchive(xml));

            Assert.Contains("2015-03-05", exception.Message);
        }

        [Theory]
        [InlineData("2015-3-5")]
        [InlineData("05.03.2015")]
        [InlineData("")]
        public void ParseArchive_InvalidDate_Throws(string date)
        {
            string xml = $"""
                <stopy_procentowe_archiwum>
                    <pozycje obowiazuje_od="{date}">
                        <pozycja id="ref" oprocentowanie="1,50" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;

            Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseArchive(xml));
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("")]
        [InlineData("1,5,0")]
        public void ParseArchive_InvalidRate_Throws(string rate)
        {
            string xml = $"""
                <stopy_procentowe_archiwum>
                    <pozycje obowiazuje_od="2015-03-05">
                        <pozycja id="ref" oprocentowanie="{rate}" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;

            Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseArchive(xml));
        }

        [Fact]
        public void ParseArchive_MissingAttribute_Throws()
        {
            const string xml = """
                <stopy_procentowe_archiwum>
                    <pozycje>
                        <pozycja id="ref" oprocentowanie="1,50" />
                    </pozycje>
                </stopy_procentowe_archiwum>
                """;

            var exception = Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseArchive(xml));

            Assert.Contains("obowiazuje_od", exception.Message);
        }

        [Fact]
        public void ParseArchive_UnexpectedRootElement_Throws()
        {
            Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseArchive("<html><body>Access denied</body></html>"));
        }

        [Fact]
        public void ParseArchive_NotXml_Throws()
        {
            Assert.Throws<XmlException>(() => NbpReferenceRateXmlParser.ParseArchive("Access denied"));
        }

        [Fact]
        public void ParseArchive_DtdIsProhibited()
        {
            const string xml = """
                <!DOCTYPE stopy_procentowe_archiwum [<!ENTITY x "y">]>
                <stopy_procentowe_archiwum />
                """;

            Assert.Throws<XmlException>(() => NbpReferenceRateXmlParser.ParseArchive(xml));
        }

        [Fact]
        public void ParseArchive_EmptyArchive_ReturnsEmptyList()
        {
            var result = NbpReferenceRateXmlParser.ParseArchive("<stopy_procentowe_archiwum />");

            Assert.Empty(result);
        }

        [Fact]
        public void ParseCurrent_MissingReferenceRate_Throws()
        {
            const string xml = """
                <stopy_procentowe>
                    <tabela id="stoproc">
                        <pozycja id="lom" oprocentowanie="4,25" obowiazuje_od="2026-03-05" />
                    </tabela>
                </stopy_procentowe>
                """;

            Assert.Throws<FormatException>(() => NbpReferenceRateXmlParser.ParseCurrent(xml));
        }
    }
}
