using System.Numerics;
using IdleIdle.Core.Common;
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
    }
}
