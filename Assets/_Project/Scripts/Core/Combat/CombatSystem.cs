using System;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Skills;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Ataques: recarga, alvo, alcance e aplicação do dano (herói → inimigo e inimigo → herói).
    /// O herói arqueiro dispara flechas (<see cref="ProjectileSystem"/>), que aplicam o dano ao chegar;
    /// sem velocidade de flecha configurada o golpe é instantâneo. Só tira vida; quem trata a morte é o
    /// <see cref="DeathSystem"/>. Regra em <c>docs/regras/combate.md</c>.
    /// </summary>
    public sealed class CombatSystem
    {
        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly DeterministicRandom _random;
        private readonly ProjectileSystem _projectiles;
        private readonly float _projectileSpeed;
        private EnemyShotSystem _enemyShots;
        private PassiveConfig _passives;

        /// <summary>Cria o sistema de combate com golpes instantâneos (sem flecha).</summary>
        public CombatSystem(GameWorld world, GameEvents events, DeterministicRandom random)
            : this(world, events, random, null, 0f)
        {
        }

        /// <summary>Cria o sistema de combate em que o herói dispara projéteis.</summary>
        /// <param name="projectiles">Sistema de flechas. Nulo = golpe instantâneo.</param>
        /// <param name="projectileSpeed">Velocidade da flecha. Zero ou menos = golpe instantâneo.</param>
        public CombatSystem(GameWorld world, GameEvents events, DeterministicRandom random, ProjectileSystem projectiles, float projectileSpeed)
        {
            _world = world;
            _events = events;
            _random = random;
            _projectiles = projectiles;
            _projectileSpeed = projectileSpeed;
        }

        /// <summary>
        /// Liga os projéteis dos monstros atiradores. Sem isso (ou com o buffer cheio), o atirador acerta na
        /// hora, como um monstro de perto. Chamado uma vez pela <c>GameSimulation</c> ao montar os sistemas.
        /// </summary>
        public void SetEnemyShots(EnemyShotSystem enemyShots)
        {
            _enemyShots = enemyShots;
        }

        /// <summary>
        /// Liga as passivas do arqueiro (o Tiro múltiplo é decidido aqui, no disparo). Sem isso nenhuma passiva
        /// faz efeito. Chamado uma vez pela <c>GameSimulation</c> ao montar os sistemas.
        /// </summary>
        public void SetPassives(in PassiveConfig passives)
        {
            _passives = passives;
        }

        /// <summary>Processa os ataques de um tick. O herói ataca antes dos inimigos.</summary>
        public void Tick(float deltaTime)
        {
            HeroAttacks(deltaTime);
            EnemiesAttack(deltaTime);
        }

        private void HeroAttacks(float deltaTime)
        {
            HeroState hero = _world.Hero;
            if (!hero.IsAlive)
            {
                return;
            }

            hero.AttackCooldown -= deltaTime;
            EnemyBuffer enemies = _world.Enemies;
            // Alvo = o mais próximo que ainda não vai morrer com as flechas que já estão no ar.
            int targetIndex = EnemyQueries.FindNearestTargetable(enemies, hero.Position);
            if (targetIndex == EnemyQueries.NoEnemy
                || !CombatRules.IsInRange(hero.Position, enemies[targetIndex].Position, hero.Stats.AttackRange))
            {
                ClampReadyCooldown(ref hero.AttackCooldown);
                return;
            }

            ref EnemyState target = ref enemies[targetIndex];

            // Laço em vez de if: com mais ataques por segundo do que ticks por segundo, o herói
            // ataca mais de uma vez no mesmo tick e não perde golpes.
            while (hero.AttackCooldown <= 0f && target.IsTargetable)
            {
                float damage = RollHeroDamage(hero, target.Stats.Defense, out bool isCritical);
                _events.RaiseHeroAttacked(new HeroAttackedEvent(target.Id));
                FireOrHit(hero, targetIndex, damage, isCritical);
                TryMultiShot(hero, targetIndex, damage, isCritical);

                hero.AttackCooldown += HeroAttackInterval(hero);
            }

            ClampReadyCooldown(ref hero.AttackCooldown);
        }

        // Dispara a flecha; sem flecha (ou sem espaço para mais uma) o dano entra na hora.
        private void FireOrHit(HeroState hero, int targetIndex, float damage, bool isCritical)
        {
            bool fired = _projectiles != null && _projectileSpeed > 0f
                && _projectiles.TryFire(hero.Position, targetIndex, _projectileSpeed, damage, isCritical);
            if (fired)
            {
                return;
            }

            ref EnemyState target = ref _world.Enemies[targetIndex];
            float dealt = MathF.Min(damage, target.Health); // o excesso não conta para o roubo de vida
            target.Health -= damage;
            _events.RaiseEnemyHit(new EnemyHitEvent(target.Id, damage, isCritical, target.Position.X, target.Position.Y));
            LifeStealRule.Apply(hero, dealt, _events);
        }

        // Tiro múltiplo: com a chance da passiva, uma segunda flecha (com parte do dano) vai no monstro mais perto
        // depois do alvo, dentro do alcance; sozinho, ela vai no mesmo alvo se ele ainda não estiver condenado.
        // Só sorteia com pelo menos um ponto, para não mexer na sequência de sorteios de quem não tem a passiva.
        private void TryMultiShot(HeroState hero, int targetIndex, float damage, bool isCritical)
        {
            float chance = PassiveFormula.Chance(_passives.MultiShot, hero.Attributes.Get(HeroAttribute.MultiShot));
            if (!(chance > 0f) || !PassiveFormula.Roll(chance, _random.NextFloat()))
            {
                return;
            }

            EnemyBuffer enemies = _world.Enemies;
            int second = EnemyQueries.FindNearestTargetableExcept(enemies, hero.Position, targetIndex, hero.Stats.AttackRange);
            if (second == EnemyQueries.NoEnemy)
            {
                second = targetIndex;
            }

            if (enemies[second].IsTargetable)
            {
                FireOrHit(hero, second, PassiveFormula.ScaledDamage(damage, _passives.MultiShot), isCritical);
            }
        }

        private void EnemiesAttack(float deltaTime)
        {
            HeroState hero = _world.Hero;
            EnemyBuffer enemies = _world.Enemies;

            for (int i = 0; i < enemies.Count && hero.IsAlive; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                // Monstro lento (Flecha de gelo) recarrega o ataque mais devagar.
                enemy.AttackCooldown -= deltaTime * enemy.SpeedFactor;
                if (!CombatRules.IsInRange(enemy.Position, hero.Position, enemy.Stats.AttackRange))
                {
                    ClampReadyCooldown(ref enemy.AttackCooldown);
                    continue;
                }

                while (enemy.AttackCooldown <= 0f && hero.IsAlive)
                {
                    float damage = RollDamage(enemy.Stats, hero.Stats.Defense, out bool isCritical);
                    // Atirador: o dano vai no projétil e só entra quando ele chega no herói.
                    bool fired = enemy.IsRanged && _enemyShots != null
                        && _enemyShots.TryFire(enemy.Id, enemy.Position, enemy.ProjectileSpeed, damage, isCritical);
                    if (!fired)
                    {
                        hero.Health -= damage;
                        _events.RaiseHeroHit(new HeroHitEvent(enemy.Id, damage, isCritical, hero.Position.X, hero.Position.Y));
                    }

                    enemy.AttackCooldown += enemy.Stats.AttackInterval;
                }

                ClampReadyCooldown(ref enemy.AttackCooldown);
            }
        }

        // Golpe do herói: o crítico conta o bônus do Foco do caçador enquanto ele dura.
        private float RollHeroDamage(HeroState hero, float targetDefense, out bool isCritical)
        {
            float critChance = SkillSystem.HeroCritChance(hero, _world.Skills);
            isCritical = DamageFormula.RollCritical(critChance, _random.NextFloat());
            return DamageFormula.Calculate(hero.Stats.Attack, targetDefense, isCritical, hero.Stats.CritMultiplier);
        }

        // Intervalo entre os tiros do herói: menor durante o Foco do caçador.
        private float HeroAttackInterval(HeroState hero)
        {
            SkillState skills = _world.Skills;
            return skills.IsFocusActive
                ? SkillFormula.FocusAttackInterval(hero.Stats.AttackInterval, skills.FocusAttackSpeedBonus)
                : hero.Stats.AttackInterval;
        }

        private float RollDamage(in CombatStats attacker, float targetDefense, out bool isCritical)
        {
            isCritical = DamageFormula.RollCritical(attacker.CritChance, _random.NextFloat());
            return DamageFormula.Calculate(attacker.Attack, targetDefense, isCritical, attacker.CritMultiplier);
        }

        // Ataque pronto mas sem alvo não "guarda" golpes: a recarga para em zero.
        private static void ClampReadyCooldown(ref float cooldown)
        {
            if (cooldown < 0f)
            {
                cooldown = 0f;
            }
        }
    }
}
