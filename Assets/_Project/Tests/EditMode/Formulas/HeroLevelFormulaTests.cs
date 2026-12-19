using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class HeroLevelFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void LevelUpCost_GrowsByMultiplierEachLevel()
        {
            // Teste usa custo base 10 e crescimento 2.
            var config = TestConfigs.Hero();
            Assert.That(HeroLevelFormula.LevelUpCost(config, 1), Is.EqualTo(10d).Within(Tolerance));
            Assert.That(HeroLevelFormula.LevelUpCost(config, 2), Is.EqualTo(20d).Within(Tolerance));
            Assert.That(HeroLevelFormula.LevelUpCost(config, 5), Is.EqualTo(160d).Within(Tolerance));
        }

        [Test]
        public void StatsForLevel_AddsLinearBonus()
        {
            var config = TestConfigs.Hero();
            var stats = HeroLevelFormula.StatsForLevel(config, 4);

            // 3 níveis ganhos: ataque 10 + 2×3 = 16; vida 100 + 10×3 = 130.
            Assert.That(stats.Attack, Is.EqualTo(16f).Within(Tolerance));
            Assert.That(stats.MaxHealth, Is.EqualTo(130f).Within(Tolerance));
        }
    }
}
