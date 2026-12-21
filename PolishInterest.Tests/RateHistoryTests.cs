using System;
using Xunit;

namespace PolishInterest.Tests
{
    public class RateHistoryTests
    {
        // Reszta reguł wiarygodności stóp jest sprawdzana przez testy dostawców (NbpRateProviderTests, EmbeddedRateProviderTests).

        [Fact]
        public void ToPeriods_NullEntries_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RateHistory.ToPeriods(null!, "testowe"));
        }
    }
}
