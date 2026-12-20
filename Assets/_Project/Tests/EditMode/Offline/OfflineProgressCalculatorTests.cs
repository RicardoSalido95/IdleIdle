using IdleIdle.Core.Config;
using IdleIdle.Core.Offline;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Offline
{
    public sealed class OfflineProgressCalculatorTests
    {
        private const double ElapsedSeconds = 600d;
        private const double Tolerance = 0.0001d;

        // Um tipo só, com 2× a vida e 3× a recompensa do monstro comum.
        private static EnemyVarietyConfig ToughKind() => new EnemyVarietyConfig
        {
            Kinds = new[] { new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1, HealthMultiplier = 2f, RewardMultiplier = 3d } },
        };

        [Test]
        public void Calculate_WithEnemyKinds_UsesTheAverageMonster()
        {
            var plain = new GameSimulation(TestConfigs.Game(), 1u);
            var varied = new GameSimulation(TestConfigs.Game(enemyVariety: ToughKind()), 1u);

            OfflineProgressCalculator.Estimate basic = OfflineProgressCalculator.Calculate(plain.Config, plain.World, ElapsedSeconds);
            OfflineProgressCalculator.Estimate tough = OfflineProgressCalculator.Calculate(varied.Config, varied.World, ElapsedSeconds);

            Assert.That(basic.Kills, Is.GreaterThan(1d));
            // Vida dobrada: metade dos abates (o piso pode tirar um); cada um vale 3×.
            Assert.That(tough.Kills, Is.InRange(System.Math.Floor(basic.Kills / 2d) - 1d, basic.Kills / 2d));
            Assert.That(tough.Gold / tough.Kills, Is.EqualTo(3d * basic.Gold / basic.Kills).Within(Tolerance));
        }

        [Test]
        public void Calculate_WithoutEnemyKinds_IsUnchanged()
        {
            var a = new GameSimulation(TestConfigs.Game(), 1u);
            var b = new GameSimulation(TestConfigs.Game(enemyVariety: new EnemyVarietyConfig()), 1u);

            double goldA = OfflineProgressCalculator.CalculateGold(a.Config, a.World, ElapsedSeconds);
            double goldB = OfflineProgressCalculator.CalculateGold(b.Config, b.World, ElapsedSeconds);

            Assert.That(goldB, Is.EqualTo(goldA));
        }
    }
}
