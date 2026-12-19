using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class OfflineFormulaTests
    {
        private const double Tolerance = 0.0001d;

        [Test]
        public void CalculateGold_UsesKillsTimesGoldTimesEfficiency()
        {
            // 100 s × 10 dps / 50 de vida = 20 abates; 20 × 2 de ouro × 0,5 = 20.
            double gold = OfflineFormula.CalculateGold(100d, 3600d, 0.5d, 10d, 50d, 2d);
            Assert.That(gold, Is.EqualTo(20d).Within(Tolerance));
        }

        [Test]
        public void CalculateGold_CapsElapsedTime()
        {
            double capped = OfflineFormula.CalculateGold(1_000_000d, 100d, 1d, 10d, 50d, 2d);
            double atCap = OfflineFormula.CalculateGold(100d, 100d, 1d, 10d, 50d, 2d);
            Assert.That(capped, Is.EqualTo(atCap).Within(Tolerance));
        }

        [Test]
        public void CalculateGold_CountsOnlyWholeKills()
        {
            // 9 s × 10 dps / 50 de vida = 1,8 → 1 abate.
            Assert.That(OfflineFormula.CalculateGold(9d, 3600d, 1d, 10d, 50d, 2d), Is.EqualTo(2d).Within(Tolerance));
        }

        [TestCase(-10d)]
        [TestCase(0d)]
        public void CalculateGold_NoTimeAway_GivesZero(double elapsed)
        {
            Assert.That(OfflineFormula.CalculateGold(elapsed, 3600d, 1d, 10d, 50d, 2d), Is.EqualTo(0d));
        }

        [Test]
        public void CalculateGold_NoDamage_GivesZero()
        {
            Assert.That(OfflineFormula.CalculateGold(100d, 3600d, 1d, 0d, 50d, 2d), Is.EqualTo(0d));
        }
    }
}
