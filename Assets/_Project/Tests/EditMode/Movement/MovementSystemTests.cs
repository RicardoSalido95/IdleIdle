using System.Numerics;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Movement
{
    public sealed class MovementSystemTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void MoveTowards_MovesAtMostMaxStep()
        {
            Vector2 result = MovementSystem.MoveTowards(Vector2.Zero, new Vector2(10f, 0f), 2f, 1f);
            Assert.That(result.X, Is.EqualTo(2f).Within(Tolerance));
        }

        [Test]
        public void MoveTowards_StopsAtStopDistance_WithoutOvershooting()
        {
            Vector2 result = MovementSystem.MoveTowards(new Vector2(8f, 0f), new Vector2(10f, 0f), 5f, 1f);
            Assert.That(result.X, Is.EqualTo(9f).Within(Tolerance));
        }

        [Test]
        public void MoveTowards_AlreadyInRange_DoesNotMove()
        {
            Vector2 start = new Vector2(9.5f, 0f);
            Vector2 result = MovementSystem.MoveTowards(start, new Vector2(10f, 0f), 5f, 1f);
            Assert.That(result, Is.EqualTo(start));
        }

        [Test]
        public void Tick_HeroAndEnemyWalkTowardEachOther()
        {
            var config = TestConfigs.Game();
            var world = new GameWorld(config, new GameEvents());
            world.Hero.Stats = TestConfigs.HeroStats(); // velocidade 2
            world.Hero.RestoreFullHealth();
            world.Enemies.TryAdd(new EnemyState
            {
                Id = 1,
                Health = 1f,
                Position = new Vector2(10f, 0f),
                Stats = TestConfigs.EnemyStats(), // velocidade 1
            });

            new MovementSystem(world).Tick(1f);

            Assert.That(world.Hero.Position.X, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(world.Hero.PreviousPosition.X, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(world.Enemies[0].Position.X, Is.EqualTo(9f).Within(Tolerance));
        }

        [Test]
        public void Tick_NoEnemies_HeroRunsForward()
        {
            var world = new GameWorld(TestConfigs.Game(), new GameEvents());
            world.Hero.Stats = TestConfigs.HeroStats(); // velocidade 2
            world.Hero.RestoreFullHealth();

            new MovementSystem(world).Tick(1f);

            Assert.That(world.Hero.Position.X, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(world.Hero.Position.Y, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Tick_DeadHero_DoesNotMove()
        {
            var world = new GameWorld(TestConfigs.Game(), new GameEvents());
            world.Hero.Stats = TestConfigs.HeroStats();
            world.Hero.Health = 0f;

            new MovementSystem(world).Tick(1f);

            Assert.That(world.Hero.Position, Is.EqualTo(Vector2.Zero));
        }
    }
}
