using IdleIdle.Core.Common;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Ataques: recarga, alvo, alcance e aplicação do dano (herói → inimigo e inimigo → herói).
    /// Só tira vida; quem trata a morte é o <see cref="DeathSystem"/>. Regra em <c>docs/regras/combate.md</c>.
    /// </summary>
    public sealed class CombatSystem
    {
        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly DeterministicRandom _random;

        /// <summary>Cria o sistema de combate.</summary>
        public CombatSystem(GameWorld world, GameEvents events, DeterministicRandom random)
        {
            _world = world;
            _events = events;
            _random = random;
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
            int targetIndex = EnemyQueries.FindNearestAlive(enemies, hero.Position);
            if (targetIndex == EnemyQueries.NoEnemy
                || !CombatRules.IsInRange(hero.Position, enemies[targetIndex].Position, hero.Stats.AttackRange))
            {
                ClampReadyCooldown(ref hero.AttackCooldown);
                return;
            }

            ref EnemyState target = ref enemies[targetIndex];

            // Laço em vez de if: com mais ataques por segundo do que ticks por segundo, o herói
            // ataca mais de uma vez no mesmo tick e não perde golpes.
            while (hero.AttackCooldown <= 0f && target.IsAlive)
            {
                float damage = RollDamage(hero.Stats, target.Stats.Defense, out bool isCritical);
                target.Health -= damage;
                _events.RaiseEnemyHit(new EnemyHitEvent(target.Id, damage, isCritical));
                hero.AttackCooldown += hero.Stats.AttackInterval;
            }

            ClampReadyCooldown(ref hero.AttackCooldown);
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

                enemy.AttackCooldown -= deltaTime;
                if (!CombatRules.IsInRange(enemy.Position, hero.Position, enemy.Stats.AttackRange))
                {
                    ClampReadyCooldown(ref enemy.AttackCooldown);
                    continue;
                }

                while (enemy.AttackCooldown <= 0f && hero.IsAlive)
                {
                    float damage = RollDamage(enemy.Stats, hero.Stats.Defense, out bool isCritical);
                    hero.Health -= damage;
                    _events.RaiseHeroHit(new HeroHitEvent(enemy.Id, damage, isCritical));
                    enemy.AttackCooldown += enemy.Stats.AttackInterval;
                }

                ClampReadyCooldown(ref enemy.AttackCooldown);
            }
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
