using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    /// <summary>Testes das fórmulas das habilidades ativas.</summary>
    public sealed class SkillFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void SkillAttack_MultipliesHeroAttack_AndNeverGoesNegative()
        {
            Assert.That(SkillFormula.SkillAttack(10f, 2.5f), Is.EqualTo(25f).Within(Tolerance));
            Assert.That(SkillFormula.SkillAttack(10f, -1f), Is.EqualTo(0f));
        }

        [Test]
        public void SkillAttack_HugeAttack_SaturatesInsteadOfInfinity()
        {
            Assert.That(float.IsFinite(SkillFormula.SkillAttack(float.MaxValue, 3f)), Is.True);
        }

        [TestCase(1f, 1f, 0.5f)]
        [TestCase(1f, 0.5f, 0.6667f)]
        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, -2f, 1f)]
        public void FocusAttackInterval_DividesByOnePlusBonus(float interval, float bonus, float expected)
        {
            Assert.That(SkillFormula.FocusAttackInterval(interval, bonus), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void FocusCritChance_AddsBonus_CappedAtOne()
        {
            Assert.That(SkillFormula.FocusCritChance(0.1f, 0.2f), Is.EqualTo(0.3f).Within(Tolerance));
            Assert.That(SkillFormula.FocusCritChance(0.9f, 0.5f), Is.EqualTo(1f));
        }

        [TestCase(0.5f, 0.5f)]
        [TestCase(0f, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(2f, 0f)]
        [TestCase(-1f, 1f)]
        [TestCase(float.NaN, 1f)]
        public void SlowFactor_IsWhatIsLeftOfTheSpeed(float slow, float expected)
        {
            Assert.That(SkillFormula.SlowFactor(slow), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void BurnTickDamage_IsDamagePerSecondTimesInterval()
        {
            Assert.That(SkillFormula.BurnTickDamage(10f, 0.5f), Is.EqualTo(5f).Within(Tolerance));
            Assert.That(SkillFormula.BurnTickDamage(-10f, 0.5f), Is.EqualTo(0f));
        }

        [TestCase(5f, 10f, 0.5f)]
        [TestCase(0f, 10f, 0f)]
        [TestCase(12f, 10f, 1f)]
        [TestCase(5f, 0f, 0f)]
        public void CooldownFraction_IsRemainingOverCooldown(float remaining, float cooldown, float expected)
        {
            Assert.That(SkillFormula.CooldownFraction(remaining, cooldown), Is.EqualTo(expected).Within(Tolerance));
        }
    }
}
