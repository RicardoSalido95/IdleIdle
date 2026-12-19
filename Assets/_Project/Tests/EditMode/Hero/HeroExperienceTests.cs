using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Hero
{
    /// <summary>XP e subida de nível do herói.</summary>
    public sealed class HeroExperienceTests
    {
        private const double XpTolerance = 1e-6;
        private const uint Seed = 1;

        private static GameSimulation NewGame(int level = 1, double experience = 0d)
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(level, 1, 0d, null, experience));
            return simulation;
        }

        [Test]
        public void AddExperience_BelowRequired_FillsBar()
        {
            var simulation = NewGame(); // nível 1 pede 10 XP
            int changes = 0;
            simulation.Events.ExperienceChanged += () => changes++;

            Assert.That(simulation.HeroProgression.AddExperience(4d), Is.EqualTo(0));

            Assert.That(simulation.World.Hero.Level, Is.EqualTo(1));
            Assert.That(simulation.World.Hero.Experience, Is.EqualTo(4d).Within(XpTolerance));
            Assert.That(simulation.HeroProgression.ExperienceFraction, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void AddExperience_ReachingRequired_LevelsUpAndKeepsLeftover()
        {
            var simulation = NewGame();
            int levelEvents = 0;
            simulation.Events.HeroLevelChanged += _ => levelEvents++;

            Assert.That(simulation.HeroProgression.AddExperience(13d), Is.EqualTo(1));

            Assert.That(simulation.World.Hero.Level, Is.EqualTo(2));
            Assert.That(simulation.World.Hero.Experience, Is.EqualTo(3d).Within(XpTolerance)); // sobra 3 de 13
            Assert.That(simulation.HeroProgression.ExperienceToNextLevel, Is.EqualTo(20d).Within(XpTolerance));
            Assert.That(levelEvents, Is.EqualTo(1));
        }

        [Test]
        public void AddExperience_Large_LevelsUpSeveralTimes()
        {
            var simulation = NewGame();

            // 10 (1→2) + 20 (2→3) + 40 (3→4) = 70; sobram 5.
            Assert.That(simulation.HeroProgression.AddExperience(75d), Is.EqualTo(3));

            Assert.That(simulation.World.Hero.Level, Is.EqualTo(4));
            Assert.That(simulation.World.Hero.Experience, Is.EqualTo(5d).Within(XpTolerance));
        }

        [Test]
        public void LevelUp_RaisesAttackAndHealsTheGain()
        {
            var simulation = NewGame();
            var hero = simulation.World.Hero;
            hero.Health = 50f;

            simulation.HeroProgression.AddExperience(10d);

            // Nível 2 = +10%: ataque 10 → 11; vida máx. 100 → 110, e a vida atual ganha os mesmos 10.
            Assert.That(hero.Stats.Attack, Is.EqualTo(11f).Within(0.0001f));
            Assert.That(hero.Stats.MaxHealth, Is.EqualTo(110f).Within(0.0001f));
            Assert.That(hero.Health, Is.EqualTo(60f).Within(0.0001f));
        }

        [TestCase(0d)]
        [TestCase(-5d)]
        [TestCase(double.NaN)]
        public void AddExperience_ZeroNegativeOrNaN_IsIgnored(double amount)
        {
            var simulation = NewGame();

            Assert.That(simulation.HeroProgression.AddExperience(amount), Is.EqualTo(0));
            Assert.That(simulation.World.Hero.Experience, Is.EqualTo(0d));
        }

        [Test]
        public void KillingAnEnemy_GivesExperienceAndReportsItInTheEvent()
        {
            var simulation = NewGame();
            double reported = 0d;
            simulation.Events.EnemyDied += data => reported = data.ExperienceReward;

            // Herói forte o bastante para matar o primeiro inimigo da fase 1 (XP 4).
            for (int i = 0; i < 400 && reported == 0d; i++)
            {
                simulation.Tick(0.05f);
            }

            Assert.That(reported, Is.EqualTo(4d).Within(XpTolerance));
            Assert.That(simulation.World.Hero.Experience, Is.GreaterThanOrEqualTo(4d - XpTolerance));
        }

        [Test]
        public void Restore_KeepsExperienceAndSnapshotReturnsIt()
        {
            var simulation = NewGame(level: 3, experience: 12.5d);

            Assert.That(simulation.World.Hero.Experience, Is.EqualTo(12.5d).Within(XpTolerance));
            Assert.That(simulation.CreateSnapshot().Experience, Is.EqualTo(12.5d).Within(XpTolerance));
        }

        [Test]
        public void Restore_NegativeExperience_BecomesZero()
        {
            var simulation = NewGame(level: 2, experience: -3d);

            Assert.That(simulation.World.Hero.Experience, Is.EqualTo(0d));
        }
    }
}
