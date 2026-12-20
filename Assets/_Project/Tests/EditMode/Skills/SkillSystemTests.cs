using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Skills;
using NUnit.Framework;

namespace IdleIdle.Tests.Skills
{
    /// <summary>
    /// Testes das habilidades ativas com o mundo montado à mão: herói parado em x = 0, ataque 10,
    /// alcance 1, sem crítico; habilidades de <see cref="TestConfigs.Skills"/> (dano 2×, recarga 10 s).
    /// Sem sistema de flechas: o dano e o efeito entram na hora.
    /// </summary>
    public sealed class SkillSystemTests
    {
        private const float Tolerance = 0.0001f;
        private const float OneTick = 0.05f;

        private GameEvents _events;
        private GameWorld _world;
        private SkillSystem _skills;

        [SetUp]
        public void SetUp()
        {
            Create(TestConfigs.Skills());
        }

        private void Create(SkillConfig config)
        {
            _events = new GameEvents();
            _world = new GameWorld(TestConfigs.Game(skills: config), _events);
            _world.Hero.Stats = TestConfigs.HeroStats();
            _world.Hero.RestoreFullHealth();
            _world.Skills.AutoCast = false; // os testes decidem quando usar
            _skills = new SkillSystem(_world, _events, new DeterministicRandom(1), null, 0f, config);
        }

        private void AddEnemy(float x, float health = 100f)
        {
            _world.Enemies.TryAdd(new EnemyState
            {
                Id = _world.Enemies.Count + 1,
                Position = new Vector2(x, 0f),
                Health = health,
                Stats = TestConfigs.EnemyStats(),
                AttackCooldown = 1f,
            });
        }

        [Test]
        public void ArrowRain_HitsEveryEnemyInsideTheRadius()
        {
            AddEnemy(0.5f);  // alvo (o mais próximo)
            AddEnemy(2.5f);  // a 2 do alvo: dentro do raio 3
            AddEnemy(4f);    // a 3,5 do alvo: fora

            Assert.That(_skills.TryCast(SkillId.ArrowRain), Is.True);

            Assert.That(_world.Enemies[0].Health, Is.EqualTo(80f).Within(Tolerance)); // 10 × 2
            Assert.That(_world.Enemies[1].Health, Is.EqualTo(80f).Within(Tolerance));
            Assert.That(_world.Enemies[2].Health, Is.EqualTo(100f).Within(Tolerance));
        }

        [Test]
        public void Cast_StartsTheCooldown_AndRaisesSkillCast()
        {
            AddEnemy(0.5f, health: 1000f);
            int casts = 0;
            _events.SkillCast += data => casts += data.Skill == SkillId.ArrowRain ? 1 : 0;

            Assert.That(_skills.TryCast(SkillId.ArrowRain), Is.True);
            Assert.That(_skills.TryCast(SkillId.ArrowRain), Is.False, "ainda recarregando");
            Assert.That(_world.Skills.CooldownRemaining(SkillId.ArrowRain), Is.EqualTo(10f).Within(Tolerance));

            for (float t = 0f; t < 10f + OneTick; t += OneTick)
            {
                _skills.Tick(OneTick);
            }

            Assert.That(_skills.TryCast(SkillId.ArrowRain), Is.True, "recarga acabou");
            Assert.That(casts, Is.EqualTo(2));
        }

        [Test]
        public void NoEnemyInRange_DoesNotCast_NorSpendTheCooldown()
        {
            AddEnemy(5f); // alcance do herói é 1

            Assert.That(_skills.TryCast(SkillId.FireArrow), Is.False);
            Assert.That(_world.Skills.CooldownRemaining(SkillId.FireArrow), Is.EqualTo(0f));
        }

        [Test]
        public void BelowUnlockLevel_IsLocked()
        {
            SkillConfig config = TestConfigs.Skills();
            config.FrostArrowUnlockLevel = 5;
            Create(config);
            AddEnemy(0.5f);

            Assert.That(_skills.IsUnlocked(SkillId.FrostArrow), Is.False);
            Assert.That(_skills.TryCast(SkillId.FrostArrow), Is.False);

            _world.Hero.Level = 5;
            Assert.That(_skills.TryCast(SkillId.FrostArrow), Is.True);
        }

        [Test]
        public void ZeroCooldown_MeansTheSkillIsOff()
        {
            Create(default);
            AddEnemy(0.5f);

            Assert.That(_skills.IsEnabled(SkillId.ArrowRain), Is.False);
            Assert.That(_skills.TryCast(SkillId.ArrowRain), Is.False);
        }

        [Test]
        public void AutoCast_UsesReadySkillsByItself()
        {
            AddEnemy(0.5f, health: 1000f);
            _world.Skills.AutoCast = true;
            int casts = 0;
            _events.SkillCast += _ => casts++;

            _skills.Tick(OneTick);

            Assert.That(casts, Is.EqualTo(HeroSkills.Count), "as quatro estavam prontas");
        }

        [Test]
        public void DeadHero_CannotCast()
        {
            AddEnemy(0.5f);
            _world.Hero.Health = 0f;

            Assert.That(_skills.TryCast(SkillId.ArrowRain), Is.False);
        }

        [Test]
        public void FireArrow_HitsAndBurnsInPulses()
        {
            AddEnemy(0.5f);
            var status = new StatusEffectSystem(_world, _events, TestConfigs.Skills());
            int burnPulses = 0;
            _events.EnemyHit += data => burnPulses += data.IsBurn ? 1 : 0;

            _skills.TryCast(SkillId.FireArrow);
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(80f).Within(Tolerance)); // impacto 10 × 2
            Assert.That(_world.Enemies[0].IsBurning, Is.True);

            for (float t = 0f; t < 3f; t += OneTick)
            {
                status.Tick(OneTick);
            }

            // 1× o ataque por segundo durante 2 s, em pulsos de 0,5 s de 5 de dano. O arredondamento do
            // float pode deixar o último pulso de fora.
            Assert.That(burnPulses, Is.InRange(3, 4));
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(80f - burnPulses * 5f).Within(Tolerance));
            Assert.That(_world.Enemies[0].IsBurning, Is.False, "queimadura acabou");
        }

        [Test]
        public void FrostArrow_SlowsMovement_ForTheDuration()
        {
            AddEnemy(0.5f);
            _skills.TryCast(SkillId.FrostArrow);
            Assert.That(_world.Enemies[0].SpeedFactor, Is.EqualTo(0.5f).Within(Tolerance));

            var status = new StatusEffectSystem(_world, _events, TestConfigs.Skills());
            for (float t = 0f; t < 2f + OneTick; t += OneTick)
            {
                status.Tick(OneTick);
            }

            Assert.That(_world.Enemies[0].SpeedFactor, Is.EqualTo(1f), "lentidão acabou");
        }

        [Test]
        public void SlowedEnemy_WalksAtTheReducedSpeed()
        {
            AddEnemy(10f);
            AddEnemy(10f);
            ref EnemyState slowed = ref _world.Enemies[1];
            slowed.SlowRemaining = 5f;
            slowed.SlowSpeedFactor = 0.5f;

            new MovementSystem(_world).Tick(1f);

            float normalStep = 10f - _world.Enemies[0].Position.X;
            float slowedStep = 10f - _world.Enemies[1].Position.X;
            Assert.That(slowedStep, Is.EqualTo(normalStep * 0.5f).Within(Tolerance));
        }

        [Test]
        public void HunterFocus_DoublesTheAttackRate_WhileItLasts()
        {
            AddEnemy(0.5f, health: 100000f);
            var combat = new CombatSystem(_world, _events, new DeterministicRandom(1));
            int heroShots = 0;
            _events.HeroAttacked += _ => heroShots++;

            Assert.That(_skills.TryCast(SkillId.HunterFocus), Is.True);
            for (float t = 0f; t < 2f; t += OneTick)
            {
                _skills.Tick(OneTick);
                combat.Tick(OneTick);
            }

            // 1 ataque/s normal; +100% no Foco = 2 por segundo, mais o tiro do primeiro tick.
            Assert.That(heroShots, Is.InRange(4, 5));
        }

        [Test]
        public void FireArrow_WithArrows_BurnsOnlyWhenTheArrowArrives()
        {
            SkillConfig config = TestConfigs.Skills();
            var projectiles = new ProjectileSystem(_world, _events, config);
            _skills = new SkillSystem(_world, _events, new DeterministicRandom(1), projectiles, 1f, config); // flecha lenta
            AddEnemy(0.5f);
            ArrowEffect firedEffect = ArrowEffect.None;
            _events.ProjectileFired += data => firedEffect = data.Effect;

            _skills.TryCast(SkillId.FireArrow);
            Assert.That(firedEffect, Is.EqualTo(ArrowEffect.Fire));
            Assert.That(_world.Enemies[0].IsBurning, Is.False, "a flecha ainda está no ar");

            for (float t = 0f; t < 1f; t += OneTick)
            {
                projectiles.Tick(OneTick);
            }

            Assert.That(_world.Enemies[0].IsBurning, Is.True);
            Assert.That(_world.Enemies[0].Health, Is.EqualTo(80f).Within(Tolerance));
        }

        [Test]
        public void AutoCastChoice_GoesToTheSnapshot_AndBack()
        {
            var simulation = new GameSimulation(TestConfigs.Game(skills: TestConfigs.Skills()), 1);
            int changes = 0;
            simulation.Events.SkillAutoCastChanged += () => changes++;

            simulation.SetSkillAutoCast(false);
            simulation.SetSkillAutoCast(false); // repetido: não avisa de novo
            GameSnapshot snapshot = simulation.CreateSnapshot();

            var loaded = new GameSimulation(TestConfigs.Game(skills: TestConfigs.Skills()), 1);
            loaded.Restore(snapshot);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(snapshot.SkillsManual, Is.True);
            Assert.That(loaded.World.Skills.AutoCast, Is.False);
        }

        [Test]
        public void HunterFocus_EndsAfterItsDuration()
        {
            AddEnemy(0.5f);
            _skills.TryCast(SkillId.HunterFocus);
            Assert.That(_world.Skills.IsFocusActive, Is.True);

            for (float t = 0f; t < 4f + OneTick; t += OneTick)
            {
                _skills.Tick(OneTick);
            }

            Assert.That(_world.Skills.IsFocusActive, Is.False);
        }
    }
}
