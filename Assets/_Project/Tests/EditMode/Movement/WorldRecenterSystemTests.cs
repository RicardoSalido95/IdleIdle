using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Movement
{
    public sealed class WorldRecenterSystemTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Tick_HeroNearOrigin_DoesNothing()
        {
            var events = new GameEvents();
            var world = new GameWorld(TestConfigs.Game(), events);
            world.Hero.Position = new Vector2(10f, 0f);
            bool raised = false;
            events.WorldRecentered += _ => raised = true;

            new WorldRecenterSystem(world, events).Tick();

            Assert.That(world.Hero.Position.X, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(raised, Is.False);
        }

        [Test]
        public void Tick_HeroFarAway_ShiftsEveryoneKeepingDistances()
        {
            var events = new GameEvents();
            var world = new GameWorld(TestConfigs.Game(), events);
            float far = WorldRecenterSystem.RecenterDistance + 5f;
            world.Hero.Position = new Vector2(far, 0f);
            world.Hero.PreviousPosition = new Vector2(far - 1f, 0f);
            world.Enemies.TryAdd(new EnemyState { Id = 1, Health = 1f, Position = new Vector2(far + 3f, 0f), PreviousPosition = new Vector2(far + 3.5f, 0f) });
            world.Projectiles.TryAdd(new ProjectileState { Id = 1, StartPosition = new Vector2(far, 0f), Position = new Vector2(far + 1f, 0f), TargetPosition = new Vector2(far + 3f, 0f) });
            float shift = 0f;
            events.WorldRecentered += value => shift = value;

            new WorldRecenterSystem(world, events).Tick();

            Assert.That(shift, Is.EqualTo(-far).Within(Tolerance));
            Assert.That(world.Hero.Position.X, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(world.Hero.PreviousPosition.X, Is.EqualTo(-1f).Within(Tolerance));
            Assert.That(world.Enemies[0].Position.X, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(world.Enemies[0].PreviousPosition.X, Is.EqualTo(3.5f).Within(Tolerance));
            Assert.That(world.Projectiles[0].Position.X, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(world.Projectiles[0].StartPosition.X, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(world.Projectiles[0].TargetPosition.X, Is.EqualTo(3f).Within(Tolerance));
        }
    }
}
