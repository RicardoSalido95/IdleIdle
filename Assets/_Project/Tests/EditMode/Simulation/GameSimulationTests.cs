using IdleIdle.Core.Offline;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Simulation
{
    /// <summary>
    /// Testes de ponta a ponta do Core: a simulação inteira rodando por alguns segundos.
    /// </summary>
    public sealed class GameSimulationTests
    {
        private const float Tick = 0.05f;
        private const int Seed = 12345;

        private static void Run(GameSimulation simulation, float seconds)
        {
            int ticks = (int)(seconds / Tick);
            for (int i = 0; i < ticks; i++)
            {
                simulation.Tick(Tick);
            }
        }

        [Test]
        public void NewGame_StartsAtLevelOneStageOneWithFullHealth()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);

            Assert.That(simulation.World.Hero.Level, Is.EqualTo(1));
            Assert.That(simulation.World.Stage.Number, Is.EqualTo(1));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(0d));
            Assert.That(simulation.World.Hero.Health, Is.EqualTo(100f));
        }

        // Herói que mata qualquer inimigo de teste com um golpe e aguenta muito dano:
        // deixa os testes de progressão independentes de detalhes do balanceamento.
        private static GameSimulation CreateWithStrongHero()
        {
            var heroStats = TestConfigs.HeroStats();
            heroStats.Attack = 1000f;
            heroStats.MaxHealth = 100000f;
            return new GameSimulation(TestConfigs.Game(hero: TestConfigs.Hero(heroStats)), Seed);
        }

        [Test]
        public void Running_HeroKillsEnemiesAndEarnsGold()
        {
            var simulation = CreateWithStrongHero();
            int deaths = 0;
            simulation.Events.EnemyDied += _ => deaths++;

            Run(simulation, 20f);

            Assert.That(deaths, Is.GreaterThan(0));
            Assert.That(simulation.World.Wallet.Gold, Is.GreaterThan(0d));
        }

        [Test]
        public void Running_AdvancesStageAfterEnoughKills()
        {
            var simulation = CreateWithStrongHero();
            int lastStage = 1;
            simulation.Events.StageChanged += stage => lastStage = stage;

            Run(simulation, 30f);

            Assert.That(simulation.World.Stage.Number, Is.GreaterThan(1));
            Assert.That(lastStage, Is.EqualTo(simulation.World.Stage.Number));
        }

        [Test]
        public void HeroDefeat_RestartsStageWithFullHealth()
        {
            var deadlyEnemy = TestConfigs.EnemyStats();
            deadlyEnemy.Attack = 1000f;
            deadlyEnemy.MaxHealth = 100000f;
            var config = TestConfigs.Game(enemy: TestConfigs.Enemy(deadlyEnemy));
            var simulation = new GameSimulation(config, Seed);
            int defeats = 0;
            simulation.Events.HeroDefeated += () => defeats++;

            Run(simulation, 10f);

            Assert.That(defeats, Is.GreaterThan(0));
            Assert.That(simulation.World.Stage.Number, Is.EqualTo(1));
            Assert.That(simulation.World.Hero.IsAlive, Is.True);
        }

        [Test]
        public void Kills_GiveExperience_AndLevelRisesWithoutGold()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);

            // XP 4 por inimigo da fase 1 e 10 para o nível 2: o 3º abate sobe o nível.
            Run(simulation, 30f);

            Assert.That(simulation.World.Hero.Level, Is.GreaterThan(1));
            Assert.That(simulation.World.Wallet.Gold, Is.GreaterThan(0d)); // o ouro fica todo para os atributos
        }

        [Test]
        public void SnapshotAndRestore_RoundTrip()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(heroLevel: 7, stage: 4, gold: 123d));

            GameSnapshot snapshot = simulation.CreateSnapshot();

            Assert.That(snapshot.HeroLevel, Is.EqualTo(7));
            Assert.That(snapshot.Stage, Is.EqualTo(4));
            Assert.That(snapshot.Gold, Is.EqualTo(123d));
            Assert.That(simulation.World.Hero.Health, Is.EqualTo(simulation.World.Hero.Stats.MaxHealth));
        }

        [Test]
        public void Restore_InvalidValues_AreClampedToMinimum()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(heroLevel: 0, stage: -3, gold: -50d));

            Assert.That(simulation.World.Hero.Level, Is.EqualTo(1));
            Assert.That(simulation.World.Stage.Number, Is.EqualTo(1));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(0d));
        }

        [Test]
        public void Running_WithArrows_HeroRunsShootsAndKills()
        {
            var heroStats = TestConfigs.HeroStats();
            heroStats.Attack = 1000f;
            heroStats.MaxHealth = 100000f;
            heroStats.AttackRange = 4f; // arqueiro: atira de longe
            var hero = TestConfigs.Hero(heroStats);
            hero.ProjectileSpeed = 15f;
            var stage = TestConfigs.Stage();
            stage.SpawnDistance = 8f;
            var simulation = new GameSimulation(TestConfigs.Game(hero: hero, stage: stage), Seed);
            int arrows = 0;
            int deaths = 0;
            simulation.Events.ProjectileFired += _ => arrows++;
            simulation.Events.EnemyDied += _ => deaths++;

            Run(simulation, 20f);

            Assert.That(simulation.World.Hero.Position.X, Is.GreaterThan(0f), "o herói avança para a direita");
            Assert.That(arrows, Is.GreaterThan(0));
            Assert.That(deaths, Is.GreaterThan(0));
        }

        [Test]
        public void ApplyOfflineProgress_CreditsGold()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);

            OfflineReport report = simulation.ApplyOfflineProgress(600d);

            Assert.That(report.Gold, Is.GreaterThan(0d));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(report.Gold));
        }

        [Test]
        public void ApplyOfflineProgress_GivesExperienceAndCountsKills()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);

            // 600 s × 10 de dano/s ÷ 20 de vida = 300 abates; XP 4 × 300 × 0,5 = 600.
            OfflineReport report = simulation.ApplyOfflineProgress(600d);

            Assert.That(report.Kills, Is.EqualTo(300d));
            Assert.That(report.Experience, Is.EqualTo(600d));
            Assert.That(report.LevelsGained, Is.GreaterThan(0));
            Assert.That(simulation.World.Hero.Level, Is.EqualTo(1 + report.LevelsGained));
            Assert.That(simulation.World.Lifetime.MonstersDefeated, Is.EqualTo(300d));
        }

        [Test]
        public void ApplyOfflineProgress_LongAbsence_IsCappedAndReportsIt()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);

            // Limite de teste: 1 hora.
            OfflineReport report = simulation.ApplyOfflineProgress(5d * 3600d);

            Assert.That(report.EffectiveSeconds, Is.EqualTo(3600d));
            Assert.That(report.WasCapped, Is.True);
        }

        [Test]
        public void ApplyOfflineProgress_NegativeTime_CreditsNothing()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            OfflineReport report = simulation.ApplyOfflineProgress(-600d);

            Assert.That(report.Gold, Is.EqualTo(0d));
            Assert.That(report.HasRewards, Is.False);
        }
    }
}
