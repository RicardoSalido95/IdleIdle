using IdleIdle.Core.Offline;
using NUnit.Framework;

namespace IdleIdle.Tests.Offline
{
    public sealed class RealTimeGapDetectorTests
    {
        private const double MinGap = 5d;

        [Test]
        public void Sample_FirstCall_ReturnsZero()
        {
            var detector = new RealTimeGapDetector(MinGap);
            Assert.That(detector.Sample(1000d), Is.EqualTo(0d));
        }

        [Test]
        public void Sample_NormalFrames_ReturnZero()
        {
            var detector = new RealTimeGapDetector(MinGap);
            detector.Sample(1000d);
            Assert.That(detector.Sample(1000.016d), Is.EqualTo(0d));
            Assert.That(detector.Sample(1004d), Is.EqualTo(0d));
        }

        [Test]
        public void Sample_LongGap_ReturnsWholeGap()
        {
            // Ex.: celular voltou após 1 hora em segundo plano, ou PC acordou da suspensão.
            var detector = new RealTimeGapDetector(MinGap);
            detector.Sample(1000d);
            Assert.That(detector.Sample(4600d), Is.EqualTo(3600d));
        }

        [Test]
        public void Sample_GapIsCountedOnlyOnce()
        {
            var detector = new RealTimeGapDetector(MinGap);
            detector.Sample(1000d);
            detector.Sample(4600d);
            Assert.That(detector.Sample(4600.016d), Is.EqualTo(0d));
        }

        [Test]
        public void Sample_ClockGoesBackwards_ReturnsZero()
        {
            var detector = new RealTimeGapDetector(MinGap);
            detector.Sample(1000d);
            Assert.That(detector.Sample(500d), Is.EqualTo(0d));
        }
    }
}
