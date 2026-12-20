using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Combat
{
    public sealed class EnemyShotSystemTests
    {
        private const float Tolerance = 0.0001f;
        private const float OneTick = 0.05f;

        private GameEvents _events;
        private GameWorld _world;
        private CombatSystem _combat;
        private EnemyShotSystem _shots;

        [SetUp]
        public void SetUp()
        {
            _events = new GameEvents();
            _world = new GameWorld(TestConfigs.Game(), _events);
            _world.Hero.Stats = TestConfigs.HeroStats(); // alcance 1: não alcança o atirador a 4 unidades
            _world.Hero.RestoreFullHealth();
            _shots = new EnemyShotSystem(_world, _events);
            _combat = new CombatSystem(_world, _events, new DeterministicRandom(1));
            _combat.SetEnemyShots(_shots);
        }

        // Atirador a 4 unidades, alcance 5, projétil de 10 u/s, ataque 5 e pronto para atacar.
        private void AddRangedEnemy(float x = 4f, float projectileSpeed = 10f)
        {
            var stats = TestConfigs.EnemyStats();
            stats.AttackRange = 5f;
            _world.Enemies.TryAdd(new EnemyState
            {
                Id = 1,
                Position = new Vector2(x, 0f),
                Health = 100f,
                Stats = stats,
                AttackCooldown = 0f,
                ProjectileSpeed = projectileSpeed,
            });
        }

        [Test]
        public void RangedEnemy_FiresShotInsteadOfInstantDamage()
        {
            AddRangedEnemy();
            int fired = 0;
            int heroHits = 0;
            _events.EnemyShotFired += data => { fired++; Assert.That(data.EnemyId, Is.EqualTo(1)); };
            _events.HeroHit += _ => heroHits++;

            _combat.Tick(OneTick);

            Assert.That(fired, Is.EqualTo(1));
            Assert.That(heroHits, Is.EqualTo(0), "o dano só entra quando o projétil chega");
            Assert.That(_world.Hero.Health, Is.EqualTo(_world.Hero.Stats.MaxHealth).Within(Tolerance));
            Assert.That(_world.EnemyShots.Count, Is.EqualTo(1));
        }

        [Test]
        public void Shot_DealsDamageWhenItArrives()
        {
            AddRangedEnemy();
            _combat.Tick(OneTick);
            float fullHealth = _world.Hero.Health;
            bool rangedHit = false;
            bool ended = false;
            _events.HeroHit += data => rangedHit = data.IsRanged;
            _events.EnemyShotEnded += data => ended = data.HitHero;

            // 4 unidades a 10 u/s = 0,4 s = 8 ticks.
            for (int i = 0; i < 7; i++)
            {
                _shots.Tick(OneTick);
            }

            Assert.That(_world.Hero.Health, Is.EqualTo(fullHealth).Within(Tolerance), "ainda no ar");

            // Chega no 8º tick (ou no 9º, pelo arredondamento de float); depois some e não acerta de novo.
            _shots.Tick(OneTick);
            _shots.Tick(OneTick);

            Assert.That(_world.Hero.Health, Is.EqualTo(fullHealth - 5f).Within(Tolerance));
            Assert.That(rangedHit, Is.True);
            Assert.That(ended, Is.True);
            Assert.That(_world.EnemyShots.Count, Is.EqualTo(0));
        }

        [Test]
        public void Shot_FollowsTheHero()
        {
            AddRangedEnemy();
            _combat.Tick(OneTick);
            _world.Hero.Position = new Vector2(-2f, 0f);

            _shots.Tick(OneTick);

            Assert.That(_world.EnemyShots[0].TargetPosition.X, Is.EqualTo(-2f).Within(Tolerance));
        }

        [Test]
        public void Shot_ArrivingAfterTheShooterDied_StillHits()
        {
            AddRangedEnemy(x: 0.3f);
            _combat.Tick(OneTick);
            _world.Enemies.Clear();
            float health = _world.Hero.Health;

            _shots.Tick(OneTick);

            Assert.That(_world.Hero.Health, Is.EqualTo(health - 5f).Within(Tolerance));
        }

        [Test]
        public void CancelAll_RemovesShotsWithoutDamage()
        {
            AddRangedEnemy();
            _combat.Tick(OneTick);
            bool? hit = null;
            _events.EnemyShotEnded += data => hit = data.HitHero;

            _shots.CancelAll();

            Assert.That(_world.EnemyShots.Count, Is.EqualTo(0));
            Assert.That(hit, Is.False);
            Assert.That(_world.Hero.Health, Is.EqualTo(_world.Hero.Stats.MaxHealth).Within(Tolerance));
        }

        [Test]
        public void MeleeEnemy_StillHitsInstantly()
        {
            AddRangedEnemy(x: 0.5f, projectileSpeed: 0f);
            int fired = 0;
            _events.EnemyShotFired += _ => fired++;

            _combat.Tick(OneTick);

            Assert.That(fired, Is.EqualTo(0));
            Assert.That(_world.Hero.Health, Is.EqualTo(_world.Hero.Stats.MaxHealth - 5f).Within(Tolerance));
        }

        [Test]
        public void RangedEnemy_WithoutShotSystem_HitsInstantly()
        {
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1));
            AddRangedEnemy();

            combat.Tick(OneTick);

            Assert.That(_world.Hero.Health, Is.EqualTo(_world.Hero.Stats.MaxHealth - 5f).Within(Tolerance));
        }

        [Test]
        public void Recenter_ShiftsShotsWithTheWorld()
        {
            AddRangedEnemy();
            _world.Hero.Position = new Vector2(WorldRecenterSystem.RecenterDistance + 10f, 0f);
            _world.Enemies[0].Position = _world.Hero.Position + new Vector2(4f, 0f);
            _combat.Tick(OneTick);
            float startX = _world.EnemyShots[0].Position.X;

            new WorldRecenterSystem(_world, _events).Tick();

            Assert.That(_world.EnemyShots[0].Position.X, Is.EqualTo(startX - (WorldRecenterSystem.RecenterDistance + 10f)).Within(0.01f));
        }

        [Test]
        public void Simulation_HeroDefeat_CancelsShotsInTheAir()
        {
            var variety = new EnemyVarietyConfig
            {
                Kinds = new[] { new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1, AttackRange = 6f, ProjectileSpeed = 2f } },
            };
            var simulation = new GameSimulation(TestConfigs.Game(enemyVariety: variety), 1u);
            int fired = 0;
            int defeats = 0;
            simulation.Events.EnemyShotFired += _ => fired++;
            simulation.Events.HeroDefeated += () =>
            {
                defeats++;
                Assert.That(simulation.World.EnemyShots.Count, Is.EqualTo(0), "projéteis cancelados ao cair");
            };

            // Herói fraquíssimo: os atiradores vencem em algum momento.
            simulation.World.Hero.Stats.Attack = 0f;
            for (int i = 0; i < 2000 && defeats == 0; i++)
            {
                simulation.Tick(OneTick);
            }

            Assert.That(fired, Is.GreaterThan(0));
            Assert.That(defeats, Is.GreaterThan(0));
        }
    }
}
