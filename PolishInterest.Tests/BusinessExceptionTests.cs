using System;
using Xunit;

namespace PolishInterest.Tests
{
    public class BusinessExceptionTests
    {
        [Fact]
        public void Constructor_WithMessage_KeepsMessage()
        {
            var exception = new BusinessException("Brak stopy dla 2021-01-10.");

            Assert.Equal("Brak stopy dla 2021-01-10.", exception.Message);
            Assert.Null(exception.InnerException);
        }

        [Fact]
        public void Constructor_WithInnerException_KeepsMessageAndInnerException()
        {
            var inner = new FormatException("Nieprawidłowa data.");

            var exception = new BusinessException("Nie udało się odczytać stóp.", inner);

            Assert.Equal("Nie udało się odczytać stóp.", exception.Message);
            Assert.Same(inner, exception.InnerException);
        }
    }
}
