using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Skills
{
    /// <summary>
    /// Passa o tempo dos efeitos nos monstros: a queimadura tira vida em pulsos e a lentidão acaba
    /// sozinha. Roda depois das flechas e antes das mortes, então quem morre queimado é resolvido no
    /// mesmo tick. Regra em <c>docs/regras/habilidades.md</c>.
    /// </summary>
    public sealed class StatusEffectSystem
    {
        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly SkillConfig _config;

        /// <summary>Cria o sistema de efeitos.</summary>
        public StatusEffectSystem(GameWorld world, GameEvents events, in SkillConfig config)
        {
            _world = world;
            _events = events;
            _config = config;
        }

        /// <summary>Avança os efeitos de todos os monstros um tick.</summary>
        public void Tick(float deltaTime)
        {
            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (enemy.IsSlowed)
                {
                    enemy.SlowRemaining = enemy.SlowRemaining > deltaTime ? enemy.SlowRemaining - deltaTime : 0f;
                }

                if (enemy.IsBurning)
                {
                    Burn(ref enemy, deltaTime);
                }
            }
        }

        // Pulsos em vez de dano contínuo: cada pulso vira um número na tela, e um número por tick
        // (20 por segundo) seria ilegível. O último pulso entra quando a queimadura acaba.
        private void Burn(ref EnemyState enemy, float deltaTime)
        {
            float interval = _config.BurnTickInterval > 0f ? _config.BurnTickInterval : deltaTime;
            float elapsed = enemy.BurnRemaining < deltaTime ? enemy.BurnRemaining : deltaTime;
            enemy.BurnRemaining -= elapsed;
            enemy.BurnTickTimer -= elapsed;

            while (enemy.BurnTickTimer <= 0f && enemy.IsAlive)
            {
                Pulse(ref enemy, interval);
                enemy.BurnTickTimer += interval;
            }

            if (enemy.BurnRemaining <= 0f)
            {
                enemy.BurnRemaining = 0f;
                enemy.BurnDamagePerSecond = 0f;
            }
        }

        private void Pulse(ref EnemyState enemy, float interval)
        {
            float damage = SkillFormula.BurnTickDamage(enemy.BurnDamagePerSecond, interval);
            if (!(damage > 0f))
            {
                return;
            }

            enemy.Health -= damage;
            _events.RaiseEnemyHit(new EnemyHitEvent(enemy.Id, damage, false, enemy.Position.X, enemy.Position.Y, isBurn: true));
        }
    }
}
