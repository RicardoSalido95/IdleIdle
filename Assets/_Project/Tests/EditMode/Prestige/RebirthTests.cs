using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Prestige
{
    /// <summary>Testes do Renascer: quando pode, o que zera, o que fica e o bônus das Almas.</summary>
    public sealed class RebirthTests
    {
        private const int Seed = 777;

        [Test]
        public void BeforeUnlockStage_CannotRebirth()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(10, 4, 500d));

            Assert.That(simulation.CanRebirth, Is.False);
            Assert.That(simulation.TryRebirth(), Is.False);
            Assert.That(simulation.World.Stage.Number, Is.EqualTo(4), "nada muda");
        }

        [Test]
        public void Rebirth_ResetsTheRun_AndKeepsSoulsAndRecords()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(8, 10, 500d, new[] { 3, 2, 1, 0 }, 5d, 10));
            int reborn = 0;
            simulation.Events.Reborn += () => reborn++;

            // Fase 10 com mínimo 5 e 2 Almas lá: 2 × (10/5)² = 8 Almas.
            Assert.That(simulation.SoulsForRebirth, Is.EqualTo(8d));
            Assert.That(simulation.TryRebirth(), Is.True);

            GameWorld world = simulation.World;
            Assert.That(world.Prestige.Souls, Is.EqualTo(8d));
            Assert.That(world.Prestige.Rebirths, Is.EqualTo(1));
            Assert.That(world.Stage.Number, Is.EqualTo(1));
            Assert.That(world.Stage.HighestStage, Is.EqualTo(1));
            Assert.That(world.Hero.Level, Is.EqualTo(1));
            Assert.That(world.Hero.Experience, Is.EqualTo(0d));
            Assert.That(world.Wallet.Gold, Is.EqualTo(0d));
            Assert.That(world.Hero.Attributes.TotalSpent, Is.EqualTo(0));
            Assert.That(world.Lifetime.HighestStage, Is.EqualTo(10), "o recorde da conta fica");
            Assert.That(world.Lifetime.HighestLevel, Is.EqualTo(8));
            Assert.That(reborn, Is.EqualTo(1));
            Assert.That(simulation.CanRebirth, Is.False, "jornada nova ainda não rende Almas");
        }

        [Test]
        public void Souls_BoostHeroAttackAndMonsterGold()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(1, 10, 0d, null, 0d, 10));
            double goldReward = 0d;
            simulation.Events.EnemySpawned += _ => goldReward = simulation.World.Enemies[0].GoldReward;

            simulation.TryRebirth();

            // 8 Almas × 10% = ×1,8 no ataque (10 → 18) e no ouro da fase 1 (5 → 9).
            Assert.That(simulation.World.BonusMultiplier, Is.EqualTo(1.8d).Within(1e-9));
            Assert.That(simulation.World.Hero.Stats.Attack, Is.EqualTo(18f).Within(1e-4));
            for (int i = 0; i < 40 && goldReward == 0d; i++)
            {
                simulation.Tick(0.05f);
            }

            Assert.That(goldReward, Is.EqualTo(9d).Within(1e-9));
        }

        [Test]
        public void SnapshotAndRestore_KeepSouls()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(1, 10, 0d, null, 0d, 10));
            simulation.TryRebirth();

            var loaded = new GameSimulation(TestConfigs.Game(), Seed);
            loaded.Restore(simulation.CreateSnapshot());

            Assert.That(loaded.World.Prestige.Souls, Is.EqualTo(8d));
            Assert.That(loaded.World.Prestige.Rebirths, Is.EqualTo(1));
            Assert.That(loaded.World.Hero.Stats.Attack, Is.EqualTo(18f).Within(1e-4));
        }
    }
}
