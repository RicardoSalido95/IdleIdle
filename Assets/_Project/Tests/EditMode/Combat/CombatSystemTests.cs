using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Combat
{
    public sealed class CombatSystemTests
    {
        private const float Tolerance = 0.0001f;
        private const float OneTick = 0.05f;

        private GameEvents _events;
        private GameWorld _world;
        private CombatSystem _combat;

        [SetUp]
        public void SetUp()
        {
            _events = new GameEvents();
            _world = new GameWorld(TestConfigs.Game(), _events);
            _world.Hero.Stats = TestConfigs.HeroStats(); // ataque 10, 1 ataque/s, alcance 1, sem crítico
            _world.Hero.RestoreFullHealth();
            _combat = new CombatSystem(_world, _events, new DeterministicRandom(1));
        }

        private void AddEnemy(float x, float health = 100f, float attackCooldown = 1f)
        {
            _world.Enemies.TryAdd(new EnemyState
            {
                Id = _world.Enemies.Count + 1,
                Position = new Vector2(x, 0f),
                Health = health,
                Stats = TestConfigs.EnemyStats(), // ataque 5, alcance 1
                AttackCooldown = attackCooldown,
            });
        }

        [Test]
        public void Hero_EnemyInRange_DealsDamageAndRaisesEvent()
        {
            AddEnemy(0.5f);
            int hits = 0;
            _events.EnemyHit += _ => hits++;

            _combat.Tick(OneTick);

            Assert.That(_world.Enemies[0].Health, Is.EqualTo(90f).Within(Tolerance));
            Assert.That(hits, Is.EqualTo(1));
        }

        [Test]
        public void Hero_EnemyOutOfRange_DealsNoDamage()
        {
            AddEnemy(5f);
            _combat.Tick(OneTick);
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(100f).Within(Tolerance));
        }

        [Test]
        public void Hero_RespectsAttackCooldown()
        {
            AddEnemy(0.5f);
            _combat.Tick(OneTick); // ataca, recarga de 1 s
            _combat.Tick(OneTick); // ainda recarregando
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(90f).Within(Tolerance));
        }

        [Test]
        public void Hero_FasterThanTickRate_AttacksSeveralTimesInOneTick()
        {
            var stats = TestConfigs.HeroStats();
            stats.AttacksPerSecond = 100f;
            _world.Hero.Stats = stats;
            AddEnemy(0.5f, health: 1000f);

            _combat.Tick(OneTick); // 0,05 s a 100 ataques/s ≈ 5 ataques de 10 (o float pode dar um a mais)

            Assert.That(_world.Enemies[0].Health, Is.LessThanOrEqualTo(1000f - 50f));
        }

        [Test]
        public void Enemy_InRangeAndReady_DamagesHero()
        {
            AddEnemy(0.5f, attackCooldown: 0f);
            int heroHits = 0;
            _events.HeroHit += _ => heroHits++;

            _combat.Tick(OneTick);

            Assert.That(_world.Hero.Health, Is.EqualTo(95f).Within(Tolerance));
            Assert.That(heroHits, Is.EqualTo(1));
        }

        [Test]
        public void HitEvents_CarryPositionOfWhoWasHit()
        {
            // A UI usa a posição para mostrar o número de dano em cima de quem apanhou.
            AddEnemy(0.5f, attackCooldown: 0f);
            EnemyHitEvent enemyHit = default;
            HeroHitEvent heroHit = default;
            _events.EnemyHit += data => enemyHit = data;
            _events.HeroHit += data => heroHit = data;

            _combat.Tick(OneTick);

            Assert.That(enemyHit.X, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(enemyHit.Y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(heroHit.X, Is.EqualTo(_world.Hero.Position.X).Within(Tolerance));
            Assert.That(heroHit.Y, Is.EqualTo(_world.Hero.Position.Y).Within(Tolerance));
        }

        [Test]
        public void Enemy_StillReloading_DoesNotAttack()
        {
            AddEnemy(0.5f, attackCooldown: 1f);
            _combat.Tick(OneTick);
            Assert.That(_world.Hero.Health, Is.EqualTo(100f).Within(Tolerance));
        }
    }
}
