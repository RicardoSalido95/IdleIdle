using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class DamageFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Calculate_WithoutDefense_DealsFullAttack()
        {
            Assert.That(DamageFormula.Calculate(10f, 0f, false, 2f), Is.EqualTo(10f).Within(Tolerance));
        }

        [Test]
        public void Calculate_DefenseEqualToScale_HalvesDamage()
        {
            float damage = DamageFormula.Calculate(10f, DamageFormula.DefenseScale, false, 2f);
            Assert.That(damage, Is.EqualTo(5f).Within(Tolerance));
        }

        [Test]
        public void Calculate_NegativeDefense_CountsAsZero()
        {
            Assert.That(DamageFormula.Calculate(10f, -50f, false, 2f), Is.EqualTo(10f).Within(Tolerance));
        }

        [Test]
        public void Calculate_Critical_AppliesMultiplier()
        {
            Assert.That(DamageFormula.Calculate(10f, 0f, true, 2.5f), Is.EqualTo(25f).Within(Tolerance));
        }

        [Test]
        public void RollCritical_RollBelowChance_IsCritical()
        {
            Assert.That(DamageFormula.RollCritical(0.25f, 0.1f), Is.True);
            Assert.That(DamageFormula.RollCritical(0.25f, 0.25f), Is.False);
            Assert.That(DamageFormula.RollCritical(0f, 0f), Is.False);
        }

        [Test]
        public void ExpectedDamagePerSecond_CountsAverageCritAndSpeed()
        {
            var stats = TestConfigs.HeroStats();
            stats.Attack = 10f;
            stats.AttacksPerSecond = 2f;
            stats.CritChance = 0.5f;
            stats.CritMultiplier = 3f;

            // 10 × 1 (sem defesa) × (1 + 0,5 × (3 − 1)) × 2 = 40
            Assert.That(DamageFormula.ExpectedDamagePerSecond(stats, 0f), Is.EqualTo(40f).Within(Tolerance));
        }
    }
}
