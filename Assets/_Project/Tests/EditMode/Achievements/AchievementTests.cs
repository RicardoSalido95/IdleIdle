using System.Collections.Generic;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Achievements
{
    /// <summary>Testes das conquistas: desbloqueio, bônus permanente e save.</summary>
    public sealed class AchievementTests
    {
        private const int Seed = 99;
        private const int FirstKill = 0;
        private const int FirstBoss = 1;
        private const int StageThree = 2;
        private const int LevelTwo = 3;
        private const int FirstRebirth = 4;

        private static GameSimulation Create()
        {
            var heroStats = TestConfigs.HeroStats();
            heroStats.Attack = 1000f;
            heroStats.MaxHealth = 100000f;
            return new GameSimulation(TestConfigs.Game(hero: TestConfigs.Hero(heroStats), achievements: TestConfigs.Achievements()), Seed);
        }

        [Test]
        public void FirstKill_UnlocksAchievement_AndRaisesAttack()
        {
            GameSimulation simulation = Create();
            var unlocked = new List<int>();
            simulation.Events.AchievementUnlocked += unlocked.Add;
            float attackBefore = simulation.World.Hero.Stats.Attack;

            for (int i = 0; i < 400 && simulation.World.Lifetime.MonstersDefeated < 1d; i++)
            {
                simulation.Tick(0.05f);
            }

            Assert.That(unlocked, Does.Contain(FirstKill));
            Assert.That(simulation.World.Achievements.IsUnlocked(FirstKill), Is.True);
            Assert.That(simulation.World.Hero.Stats.Attack, Is.GreaterThan(attackBefore));
        }

        [Test]
        public void Playing_UnlocksBossAndStageAchievements()
        {
            GameSimulation simulation = Create();

            for (int i = 0; i < 4000 && simulation.World.Stage.Number < 3; i++)
            {
                simulation.Tick(0.05f);
            }

            Assert.That(simulation.World.Achievements.IsUnlocked(FirstBoss), Is.True);
            Assert.That(simulation.World.Achievements.IsUnlocked(StageThree), Is.True);
        }

        [Test]
        public void Rebirth_UnlocksRebirthAchievement()
        {
            GameSimulation simulation = Create();
            simulation.Restore(new GameSnapshot(1, 5, 0d));

            simulation.TryRebirth();

            Assert.That(simulation.World.Achievements.IsUnlocked(FirstRebirth), Is.True);
        }

        [Test]
        public void Restore_OldSaveWithProgress_UnlocksWhatWasAlreadyReached()
        {
            GameSimulation simulation = Create();

            // Save antigo (sem conquistas) já na fase 3 e nível 2.
            simulation.Restore(new GameSnapshot(2, 3, 0d));

            Assert.That(simulation.World.Achievements.IsUnlocked(StageThree), Is.True);
            Assert.That(simulation.World.Achievements.IsUnlocked(LevelTwo), Is.True);
            Assert.That(simulation.World.Achievements.IsUnlocked(FirstBoss), Is.False);
        }

        [Test]
        public void SnapshotAndRestore_KeepAchievementsAndBonus()
        {
            GameSimulation simulation = Create();
            simulation.Restore(new GameSnapshot(1, 1, 0d, achievements: new[] { true, true }));

            // +10% e +20%: bônus 0,3 → ataque 1000 × 1,3.
            Assert.That(simulation.World.Achievements.TotalBonus, Is.EqualTo(0.3d).Within(1e-9));
            Assert.That(simulation.World.Hero.Stats.Attack, Is.EqualTo(1300f).Within(0.01f));
            Assert.That(simulation.CreateSnapshot().Achievements, Is.EqualTo(new[] { true, true, false, false, false }));
        }
    }
}
