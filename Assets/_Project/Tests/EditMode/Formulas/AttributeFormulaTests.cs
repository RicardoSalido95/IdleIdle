using IdleIdle.Core.Attributes;
using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class AttributeFormulaTests
    {
        private const float Tolerance = 0.0001f;
        private const double GoldTolerance = 1e-6;

        [Test]
        public void Apply_StrengthAndVitalityMultiply_DefenseAndSpeedAdd()
        {
            var points = new AttributePoints();
            points.Restore(new[] { 2, 3, 4, 5 }); // força, vida, defesa, velocidade

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());

            // Força e Vida multiplicam (juros compostos); Defesa e Velocidade somam.
            Assert.That(stats.Attack, Is.EqualTo(10f * 1.5f * 1.5f).Within(Tolerance));
            Assert.That(stats.MaxHealth, Is.EqualTo(100f * 1.1f * 1.1f * 1.1f).Within(0.001f));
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
        public void Apply_PrecisionAddsCritChance_UpToTheCap()
        {
            var points = new AttributePoints();
            points.Restore(new[] { 0, 0, 0, 0, 3 }); // 3 de Precisão: 0 + 3 × 0,1

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());
            Assert.That(stats.CritChance, Is.EqualTo(0.3f).Within(Tolerance));

            points.Restore(new[] { 0, 0, 0, 0, 100 });
            stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());
            Assert.That(stats.CritChance, Is.EqualTo(0.5f).Within(Tolerance), "teto de 50%");
        }

        [Test]
        public void Apply_CritDamageAddsToTheMultiplier_WithoutCap()
        {
            var points = new AttributePoints();
            points.Restore(new[] { 0, 0, 0, 0, 0, 4 }); // 2 + 4 × 0,5

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());

            Assert.That(stats.CritMultiplier, Is.EqualTo(4f).Within(Tolerance));
        }

        [Test]
        public void Apply_LifeStealAddsPerPoint_UpToTheCap()
        {
            var points = new AttributePoints();
            points.Restore(new[] { 0, 0, 0, 0, 0, 0, 2 });

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());
            Assert.That(stats.LifeSteal, Is.EqualTo(0.2f).Within(Tolerance));

            points.Restore(new[] { 0, 0, 0, 0, 0, 0, 1000 });
            stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());
            Assert.That(stats.LifeSteal, Is.EqualTo(0.5f).Within(Tolerance), "teto de 50%");
        }

        [Test]
        public void GoldMultiplier_AddsPerGreedPoint()
        {
            var points = new AttributePoints();
            Assert.That(AttributeFormula.GoldMultiplier(points, TestConfigs.Attributes()), Is.EqualTo(1d).Within(GoldTolerance));

            points.Restore(new[] { 0, 0, 0, 0, 0, 0, 0, 3 }); // 1 + 3 × 0,5
            Assert.That(AttributeFormula.GoldMultiplier(points, TestConfigs.Attributes()), Is.EqualTo(2.5d).Within(GoldTolerance));
        }

        [Test]
        public void Apply_NewAttributesAtMaximumPoints_StayFinite()
        {
            int max = AttributePoints.MaxPerAttribute;
            var points = new AttributePoints();
            points.Restore(new[] { 0, 0, 0, 0, max, max, max, max });

            var stats = AttributeFormula.Apply(TestConfigs.HeroStats(), points, TestConfigs.Attributes());

            Assert.That(float.IsFinite(stats.CritChance) && float.IsFinite(stats.CritMultiplier) && float.IsFinite(stats.LifeSteal), Is.True);
            Assert.That(double.IsFinite(AttributeFormula.GoldMultiplier(points, TestConfigs.Attributes())), Is.True);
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

        // ---------- Preço em ouro ----------

        [TestCase(0, 10d)]
        [TestCase(1, 20d)]
        [TestCase(3, 80d)]
        public void NextCost_GrowsByMultiplierPerPointOwned(int owned, double expected)
        {
            Assert.That(AttributeCostFormula.NextCost(TestConfigs.Doubling(), owned), Is.EqualTo(expected).Within(GoldTolerance));
        }

        [TestCase(0, 1, 10d)]
        [TestCase(0, 3, 70d)]   // 10 + 20 + 40
        [TestCase(2, 2, 120d)]  // 40 + 80
        [TestCase(5, 0, 0d)]
        public void TotalCost_IsGeometricSum(int owned, int count, double expected)
        {
            Assert.That(AttributeCostFormula.TotalCost(TestConfigs.Doubling(), owned, count), Is.EqualTo(expected).Within(GoldTolerance));
        }

        [Test]
        public void TotalCost_FlatGrowth_IsPriceTimesCount()
        {
            var flat = new AttributeCostConfig { BaseCost = 10d, Growth = 1d };
            Assert.That(AttributeCostFormula.TotalCost(flat, 7, 4), Is.EqualTo(40d).Within(GoldTolerance));
        }

        [TestCase(0, 0d, 0)]
        [TestCase(0, 9.99d, 0)]
        [TestCase(0, 10d, 1)]
        [TestCase(0, 69.99d, 2)]
        [TestCase(0, 70d, 3)]    // exatamente o preço de 3: a borda não pode errar por um
        [TestCase(0, 149d, 3)]
        [TestCase(0, 150d, 4)]
        [TestCase(2, 119d, 1)]
        [TestCase(2, 120d, 2)]
        public void MaxAffordable_InvertsTheSum(int owned, double gold, int expected)
        {
            Assert.That(AttributeCostFormula.MaxAffordable(TestConfigs.Doubling(), owned, gold), Is.EqualTo(expected));
        }

        [Test]
        public void MaxAffordable_FlatGrowth_DividesGold()
        {
            var flat = new AttributeCostConfig { BaseCost = 10d, Growth = 1d };
            Assert.That(AttributeCostFormula.MaxAffordable(flat, 3, 95d), Is.EqualTo(9));
        }

        [Test]
        public void MaxAffordable_MatchesBruteForce()
        {
            // Confere a fórmula fechada contra a conta ponto a ponto, num preço "feio" (crescimento 1,12).
            var cost = new AttributeCostConfig { BaseCost = 5d, Growth = 1.12d };
            for (int owned = 0; owned < 40; owned += 7)
            {
                for (double gold = 0d; gold < 5000d; gold += 137.3d)
                {
                    int expected = 0;
                    double spent = 0d;
                    while (spent + AttributeCostFormula.NextCost(cost, owned + expected) <= gold)
                    {
                        spent += AttributeCostFormula.NextCost(cost, owned + expected);
                        expected++;
                    }

                    int actual = AttributeCostFormula.MaxAffordable(cost, owned, gold);
                    Assert.That(System.Math.Abs(actual - expected), Is.LessThanOrEqualTo(1), $"owned={owned} gold={gold}");
                    Assert.That(AttributeCostFormula.TotalCost(cost, owned, actual), Is.LessThanOrEqualTo(gold + GoldTolerance));
                }
            }
        }

        [TestCase(1, 5, 1)]
        [TestCase(10, 5, 5)]       // pediu mais do que dá para pagar: compra o que dá
        [TestCase(10, 30, 10)]
        [TestCase(100, 250, 100)]
        [TestCase(AttributeSpendAmounts.All, 37, 37)] // máximo = tudo o que der
        [TestCase(10, 0, 0)]
        [TestCase(0, 5, 0)]
        [TestCase(-3, 5, 0)]
        [TestCase(5, -2, 0)]
        public void ClampToAffordable_LimitsTheRequest(int requested, int affordable, int expected)
        {
            Assert.That(AttributeCostFormula.ClampToAffordable(requested, affordable), Is.EqualTo(expected));
        }
    }
}
