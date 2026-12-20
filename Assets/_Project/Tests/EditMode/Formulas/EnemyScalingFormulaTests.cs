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

        // Fraqueza 0,4 até a fase 8: 0,6 na fase 1, sobe em linha reta (1/7 de 0,4 por fase) até 1.
        [TestCase(1, 0.6f)]
        [TestCase(4, 0.77143f)]
        [TestCase(7, 0.94286f)]
        [TestCase(8, 1f)]
        [TestCase(20, 1f)]
        [TestCase(0, 0.6f)]
        public void EarlyStageFactor_GoesFromWeakToNormal(int stage, float expected)
        {
            Assert.That(EnemyScalingFormula.EarlyStageFactor(stage, 8, 0.4f), Is.EqualTo(expected).Within(Tolerance));
        }

        [TestCase(1, 0f)]
        [TestCase(0, 0.4f)]
        [TestCase(1, 0.4f)]
        public void EarlyStageFactor_TurnedOff_IsOne(int endStage, float weakness)
        {
            Assert.That(EnemyScalingFormula.EarlyStageFactor(1, endStage, weakness), Is.EqualTo(1f));
            Assert.That(EnemyScalingFormula.EarlyStageFactor(1, 8, float.NaN), Is.EqualTo(1f));
        }

        [Test]
        public void StatsForStage_EarlyStages_WeakensHealthAndAttackOnly()
        {
            var config = TestConfigs.Enemy();
            config.EarlyStagesEnd = 8;
            config.EarlyStageWeakness = 0.4f;

            var stats = EnemyScalingFormula.StatsForStage(config, 1);

            Assert.That(stats.MaxHealth, Is.EqualTo(config.BaseStats.MaxHealth * 0.6f).Within(Tolerance));
            Assert.That(stats.Attack, Is.EqualTo(config.BaseStats.Attack * 0.6f).Within(Tolerance));
            Assert.That(stats.MoveSpeed, Is.EqualTo(config.BaseStats.MoveSpeed).Within(Tolerance));
            Assert.That(EnemyScalingFormula.GoldForStage(config, 1), Is.EqualTo(5d).Within(Tolerance), "ouro não muda");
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
