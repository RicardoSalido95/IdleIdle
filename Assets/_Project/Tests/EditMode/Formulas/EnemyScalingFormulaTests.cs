using IdleIdle.Core.Formulas;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    public sealed class EnemyScalingFormulaTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void StatsForStage_FirstStage_KeepsBaseStats()
        {
            var config = TestConfigs.Enemy();
            var stats = EnemyScalingFormula.StatsForStage(config, 1);

            Assert.That(stats.MaxHealth, Is.EqualTo(config.BaseStats.MaxHealth).Within(Tolerance));
            Assert.That(stats.Attack, Is.EqualTo(config.BaseStats.Attack).Within(Tolerance));
        }

        [Test]
        public void StatsForStage_GrowsExponentially()
        {
            // Teste usa crescimento 2: fase 3 = base × 2² = base × 4.
            var config = TestConfigs.Enemy();
            var stats = EnemyScalingFormula.StatsForStage(config, 3);

            Assert.That(stats.MaxHealth, Is.EqualTo(config.BaseStats.MaxHealth * 4f).Within(Tolerance));
            Assert.That(stats.Attack, Is.EqualTo(config.BaseStats.Attack * 4f).Within(Tolerance));
            Assert.That(stats.MoveSpeed, Is.EqualTo(config.BaseStats.MoveSpeed).Within(Tolerance));
        }

        [Test]
        public void GoldForStage_GrowsExponentially()
        {
            var config = TestConfigs.Enemy();
            Assert.That(EnemyScalingFormula.GoldForStage(config, 1), Is.EqualTo(5d).Within(Tolerance));
            Assert.That(EnemyScalingFormula.GoldForStage(config, 4), Is.EqualTo(40d).Within(Tolerance));
        }
    }
}
