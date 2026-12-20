using System.Collections.Generic;
using System.Numerics;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Skills;
using NUnit.Framework;

namespace IdleIdle.Tests.Passives
{
    /// <summary>
    /// Passivas no combate: Tiro múltiplo (segunda flecha), Flecha perfurante (atravessa para o de trás) e
    /// Ricochete (quica para o mais perto). Com 4 pontos nas passivas de teste a chance é 100%.
    /// </summary>
    public sealed class PassiveCombatTests
    {
        private const float Tolerance = 0.0001f;
        private const float ArrowSpeed = 10f;
        private const int AlwaysRank = 4;
        private const float LongFlight = 5f;

        private GameEvents _events;
        private GameWorld _world;
        private ProjectileSystem _projectiles;
        private readonly List<float> _hits = new List<float>();
        private readonly List<int> _hitEnemies = new List<int>();

        [SetUp]
        public void SetUp()
        {
            _events = new GameEvents();
            _world = new GameWorld(TestConfigs.Game(passives: TestConfigs.Passives()), _events);
            _world.Hero.Stats = TestConfigs.HeroStats();
            _world.Hero.RestoreFullHealth();
            _projectiles = new ProjectileSystem(_world, _events);
            _projectiles.SetPassives(TestConfigs.Passives(), new DeterministicRandom(7));
            _hits.Clear();
            _hitEnemies.Clear();
            _events.EnemyHit += data =>
            {
                _hits.Add(data.Damage);
                _hitEnemies.Add(data.EnemyId);
            };
        }

        private void AddEnemy(float x, float health = 1000f)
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

        private void SetRank(HeroAttribute passive, int rank)
        {
            _world.Hero.Attributes.Add(passive, rank);
        }

        // Voa em passos pequenos até não sobrar flecha (ou o limite, para o teste nunca travar).
        private void FlyAll()
        {
            for (float t = 0f; t < LongFlight && _world.Projectiles.Count > 0; t += 0.02f)
            {
                _projectiles.Tick(0.02f);
            }
        }

        [Test]
        public void Piercing_HitsTheEnemyBehind_WithReducedDamage()
        {
            SetRank(HeroAttribute.Piercing, AlwaysRank);
            AddEnemy(5f);
            AddEnemy(6.5f);
            bool? pierced = null;
            _events.ProjectileRedirected += data => pierced = data.Pierced;

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            FlyAll();

            Assert.That(_hitEnemies, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(_hits[1], Is.EqualTo(7f).Within(Tolerance), "70% do dano");
            Assert.That(pierced, Is.True);
            Assert.That(_world.Enemies[1].IncomingDamage, Is.EqualTo(0f).Within(Tolerance), "a reserva do segundo alvo foi usada");
        }

        [Test]
        public void Piercing_OnlyGoesForward_AndOnlyOnce()
        {
            SetRank(HeroAttribute.Piercing, AlwaysRank);
            AddEnemy(5f);
            AddEnemy(3f);   // atrás do herói em relação ao tiro: não conta
            AddEnemy(6f);
            AddEnemy(7f);   // terceiro da fila: atravessa só uma vez

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            FlyAll();

            Assert.That(_hitEnemies, Is.EqualTo(new[] { 1, 3 }));
        }

        [Test]
        public void Piercing_BeyondReach_EndsAtFirstHit()
        {
            SetRank(HeroAttribute.Piercing, AlwaysRank);
            AddEnemy(5f);
            AddEnemy(9f); // 4 unidades depois; alcance 3

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            FlyAll();

            Assert.That(_hitEnemies, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void Ricochet_BouncesUpToTheMaximum_HalvingEachTime()
        {
            SetRank(HeroAttribute.Ricochet, AlwaysRank);
            AddEnemy(5f);
            AddEnemy(6f);
            AddEnemy(4f);
            AddEnemy(7.5f);

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            FlyAll();

            Assert.That(_hits.Count, Is.EqualTo(3), "acerto + 2 quiques");
            Assert.That(_hits[1], Is.EqualTo(5f).Within(Tolerance));
            Assert.That(_hits[2], Is.EqualTo(2.5f).Within(Tolerance));
            Assert.That(_hitEnemies[1], Is.Not.EqualTo(_hitEnemies[0]), "nunca quica no monstro que acabou de acertar");
        }

        [Test]
        public void Ricochet_CanBounceBackwards()
        {
            SetRank(HeroAttribute.Ricochet, AlwaysRank);
            AddEnemy(5f);
            AddEnemy(3f); // mais perto do herói: o quique vai para qualquer lado

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            FlyAll();

            Assert.That(_hitEnemies[1], Is.EqualTo(2));
        }

        [Test]
        public void Redirect_ClearsFireAndFrost()
        {
            SetRank(HeroAttribute.Ricochet, AlwaysRank);
            AddEnemy(5f);
            AddEnemy(6f);
            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false, ArrowEffect.Fire);

            for (int i = 0; i < 30 && !_world.Projectiles[0].IsRedirected; i++)
            {
                _projectiles.Tick(0.02f);
            }

            Assert.That(_world.Projectiles[0].IsRedirected, Is.True);
            Assert.That(_world.Projectiles[0].Effect, Is.EqualTo(ArrowEffect.None));
        }

        [Test]
        public void NoRanks_ArrowEndsAtFirstHit()
        {
            AddEnemy(5f);
            AddEnemy(6f);

            _projectiles.TryFire(Vector2.Zero, 0, ArrowSpeed, 10f, false);
            FlyAll();

            Assert.That(_hitEnemies, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void MultiShot_FiresASecondArrowAtAnotherEnemy()
        {
            _world.Hero.Stats = WithRange(6f);
            SetRank(HeroAttribute.MultiShot, AlwaysRank);
            AddEnemy(3f);
            AddEnemy(5f);
            var targets = new List<int>();
            _events.ProjectileFired += data => targets.Add(data.TargetEnemyId);
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1), _projectiles, ArrowSpeed);
            combat.SetPassives(TestConfigs.Passives());

            combat.Tick(0.01f); // primeiro ataque já pronto

            Assert.That(targets, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(_world.Projectiles[1].Damage, Is.EqualTo(5f).Within(Tolerance), "metade do dano");
        }

        [Test]
        public void MultiShot_Alone_BothArrowsGoToTheSameEnemy()
        {
            _world.Hero.Stats = WithRange(6f);
            SetRank(HeroAttribute.MultiShot, AlwaysRank);
            AddEnemy(3f);
            int fired = 0;
            _events.ProjectileFired += _ => fired++;
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1), _projectiles, ArrowSpeed);
            combat.SetPassives(TestConfigs.Passives());

            combat.Tick(0.01f);

            Assert.That(fired, Is.EqualTo(2));
        }

        [Test]
        public void MultiShot_WithoutRanks_FiresOneArrow()
        {
            _world.Hero.Stats = WithRange(6f);
            AddEnemy(3f);
            AddEnemy(5f);
            int fired = 0;
            _events.ProjectileFired += _ => fired++;
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1), _projectiles, ArrowSpeed);
            combat.SetPassives(TestConfigs.Passives());

            combat.Tick(0.01f);

            Assert.That(fired, Is.EqualTo(1));
        }

        private static IdleIdle.Core.Stats.CombatStats WithRange(float range)
        {
            var stats = TestConfigs.HeroStats();
            stats.AttackRange = range;
            return stats;
        }
    }
}
