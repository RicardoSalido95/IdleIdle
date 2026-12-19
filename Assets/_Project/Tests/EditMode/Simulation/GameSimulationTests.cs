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
        public void TryLevelUpHero_SpendsGoldAndImprovesStats()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(heroLevel: 1, stage: 1, gold: 25d));
            float attackBefore = simulation.World.Hero.Stats.Attack;

            Assert.That(simulation.TryLevelUpHero(), Is.True);           // custa 10
            Assert.That(simulation.World.Hero.Level, Is.EqualTo(2));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(15d));
            Assert.That(simulation.World.Hero.Stats.Attack, Is.GreaterThan(attackBefore));

            Assert.That(simulation.TryLevelUpHero(), Is.False);          // custa 20, só tem 15
            Assert.That(simulation.World.Hero.Level, Is.EqualTo(2));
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

            double gold = simulation.ApplyOfflineProgress(600d);

            Assert.That(gold, Is.GreaterThan(0d));
            Assert.That(simulation.World.Wallet.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void ApplyOfflineProgress_NegativeTime_CreditsNothing()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            Assert.That(simulation.ApplyOfflineProgress(-600d), Is.EqualTo(0d));
        }
    }
}
