using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class HeroLevelFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void ExperienceToNextLevel_GrowsByMultiplierEachLevel()
        {
            // Teste usa XP base 10 e crescimento 2.
            var config = TestConfigs.Hero();
            Assert.That(HeroLevelFormula.ExperienceToNextLevel(config, 1), Is.EqualTo(10d).Within(Tolerance));
            Assert.That(HeroLevelFormula.ExperienceToNextLevel(config, 2), Is.EqualTo(20d).Within(Tolerance));
            Assert.That(HeroLevelFormula.ExperienceToNextLevel(config, 5), Is.EqualTo(160d).Within(Tolerance));
        }

        [Test]
        public void ExperienceToNextLevel_LevelBelowOne_UsesBase()
        {
            Assert.That(HeroLevelFormula.ExperienceToNextLevel(TestConfigs.Hero(), 0), Is.EqualTo(10d).Within(Tolerance));
        }

        [Test]
        public void ApplyLevelBonus_AddsSmallPercentPerLevel()
        {
            var config = TestConfigs.Hero();
            var stats = HeroLevelFormula.ApplyLevelBonus(TestConfigs.HeroStats(), config, 4);

            // 3 níveis ganhos × 10% = +30%: ataque 10 × 1,3 = 13; vida 100 × 1,3 = 130.
            Assert.That(stats.Attack, Is.EqualTo(13f).Within(Tolerance));
            Assert.That(stats.MaxHealth, Is.EqualTo(130f).Within(Tolerance));
            Assert.That(stats.Defense, Is.EqualTo(0f).Within(Tolerance)); // o nível não mexe no resto
        }

        [Test]
        public void ApplyLevelBonus_LevelOne_ChangesNothing()
        {
            var stats = HeroLevelFormula.ApplyLevelBonus(TestConfigs.HeroStats(), TestConfigs.Hero(), 1);
            Assert.That(stats.Attack, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(stats.MaxHealth, Is.EqualTo(100f).Within(Tolerance));
        }
    }
}
