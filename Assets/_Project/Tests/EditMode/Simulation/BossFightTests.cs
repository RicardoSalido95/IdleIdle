using IdleIdle.Core.Attributes;
using IdleIdle.Core.Config;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Simulation
{
    /// <summary>
    /// Testes de ponta a ponta do chefe de fase: aparece com a meta cumprida, avança a fase ao morrer,
    /// e põe a fase em modo treino quando vence (tempo ou herói caído).
    /// </summary>
    public sealed class BossFightTests
    {
        private const float Tick = 0.05f;
        private const int Seed = 4321;
        private const float MaxSeconds = 120f;

        // Roda até a condição valer (ou o limite de tempo, para o teste nunca travar).
        private static bool RunUntil(GameSimulation simulation, System.Func<bool> condition)
        {
            for (float t = 0f; t < MaxSeconds; t += Tick)
            {
                if (condition())
                {
                    return true;
                }

                simulation.Tick(Tick);
            }

            return condition();
        }

        private static GameSimulation Create(float heroAttack, float heroHealth, BossConfig boss)
        {
            var heroStats = TestConfigs.HeroStats();
            heroStats.Attack = heroAttack;
            heroStats.MaxHealth = heroHealth;
            var hero = TestConfigs.Hero(heroStats);
            // Nível que não sobe: herói mais forte tira a fase do treino sozinho, e estes testes
            // precisam controlar quando isso acontece.
            hero.ExperienceBaseRequired = 1e12d;
            return new GameSimulation(TestConfigs.Game(hero: hero, boss: boss), Seed);
        }

        [Test]
        public void Boss_AppearsAfterGoal_AndKillingItAdvancesTheStage()
        {
            GameSimulation simulation = Create(1000f, 100000f, TestConfigs.Boss());
            int bossesSpawned = 0;
            simulation.Events.EnemySpawned += data => bossesSpawned += data.IsBoss ? 1 : 0;
            int bossDeaths = 0;
            simulation.Events.EnemyDied += data => bossDeaths += data.IsBoss ? 1 : 0;

            Assert.That(RunUntil(simulation, () => simulation.World.Stage.IsBossFight), Is.True, "o chefe deveria aparecer");
            Assert.That(simulation.World.Stage.Number, Is.EqualTo(1));
            Assert.That(bossesSpawned, Is.EqualTo(1));

            Assert.That(RunUntil(simulation, () => simulation.World.Stage.Number == 2), Is.True, "derrotar o chefe avança a fase");
            Assert.That(simulation.World.Lifetime.BossesDefeated, Is.EqualTo(1));
            Assert.That(bossDeaths, Is.EqualTo(1), "a morte do chefe vem marcada no evento");
        }

        [Test]
        public void Boss_TimeRunsOut_StageEntersFarming()
        {
            BossConfig boss = TestConfigs.Boss();
            boss.HealthMultiplier = 100000f; // impossível de derrotar no prazo
            boss.AttackMultiplier = 0f;
            GameSimulation simulation = Create(10f, 100000f, boss);
            int despawned = 0;
            simulation.Events.EnemyDespawned += _ => despawned++;

            Assert.That(RunUntil(simulation, () => simulation.World.Stage.IsBossFight), Is.True);
            Assert.That(RunUntil(simulation, () => simulation.World.Stage.IsFarming), Is.True, "o prazo acaba e entra em treino");

            Assert.That(simulation.World.Stage.Number, Is.EqualTo(1));
            Assert.That(despawned, Is.GreaterThanOrEqualTo(1), "o chefe vai embora");
            for (int i = 0; i < simulation.World.Enemies.Count; i++)
            {
                Assert.That(simulation.World.Enemies[i].IsBoss, Is.False);
            }
        }

        [Test]
        public void Farming_DoesNotCallTheBoss_UntilChallenged()
        {
            BossConfig boss = TestConfigs.Boss();
            boss.HealthMultiplier = 100000f;
            boss.AttackMultiplier = 0f;
            GameSimulation simulation = Create(10f, 100000f, boss);
            RunUntil(simulation, () => simulation.World.Stage.IsFarming);

            for (int i = 0; i < 200; i++)
            {
                simulation.Tick(Tick);
                Assert.That(simulation.World.Stage.IsBossFight, Is.False, "em treino o chefe não volta sozinho");
            }

            Assert.That(simulation.ChallengeBoss(), Is.True);
            Assert.That(RunUntil(simulation, () => simulation.World.Stage.IsBossFight), Is.True, "desafiar chama o chefe");
        }

        [Test]
        public void HeroFallsToBoss_StageEntersFarming()
        {
            BossConfig boss = TestConfigs.Boss();
            boss.AttackMultiplier = 100000f;
            boss.HealthMultiplier = 100000f;
            GameSimulation simulation = Create(10f, 100f, boss);
            int defeats = 0;
            simulation.Events.HeroDefeated += () => defeats++;

            Assert.That(RunUntil(simulation, () => defeats > 0), Is.True);

            Assert.That(simulation.World.Stage.IsFarming, Is.True);
            Assert.That(simulation.World.Stage.Number, Is.EqualTo(1));
            Assert.That(simulation.World.Hero.IsAlive, Is.True);
        }

        [Test]
        public void HeroGetsStronger_RetriesTheBossAutomatically()
        {
            BossConfig boss = TestConfigs.Boss();
            boss.HealthMultiplier = 100000f;
            boss.AttackMultiplier = 0f;
            GameSimulation simulation = Create(10f, 100000f, boss);
            RunUntil(simulation, () => simulation.World.Stage.IsFarming);
            simulation.Restore(new GameSnapshot(simulation.World.Hero.Level, 1, 1000d, null, 0d, 1, true));
            Assert.That(simulation.World.Stage.IsFarming, Is.True, "o save mantém o treino");

            simulation.TryBuyAttributePoints(HeroAttribute.Strength, 1);

            Assert.That(simulation.World.Stage.IsFarming, Is.False, "comprar um ponto tenta o chefe de novo");
        }

        [Test]
        public void HeroFallsToNormalMonsters_StaysOnStageWithKillsReset()
        {
            var deadlyEnemy = TestConfigs.EnemyStats();
            deadlyEnemy.Attack = 1000f;
            deadlyEnemy.MaxHealth = 100000f;
            var simulation = new GameSimulation(TestConfigs.Game(enemy: TestConfigs.Enemy(deadlyEnemy)), Seed);
            simulation.Restore(new GameSnapshot(1, 3, 0d));
            int defeats = 0;
            simulation.Events.HeroDefeated += () => defeats++;

            Assert.That(RunUntil(simulation, () => defeats > 0), Is.True);

            Assert.That(simulation.World.Stage.Number, Is.EqualTo(3), "a fase continua a mesma");
            Assert.That(simulation.World.Stage.KillsInStage, Is.EqualTo(0));
            Assert.That(simulation.World.Stage.IsFarming, Is.False, "treino é só quando o chefe vence");
        }
    }
}
