using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Stats;
using NUnit.Framework;

namespace IdleIdle.Tests.Formulas
{
    /// <summary>Testes do chefe: atributos e recompensa a partir do monstro comum da fase.</summary>
    public sealed class BossFormulaTests
    {
        [Test]
        public void StatsForStage_MultipliesHealthAndAttackOnly()
        {
            EnemyConfig enemy = TestConfigs.Enemy();
            BossConfig boss = TestConfigs.Boss();

            // Fase 2: monstro com 40 de vida e 10 de ataque; chefe 4× a vida e 2× o ataque.
            CombatStats stats = BossFormula.StatsForStage(enemy, boss, 2);

            Assert.That(stats.MaxHealth, Is.EqualTo(160f));
            Assert.That(stats.Attack, Is.EqualTo(20f));
            Assert.That(stats.AttacksPerSecond, Is.EqualTo(enemy.BaseStats.AttacksPerSecond));
        }

        [Test]
        public void Reward_MultipliesNormalReward()
        {
            Assert.That(BossFormula.Reward(5d, TestConfigs.Boss()), Is.EqualTo(50d));
        }

        [Test]
        public void StatsForStage_GiantStage_StaysFinite()
        {
            CombatStats stats = BossFormula.StatsForStage(TestConfigs.Enemy(), TestConfigs.Boss(), int.MaxValue);

            Assert.That(float.IsFinite(stats.MaxHealth), Is.True);
            Assert.That(float.IsFinite(stats.Attack), Is.True);
        }
    }
}
