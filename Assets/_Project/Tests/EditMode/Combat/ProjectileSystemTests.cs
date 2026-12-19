using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Combat
{
    public sealed class ProjectileSystemTests
    {
        private const float Tolerance = 0.0001f;
        private const float ArrowSpeed = 10f;

        private GameEvents _events;
        private GameWorld _world;
        private ProjectileSystem _projectiles;

        [SetUp]
        public void SetUp()
        {
            _events = new GameEvents();
            _world = new GameWorld(TestConfigs.Game(), _events);
            _world.Hero.Stats = TestConfigs.HeroStats(); // ataque 10, 1 ataque/s, sem crítico
            _world.Hero.RestoreFullHealth();
            _projectiles = new ProjectileSystem(_world, _events);
        }

        private void AddEnemy(float x, float health)
        {
            _world.Enemies.TryAdd(new EnemyState
            {
                Id = _world.Enemies.Count + 1,
                Position = new Vector2(x, 0f),
                Health = health,
                Stats = TestConfigs.EnemyStats(),
                AttackCooldown = 99f,
            });
        }

        [Test]
        public void Fire_ReservesDamage_ButHitsOnlyOnArrival()
        {
            AddEnemy(5f, 100f);
            int hits = 0;
            _events.EnemyHit += _ => hits++;

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            Assert.That(_world.Enemies[0].IncomingDamage, Is.EqualTo(10f).Within(Tolerance));

            _projectiles.Tick(0.25f); // anda 2,5 de 5
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(100f).Within(Tolerance));
            Assert.That(hits, Is.EqualTo(0));

            _projectiles.Tick(0.3f); // chega
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(90f).Within(Tolerance));
            Assert.That(_world.Enemies[0].IncomingDamage, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(_world.Projectiles.Count, Is.EqualTo(0));
        }

        [Test]
        public void TargetGone_ArrowEndsAtLastPositionWithoutHit()
        {
            AddEnemy(5f, 100f);
            bool? hit = null;
            _events.ProjectileEnded += data => hit = data.HitTarget;

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            _projectiles.Tick(0.1f);
            _world.Enemies.Clear(); // ex.: o herói caiu e a fase reiniciou
            _projectiles.Tick(1f);

            Assert.That(hit, Is.False);
            Assert.That(_world.Projectiles.Count, Is.EqualTo(0));
        }

        [Test]
        public void HeroCombat_DoesNotOverkillWithArrowsInFlight()
        {
            var stats = TestConfigs.HeroStats();
            stats.AttacksPerSecond = 20f; // muitos ataques por segundo
            stats.AttackRange = 10f;
            _world.Hero.Stats = stats;
            AddEnemy(8f, 25f); // morre com 3 flechas de 10
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1), _projectiles, 1f); // flecha lenta
            int fired = 0;
            _events.ProjectileFired += _ => fired++;

            for (int i = 0; i < 10; i++)
            {
                combat.Tick(0.05f);
            }

            Assert.That(fired, Is.EqualTo(3), "a 4ª flecha seria desperdiçada");
        }

        [Test]
        public void HeroCombat_WithoutProjectiles_HitsInstantly()
        {
            AddEnemy(0.5f, 100f);
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1));
            int attacks = 0;
            _events.HeroAttacked += _ => attacks++;

            combat.Tick(0.05f);

            Assert.That(_world.Enemies[0].Health, Is.EqualTo(90f).Within(Tolerance));
            Assert.That(attacks, Is.EqualTo(1));
        }
    }
}
