using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    /// <summary>Testes da cura do Roubo de vida.</summary>
    public sealed class LifeStealFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Heal_IsAFractionOfTheDamage()
        {
            Assert.That(LifeStealFormula.Heal(50f, 0.1f, 20f, 100f), Is.EqualTo(5f).Within(Tolerance));
        }

        [Test]
        public void Heal_NeverPassesMaxHealth()
        {
            Assert.That(LifeStealFormula.Heal(1000f, 0.5f, 90f, 100f), Is.EqualTo(10f).Within(Tolerance));
            Assert.That(LifeStealFormula.Heal(1000f, 0.5f, 100f, 100f), Is.EqualTo(0f));
        }

        [TestCase(0f, 0.1f)]
        [TestCase(10f, 0f)]
        [TestCase(-5f, 0.1f)]
        [TestCase(float.NaN, 0.1f)]
        [TestCase(10f, float.NaN)]
        public void Heal_InvalidOrZeroInputs_HealNothing(float damage, float lifeSteal)
        {
            Assert.That(LifeStealFormula.Heal(damage, lifeSteal, 10f, 100f), Is.EqualTo(0f));
        }

        [Test]
        public void Heal_HugeDamage_StaysFinite()
        {
            float heal = LifeStealFormula.Heal(float.MaxValue, 0.25f, 0f, float.MaxValue);
            Assert.That(float.IsFinite(heal), Is.True);
        }
    }
}
