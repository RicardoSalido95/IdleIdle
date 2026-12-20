using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class PassiveFormulaTests
    {
        private static PassiveSkillConfig Config(float chancePerRank = 0.04f, int unlockLevel = 10, int maxRank = 20, float damageFactor = 0.5f)
        {
            return new PassiveSkillConfig { UnlockLevel = unlockLevel, MaxRank = maxRank, ChancePerRank = chancePerRank, DamageFactor = damageFactor };
        }

        [TestCase(0, 0f)]
        [TestCase(1, 0.04f)]
        [TestCase(10, 0.4f)]
        [TestCase(30, 1f)] // nunca passa de 100%
        [TestCase(-3, 0f)]
        public void Chance_GrowsPerRank_AndCapsAtOne(int rank, float expected)
        {
            Assert.That(PassiveFormula.Chance(Config(), rank), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void Chance_WithoutChancePerRank_IsZero()
        {
            Assert.That(PassiveFormula.Chance(Config(chancePerRank: 0f), 5), Is.EqualTo(0f));
        }

        [TestCase(9, false)]
        [TestCase(10, true)]
        [TestCase(50, true)]
        public void IsUnlocked_FromUnlockLevel(int heroLevel, bool expected)
        {
            Assert.That(PassiveFormula.IsUnlocked(Config(), heroLevel), Is.EqualTo(expected));
        }

        [Test]
        public void IsUnlocked_PassiveWithoutRanks_NeverUnlocks()
        {
            Assert.That(PassiveFormula.IsUnlocked(Config(maxRank: 0), 999), Is.False);
        }

        [TestCase(5, 9, 0)]   // trancada
        [TestCase(5, 10, 15)]
        [TestCase(20, 10, 0)] // no máximo
        [TestCase(25, 10, 0)] // acima do máximo (save editado)
        public void RemainingRanks_RespectsLockAndMax(int owned, int heroLevel, int expected)
        {
            Assert.That(PassiveFormula.RemainingRanks(Config(), owned, heroLevel), Is.EqualTo(expected));
        }

        [TestCase(0.5f, 5f)]
        [TestCase(0f, 10f)]   // fator inválido conta como 1
        [TestCase(-1f, 10f)]
        public void ScaledDamage_UsesFactor(float factor, float expected)
        {
            Assert.That(PassiveFormula.ScaledDamage(10f, Config(damageFactor: factor)), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0.3f, 0.29f, true)]
        [TestCase(0.3f, 0.3f, false)]
        [TestCase(0f, 0f, false)]   // sem chance nunca dispara
        [TestCase(1f, 0.9999f, true)]
        public void Roll_BelowChance(float chance, float roll, bool expected)
        {
            Assert.That(PassiveFormula.Roll(chance, roll), Is.EqualTo(expected));
        }
    }
}
