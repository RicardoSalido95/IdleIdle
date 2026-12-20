using System.Numerics;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Enemies
{
    public sealed class EnemySpawnSystemTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Tick_SpawnsAheadOfHeroOnTheGroundLine()
        {
            var stage = TestConfigs.Stage();
            stage.SpawnDistance = 4f;
            stage.SpawnSpread = 2f;
            var config = TestConfigs.Game(stage: stage);
            var events = new GameEvents();
            var world = new GameWorld(config, events);
            world.Hero.Position = new Vector2(10f, 0f);
            int spawned = 0;
            events.EnemySpawned += _ => spawned++;

            new EnemySpawnSystem(config, world, events, new DeterministicRandom(7)).Tick(0.1f);

            Assert.That(spawned, Is.EqualTo(1));
            Vector2 position = world.Enemies[0].Position;
            Assert.That(position.X, Is.InRange(14f, 16f));
            Assert.That(position.Y, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Tick_KindIsWithinConfiguredRange()
        {
            var enemy = TestConfigs.Enemy();
            enemy.KindCount = 3;
            var stage = TestConfigs.Stage(maxAlive: 50);
            var config = TestConfigs.Game(enemy: enemy, stage: stage);
            var events = new GameEvents();
            var world = new GameWorld(config, events);
            var spawner = new EnemySpawnSystem(config, world, events, new DeterministicRandom(3));
            var seen = new bool[3];

            for (int i = 0; i < 50; i++)
            {
                spawner.Tick(stage.SpawnIntervalSeconds);
            }

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                int kind = world.Enemies[i].Kind;
                Assert.That(kind, Is.InRange(0, 2));
                seen[kind] = true;
            }

            Assert.That(seen, Is.All.True, "com 50 sorteios, todos os 3 tipos devem aparecer");
        }

        // Só o tanque (índice 1) pode aparecer: 3× a vida, 2× o ataque, metade da velocidade, 2× a recompensa.
        private static EnemyVarietyConfig OnlyTank() => new EnemyVarietyConfig
        {
            Kinds = new[]
            {
                new EnemyKindConfig { SpawnWeight = 0f, FirstStage = 1 },
                new EnemyKindConfig
                {
                    SpawnWeight = 1f, FirstStage = 1, HealthMultiplier = 3f, AttackMultiplier = 2f,
                    MoveSpeedMultiplier = 0.5f, RewardMultiplier = 2d,
                },
            },
        };

        [Test]
        public void Tick_WithEnemyKinds_AppliesTheKindToStatsAndReward()
        {
            var config = TestConfigs.Game(enemyVariety: OnlyTank());
            var events = new GameEvents();
            var world = new GameWorld(config, events);

            new EnemySpawnSystem(config, world, events, new DeterministicRandom(5)).Tick(0.1f);

            EnemyState enemy = world.Enemies[0];
            Assert.That(enemy.Kind, Is.EqualTo((int)EnemyKind.Tank));
            Assert.That(enemy.Stats.MaxHealth, Is.EqualTo(60f).Within(Tolerance));
            Assert.That(enemy.Health, Is.EqualTo(60f).Within(Tolerance));
            Assert.That(enemy.Stats.Attack, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(enemy.Stats.MoveSpeed, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(enemy.GoldReward, Is.EqualTo(10d).Within(Tolerance));
            Assert.That(enemy.ExperienceReward, Is.EqualTo(8d).Within(Tolerance));
            Assert.That(enemy.IsRanged, Is.False);
        }

        [Test]
        public void Tick_RangedKind_CopiesProjectileSpeedAndRange()
        {
            var variety = new EnemyVarietyConfig
            {
                Kinds = new[] { new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1, AttackRange = 4f, ProjectileSpeed = 8f } },
            };
            var config = TestConfigs.Game(enemyVariety: variety);
            var events = new GameEvents();
            var world = new GameWorld(config, events);

            new EnemySpawnSystem(config, world, events, new DeterministicRandom(5)).Tick(0.1f);

            Assert.That(world.Enemies[0].IsRanged, Is.True);
            Assert.That(world.Enemies[0].ProjectileSpeed, Is.EqualTo(8f).Within(Tolerance));
            Assert.That(world.Enemies[0].Stats.AttackRange, Is.EqualTo(4f).Within(Tolerance));
        }

        [Test]
        public void Tick_Boss_KeepsBossStrengthAndIsNeverRanged()
        {
            // Atirador com peso enorme: o chefe ainda assim sai de perto (comum) e com a força de chefe.
            var variety = new EnemyVarietyConfig
            {
                Kinds = new[]
                {
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1, HealthMultiplier = 3f },
                    new EnemyKindConfig { SpawnWeight = 1000f, FirstStage = 1, ProjectileSpeed = 8f, AttackRange = 4f },
                },
            };
            var stage = TestConfigs.Stage(killsToAdvance: 1);
            var config = TestConfigs.Game(stage: stage, enemyVariety: variety);
            var events = new GameEvents();
            var world = new GameWorld(config, events);
            world.Stage.RegisterKill(stage.KillsToAdvance);

            new EnemySpawnSystem(config, world, events, new DeterministicRandom(5)).Tick(0.1f);

            EnemyState boss = world.Enemies[0];
            Assert.That(boss.IsBoss, Is.True);
            Assert.That(boss.Kind, Is.EqualTo(0));
            Assert.That(boss.IsRanged, Is.False);
            // Vida de chefe (4× o monstro de 20), sem o multiplicador do tipo.
            Assert.That(boss.Stats.MaxHealth, Is.EqualTo(80f).Within(Tolerance));
        }

        [Test]
        public void Tick_KindNotYetAvailable_DoesNotSpawn()
        {
            var variety = new EnemyVarietyConfig
            {
                Kinds = new[]
                {
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1 },
                    new EnemyKindConfig { SpawnWeight = 1000f, FirstStage = 2 },
                },
            };
            var stage = TestConfigs.Stage(maxAlive: 20);
            var config = TestConfigs.Game(stage: stage, enemyVariety: variety);
            var events = new GameEvents();
            var world = new GameWorld(config, events);
            var spawner = new EnemySpawnSystem(config, world, events, new DeterministicRandom(9));

            for (int i = 0; i < 20; i++)
            {
                spawner.Tick(stage.SpawnIntervalSeconds);
            }

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                Assert.That(world.Enemies[i].Kind, Is.EqualTo(0), "o tipo 1 só aparece a partir da fase 2");
            }
        }
    }
}
