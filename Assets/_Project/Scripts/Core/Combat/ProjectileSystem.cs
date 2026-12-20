using System;
using System.Numerics;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Skills;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Voo das flechas: cada uma persegue o alvo e aplica o dano quando chega. Se o alvo sumir antes,
    /// ela termina no último ponto conhecido sem acertar. Regra em <c>docs/regras/combate.md</c>.
    /// </summary>
    /// <remarks>
    /// O dano só entra na chegada (e não no disparo) para a vida do monstro cair no mesmo instante em
    /// que a flecha encosta nele na tela.
    /// </remarks>
    public sealed class ProjectileSystem
    {
        private const int FirstProjectileId = 1;

        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly SkillConfig _skills;
        private int _nextProjectileId = FirstProjectileId;

        /// <summary>Cria o sistema de projéteis sem habilidades (flechas de fogo e gelo não fazem efeito).</summary>
        public ProjectileSystem(GameWorld world, GameEvents events)
            : this(world, events, default)
        {
        }

        /// <summary>Cria o sistema de projéteis.</summary>
        /// <param name="skills">Balanceamento das habilidades, para o efeito das flechas de fogo e gelo.</param>
        public ProjectileSystem(GameWorld world, GameEvents events, in SkillConfig skills)
        {
            _world = world;
            _events = events;
            _skills = skills;
        }

        /// <summary>
        /// Dispara uma flecha de <paramref name="from"/> contra o inimigo do índice informado.
        /// Reserva o dano no alvo (<see cref="EnemyState.IncomingDamage"/>) para o herói não atirar à toa.
        /// </summary>
        /// <returns><c>false</c> se não coube (buffer cheio); quem chama aplica o dano na hora.</returns>
        public bool TryFire(Vector2 from, int targetIndex, float speed, float damage, bool isCritical)
        {
            return TryFire(from, targetIndex, speed, damage, isCritical, ArrowEffect.None);
        }

        /// <summary>Dispara uma flecha com efeito (fogo ou gelo); o efeito entra junto com o dano, na chegada.</summary>
        /// <returns><c>false</c> se não coube (buffer cheio); quem chama aplica o dano e o efeito na hora.</returns>
        public bool TryFire(Vector2 from, int targetIndex, float speed, float damage, bool isCritical, ArrowEffect effect)
        {
            if (_world.Projectiles.IsFull)
            {
                return false;
            }

            ref EnemyState target = ref _world.Enemies[targetIndex];
            var projectile = new ProjectileState
            {
                Id = _nextProjectileId++,
                TargetEnemyId = target.Id,
                StartPosition = from,
                Position = from,
                PreviousPosition = from,
                TargetPosition = target.Position,
                Speed = speed,
                Damage = damage,
                IsCritical = isCritical,
                Effect = effect,
            };

            _world.Projectiles.TryAdd(projectile);
            // Soma saturada: com dano gigante, infinito − infinito daria NaN e o monstro nunca mais seria alvo.
            target.IncomingDamage = SaturatingMath.Add(target.IncomingDamage, damage);
            _events.RaiseProjectileFired(new ProjectileFiredEvent(projectile.Id, target.Id, effect));
            return true;
        }

        /// <summary>Move as flechas um tick e resolve as que chegaram.</summary>
        public void Tick(float deltaTime)
        {
            ProjectileBuffer projectiles = _world.Projectiles;

            // De trás para frente: RemoveAt traz o último item para o índice removido.
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                ref ProjectileState projectile = ref projectiles[i];
                projectile.PreviousPosition = projectile.Position;

                int targetIndex = EnemyQueries.FindById(_world.Enemies, projectile.TargetEnemyId);
                if (targetIndex != EnemyQueries.NoEnemy)
                {
                    projectile.TargetPosition = _world.Enemies[targetIndex].Position;
                }

                Vector2 toTarget = projectile.TargetPosition - projectile.Position;
                float distance = toTarget.Length();
                float step = projectile.Speed * deltaTime;
                if (step < distance)
                {
                    projectile.Position += toTarget / distance * step;
                    continue;
                }

                projectile.Position = projectile.TargetPosition;
                bool hit = targetIndex != EnemyQueries.NoEnemy && Hit(ref _world.Enemies[targetIndex], projectile);
                int projectileId = projectile.Id;
                projectiles.RemoveAt(i);
                _events.RaiseProjectileEnded(new ProjectileEndedEvent(projectileId, hit));
            }
        }

        private bool Hit(ref EnemyState target, in ProjectileState projectile)
        {
            // Nunca negativo: depois de saturar, a subtração pode passar do que foi somado.
            target.IncomingDamage = MathF.Max(0f, target.IncomingDamage - projectile.Damage);
            if (!target.IsAlive)
            {
                return false;
            }

            // Dano que realmente tirou vida: o excesso num monstro quase morto não conta para o roubo de vida.
            float dealt = MathF.Min(projectile.Damage, target.Health);
            target.Health -= projectile.Damage;
            _events.RaiseEnemyHit(new EnemyHitEvent(target.Id, projectile.Damage, projectile.IsCritical, target.Position.X, target.Position.Y));
            LifeStealRule.Apply(_world.Hero, dealt, _events);
            SkillEffects.Apply(ref target, projectile.Effect, _skills, _world.Hero.Stats.Attack);
            return true;
        }
    }
}
