using IdleIdle.Core.Attributes;
using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class AttributeFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [TestCase(1, 0)]
        [TestCase(2, 2)]
        [TestCase(5, 8)]
        [TestCase(0, 0)]
        public void TotalPoints_GrowsWithLevel(int level, int expected)
        {
            Assert.That(AttributeFormula.TotalPoints(TestConfigs.Attributes(), level), Is.EqualTo(expected));
        }

        [Test]
        public void Apply_EachPointAddsItsBonus()
        {
            var points = new AttributePoints();
            points.Restore(new[] { 2, 3, 4, 5 }); // força, vida, defesa, velocidade

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());

            Assert.That(stats.Attack, Is.EqualTo(10f + 2 * 5f).Within(Tolerance));
            Assert.That(stats.MaxHealth, Is.EqualTo(100f + 3 * 10f).Within(Tolerance));
            Assert.That(stats.Defense, Is.EqualTo(0f + 4 * 3f).Within(Tolerance));
            Assert.That(stats.AttacksPerSecond, Is.EqualTo(1f * (1f + 5 * 0.1f)).Within(Tolerance));
        }

        [Test]
        public void Apply_AttackSpeedIsCapped()
        {
            var points = new AttributePoints();
            points.Restore(new[] { 0, 0, 0, 100 });

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());

            Assert.That(stats.AttacksPerSecond, Is.EqualTo(2f).Within(Tolerance));
        }

        [Test]
        public void Restore_NegativeAndShortArrays_AreSafe()
        {
            var points = new AttributePoints();
            points.Restore(new[] { -3, 2 });

            Assert.That(points.Get(HeroAttribute.Strength), Is.EqualTo(0));
            Assert.That(points.Get(HeroAttribute.Vitality), Is.EqualTo(2));
            Assert.That(points.Get(HeroAttribute.AttackSpeed), Is.EqualTo(0));
            Assert.That(points.TotalSpent, Is.EqualTo(2));
        }
    }
}
