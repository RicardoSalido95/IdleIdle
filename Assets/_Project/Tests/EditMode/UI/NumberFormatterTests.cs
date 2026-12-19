using System.Text;
using IdleIdle.UI.Formatting;
using NUnit.Framework;

namespace IdleIdle.Tests.UI
{
    public sealed class NumberFormatterTests
    {
        [TestCase(0d, "0")]
        [TestCase(7d, "7")]
        [TestCase(999.9d, "999")]
        [TestCase(1000d, "1.00K")]
        [TestCase(1050d, "1.05K")]
        [TestCase(1234d, "1.23K")]
        [TestCase(12345d, "12.3K")]
        [TestCase(123456d, "123K")]
        [TestCase(999999d, "999K")]
        [TestCase(1e6d, "1.00M")]
        [TestCase(2.5e9d, "2.50B")]
        [TestCase(1e12d, "1.00T")]
        [TestCase(1e15d, "1.00aa")]
        [TestCase(1e18d, "1.00ab")]
        [TestCase(-1500d, "-1.50K")]
        public void AppendAbbreviated_FormatsWithSuffix(double value, string expected)
        {
            var builder = new StringBuilder();
            NumberFormatter.AppendAbbreviated(builder, value);
            Assert.That(builder.ToString(), Is.EqualTo(expected));
        }

        [TestCase(1.5d, "1.50")]
        [TestCase(1.006d, "1.01")]
        [TestCase(0d, "0.00")]
        [TestCase(12.346d, "12.35")]
        [TestCase(-0.5d, "-0.50")]
        public void AppendTwoDecimals_RoundsToHundredths(double value, string expected)
        {
            var builder = new StringBuilder();
            NumberFormatter.AppendTwoDecimals(builder, value);
            Assert.That(builder.ToString(), Is.EqualTo(expected));
        }

        [TestCase(0L, "0")]
        [TestCase(10L, "10")]
        [TestCase(1234567L, "1234567")]
        [TestCase(-42L, "-42")]
        public void AppendInteger_WritesDigits(long value, string expected)
        {
            var builder = new StringBuilder();
            NumberFormatter.AppendInteger(builder, value);
            Assert.That(builder.ToString(), Is.EqualTo(expected));
        }
    }
}
