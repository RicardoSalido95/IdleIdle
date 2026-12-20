using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Skills
{
    /// <summary>
    /// Habilidades ativas do arqueiro: recarga, liberação por nível, uso automático e o efeito de cada
    /// uma (Chuva de flechas, Flecha de fogo, Flecha de gelo e Foco do caçador).
    /// Regra em <c>docs/regras/habilidades.md</c>.
    /// </summary>
    /// <remarks>
    /// Uma habilidade só é usada com o herói de pé e um monstro no alcance do arco: gastar a recarga
    /// correndo pelo cenário vazio frustraria o jogador. Habilidade com recarga zero fica desligada
    /// (é como as configurações de teste sem habilidades ficam).
    /// </remarks>
    public sealed class SkillSystem
    {
        /// <summary>Alvo do evento quando a habilidade não mira ninguém (Foco do caçador).</summary>
        public const int NoTarget = -1;

        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly DeterministicRandom _random;
        private readonly ProjectileSystem _projectiles;
        private readonly float _projectileSpeed;
        private readonly SkillConfig _config;

        /// <summary>Cria o sistema de habilidades.</summary>
        /// <param name="projectiles">Sistema de flechas, para as flechas de fogo e gelo. Nulo = efeito na hora.</param>
        /// <param name="projectileSpeed">Velocidade das flechas. Zero ou menos = efeito na hora.</param>
        /// <param name="config">Balanceamento das habilidades.</param>
        public SkillSystem(GameWorld world, GameEvents events, DeterministicRandom random, ProjectileSystem projectiles, float projectileSpeed, in SkillConfig config)
        {
            _world = world;
            _events = events;
            _random = random;
            _projectiles = projectiles;
            _projectileSpeed = projectileSpeed;
            _config = config;
        }

        /// <summary>Se a habilidade existe nesta configuração (recarga maior que zero).</summary>
        public bool IsEnabled(SkillId skill) => _config.CooldownFor(skill) > 0f;

        /// <summary>Se o herói já tem nível para a habilidade (e ela existe).</summary>
        public bool IsUnlocked(SkillId skill) => IsEnabled(skill) && _world.Hero.Level >= _config.UnlockLevelFor(skill);

        /// <summary>Se a habilidade está liberada e sem recarga (pode não haver alvo agora).</summary>
        public bool IsReady(SkillId skill) => IsUnlocked(skill) && _world.Skills.CooldownRemaining(skill) <= 0f;

        /// <summary>Passa as recargas e, com o uso automático ligado, usa o que estiver pronto.</summary>
        public void Tick(float deltaTime)
        {
            SkillState skills = _world.Skills;
            skills.Advance(deltaTime);
            if (!skills.AutoCast)
            {
                return;
            }

            for (int i = 0; i < HeroSkills.Count; i++)
            {
                TryCast((SkillId)i);
            }
        }

        /// <summary>
        /// Usa a habilidade agora, se estiver pronta, com o herói de pé e um monstro no alcance.
        /// </summary>
        /// <returns><c>true</c> se usou.</returns>
        public bool TryCast(SkillId skill)
        {
            HeroState hero = _world.Hero;
            if (!hero.IsAlive || !IsReady(skill))
            {
                return false;
            }

            int targetIndex = FindTargetInRange(hero);
            if (targetIndex == EnemyQueries.NoEnemy)
            {
                return false;
            }

            // Copia antes de agir: a Chuva pode matar o alvo, mas o índice e a posição continuam valendo
            // neste tick (os mortos só saem do array no DeathSystem).
            int targetId = _world.Enemies[targetIndex].Id;
            Vector2 targetPosition = _world.Enemies[targetIndex].Position;
            switch (skill)
            {
                case SkillId.ArrowRain:
                    CastArrowRain(hero, targetPosition);
                    break;
                case SkillId.FireArrow:
                    CastEffectArrow(hero, targetIndex, _config.FireArrowDamageMultiplier, ArrowEffect.Fire);
                    break;
                case SkillId.FrostArrow:
                    CastEffectArrow(hero, targetIndex, _config.FrostArrowDamageMultiplier, ArrowEffect.Frost);
                    break;
                case SkillId.HunterFocus:
                    CastHunterFocus();
                    targetId = NoTarget;
                    targetPosition = hero.Position;
                    break;
            }

            _world.Skills.SetCooldown(skill, _config.CooldownFor(skill));
            _events.RaiseSkillCast(new SkillCastEvent(skill, targetId, targetPosition.X, targetPosition.Y));
            return true;
        }

        /// <summary>
        /// Chance de crítico do herói agora: a normal, mais o bônus do Foco do caçador enquanto ele dura.
        /// Usada pelos golpes comuns e pelas habilidades.
        /// </summary>
        public static float HeroCritChance(HeroState hero, SkillState skills)
        {
            return skills.IsFocusActive
                ? SkillFormula.FocusCritChance(hero.Stats.CritChance, skills.FocusCritChanceBonus)
                : hero.Stats.CritChance;
        }

        // Monstro vivo mais próximo, se estiver no alcance do arco.
        private int FindTargetInRange(HeroState hero)
        {
            EnemyBuffer enemies = _world.Enemies;
            int index = EnemyQueries.FindNearestAlive(enemies, hero.Position);
            if (index == EnemyQueries.NoEnemy || !CombatRules.IsInRange(hero.Position, enemies[index].Position, hero.Stats.AttackRange))
            {
                return EnemyQueries.NoEnemy;
            }

            return index;
        }

        // Chuva de flechas: cada monstro vivo a até "raio" do alvo leva um golpe (cada um sorteia o crítico).
        private void CastArrowRain(HeroState hero, Vector2 center)
        {
            float attack = SkillFormula.SkillAttack(hero.Stats.Attack, _config.ArrowRainDamageMultiplier);
            float radiusSquared = _config.ArrowRainRadius * _config.ArrowRainRadius;
            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (enemy.IsAlive && Vector2.DistanceSquared(center, enemy.Position) <= radiusSquared)
                {
                    HitNow(hero, ref enemy, attack, ArrowEffect.None);
                }
            }
        }

        // Flecha de fogo ou de gelo: voa como a comum e o efeito entra na chegada. Sem espaço para mais
        // uma flecha no ar (ou sem velocidade), o dano e o efeito entram na hora.
        private void CastEffectArrow(HeroState hero, int targetIndex, float damageMultiplier, ArrowEffect effect)
        {
            ref EnemyState target = ref _world.Enemies[targetIndex];
            float attack = SkillFormula.SkillAttack(hero.Stats.Attack, damageMultiplier);
            bool isCritical = RollCritical(hero);
            float damage = DamageFormula.Calculate(attack, target.Stats.Defense, isCritical, hero.Stats.CritMultiplier);
            bool fired = _projectiles != null && _projectileSpeed > 0f
                && _projectiles.TryFire(hero.Position, targetIndex, _projectileSpeed, damage, isCritical, effect);
            if (!fired)
            {
                ApplyHit(hero, ref target, damage, isCritical, effect);
            }
        }

        private void CastHunterFocus()
        {
            SkillState skills = _world.Skills;
            skills.FocusRemaining = _config.HunterFocusDuration;
            skills.FocusAttackSpeedBonus = _config.HunterFocusAttackSpeedBonus;
            skills.FocusCritChanceBonus = _config.HunterFocusCritChanceBonus;
        }

        private void HitNow(HeroState hero, ref EnemyState target, float attack, ArrowEffect effect)
        {
            bool isCritical = RollCritical(hero);
            float damage = DamageFormula.Calculate(attack, target.Stats.Defense, isCritical, hero.Stats.CritMultiplier);
            ApplyHit(hero, ref target, damage, isCritical, effect);
        }

        private void ApplyHit(HeroState hero, ref EnemyState target, float damage, bool isCritical, ArrowEffect effect)
        {
            float dealt = System.MathF.Min(damage, target.Health); // o excesso não conta para o roubo de vida
            target.Health -= damage;
            _events.RaiseEnemyHit(new EnemyHitEvent(target.Id, damage, isCritical, target.Position.X, target.Position.Y));
            LifeStealRule.Apply(hero, dealt, _events);
            SkillEffects.Apply(ref target, effect, _config, hero.Stats.Attack);
        }

        private bool RollCritical(HeroState hero)
        {
            return DamageFormula.RollCritical(HeroCritChance(hero, _world.Skills), _random.NextFloat());
        }
    }
}
