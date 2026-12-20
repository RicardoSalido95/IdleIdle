using System;
using System.Numerics;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Skills;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Voo das flechas: cada uma persegue o alvo e aplica o dano quando chega. Se o alvo sumir antes,
    /// ela termina no último ponto conhecido sem acertar. Com as passivas, a flecha pode atravessar o monstro
    /// (Flecha perfurante) ou quicar para outro (Ricochete) em vez de terminar. Regra em <c>docs/regras/combate.md</c>. Passivas em
    /// <c>docs/regras/passivas.md</c>.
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
        private PassiveConfig _passives;
        private DeterministicRandom _random;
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
        /// Liga a Flecha perfurante e o Ricochete. Sem isso as flechas sempre terminam no primeiro acerto.
        /// Chamado uma vez pela <c>GameSimulation</c> ao montar os sistemas.
        /// </summary>
        /// <param name="random">Sorteio das chances (o mesmo da simulação, para o jogo continuar determinístico).</param>
        public void SetPassives(in PassiveConfig passives, DeterministicRandom random)
        {
            _passives = passives;
            _random = random;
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
                if (hit && TryRedirect(ref projectile, targetIndex))
                {
                    continue; // atravessou ou quicou: segue voando para o novo alvo
                }

                int projectileId = projectile.Id;
                projectiles.RemoveAt(i);
                _events.RaiseProjectileEnded(new ProjectileEndedEvent(projectileId, hit));
            }
        }

        // Depois de um acerto: primeiro tenta atravessar (uma vez por flecha, só para monstros mais à frente);
        // se não, tenta quicar (até o máximo de quiques, cada um com sorteio). Só sorteia a passiva que tem pontos.
        private bool TryRedirect(ref ProjectileState projectile, int hitIndex)
        {
            if (_random == null)
            {
                return false;
            }

            EnemyBuffer enemies = _world.Enemies;
            ref EnemyState hitEnemy = ref enemies[hitIndex];
            AttributePoints points = _world.Hero.Attributes;

            if (!projectile.HasPierced && RollPassive(_passives.Piercing, points.Get(HeroAttribute.Piercing)))
            {
                int next = EnemyQueries.FindNearestAliveNear(enemies, hitEnemy.Position, hitEnemy.Id, _passives.PierceReach, onlyAhead: true);
                if (next != EnemyQueries.NoEnemy)
                {
                    projectile.HasPierced = true;
                    Redirect(ref projectile, next, _passives.Piercing, pierced: true);
                    return true;
                }
            }

            if (projectile.Ricochets < _passives.MaxRicochets && RollPassive(_passives.Ricochet, points.Get(HeroAttribute.Ricochet)))
            {
                int next = EnemyQueries.FindNearestAliveNear(enemies, hitEnemy.Position, hitEnemy.Id, _passives.RicochetRadius, onlyAhead: false);
                if (next != EnemyQueries.NoEnemy)
                {
                    projectile.Ricochets++;
                    Redirect(ref projectile, next, _passives.Ricochet, pierced: false);
                    return true;
                }
            }

            return false;
        }

        private bool RollPassive(in PassiveSkillConfig config, int rank)
        {
            float chance = PassiveFormula.Chance(config, rank);
            return chance > 0f && PassiveFormula.Roll(chance, _random.NextFloat());
        }

        // A flecha sai do ponto do acerto para o novo alvo, com parte do dano (reservado no novo alvo). O fogo e o
        // gelo ficam só no primeiro acerto: senão uma flecha de fogo quicando queimaria o grupo inteiro.
        private void Redirect(ref ProjectileState projectile, int nextIndex, in PassiveSkillConfig config, bool pierced)
        {
            ref EnemyState next = ref _world.Enemies[nextIndex];
            projectile.TargetEnemyId = next.Id;
            projectile.StartPosition = projectile.Position;
            projectile.PreviousPosition = projectile.Position;
            projectile.TargetPosition = next.Position;
            projectile.Damage = PassiveFormula.ScaledDamage(projectile.Damage, config);
            projectile.Effect = ArrowEffect.None;
            next.IncomingDamage = SaturatingMath.Add(next.IncomingDamage, projectile.Damage);
            _events.RaiseProjectileRedirected(new ProjectileRedirectedEvent(projectile.Id, next.Id, pierced));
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
