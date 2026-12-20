using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    /// <summary>Testes das Almas do Renascer e do bônus permanente.</summary>
    public sealed class PrestigeFormulaTests
    {
        [TestCase(1, 0d)]
        [TestCase(4, 0d)]   // abaixo da fase mínima (5): nada
        [TestCase(5, 2d)]   // na fase mínima: 2 Almas
        [TestCase(10, 8d)]  // dobro da fase, expoente 2: 4× as Almas
        [TestCase(7, 3d)]   // 2 × (7/5)² = 3,92 → piso 3
        public void SoulsForStage_FollowsTheFormula(int highestStage, double expected)
        {
            Assert.That(PrestigeFormula.SoulsForStage(TestConfigs.Prestige(), highestStage), Is.EqualTo(expected));
        }

        [Test]
        public void SoulsForStage_GiantStage_IsFinite()
        {
            double souls = PrestigeFormula.SoulsForStage(TestConfigs.Prestige(), int.MaxValue);
            Assert.That(double.IsFinite(souls) && souls > 0d, Is.True);
        }

        [Test]
        public void SoulMultiplier_AddsBonusPerSoul()
        {
            PrestigeConfig config = TestConfigs.Prestige();

            Assert.That(PrestigeFormula.SoulMultiplier(config, 0d), Is.EqualTo(1d));
            Assert.That(PrestigeFormula.SoulMultiplier(config, 5d), Is.EqualTo(1.5d).Within(1e-9));
            Assert.That(PrestigeFormula.SoulMultiplier(config, -3d), Is.EqualTo(1d), "Almas negativas não tiram poder");
        }

        [Test]
        public void BonusTotal_MultipliesSoulsAndAchievements()
        {
            Assert.That(BonusFormula.Total(1.5d, 0.2d), Is.EqualTo(1.8d).Within(1e-9));
            Assert.That(BonusFormula.Total(1d, -1d), Is.EqualTo(1d), "bônus de conquista negativo é ignorado");
        }

        [Test]
        public void BonusApplyToHero_ChangesOnlyAttack()
        {
            var stats = TestConfigs.HeroStats();

            var result = BonusFormula.ApplyToHero(stats, 2d);

            Assert.That(result.Attack, Is.EqualTo(stats.Attack * 2f));
            Assert.That(result.MaxHealth, Is.EqualTo(stats.MaxHealth));
        }
    }
}
