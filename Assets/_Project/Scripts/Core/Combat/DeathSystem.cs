using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Resolve as mortes depois do combate: recompensa e remoção dos inimigos derrotados,
    /// e reinício da fase quando o herói cai. Regras em <c>docs/regras/inimigos.md</c> e
    /// <c>docs/regras/progressao.md</c>.
    /// </summary>
    public sealed class DeathSystem
    {
        private readonly GameConfig _config;
        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly HeroProgression _progression;

        /// <summary>Cria o sistema de mortes. O XP de cada abate vai para <paramref name="progression"/>.</summary>
        public DeathSystem(GameConfig config, GameWorld world, GameEvents events, HeroProgression progression)
        {
            _config = config;
            _world = world;
            _events = events;
            _progression = progression;
        }

        /// <summary>Resolve as mortes do tick.</summary>
        public void Tick()
        {
            ResolveEnemyDeaths();
            if (!_world.Hero.IsAlive)
            {
                ResolveHeroDefeat();
            }
        }

        private void ResolveEnemyDeaths()
        {
            EnemyBuffer enemies = _world.Enemies;

            // De trás para frente: RemoveAt traz o último item para o índice removido,
            // e o último já foi visitado.
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                ref EnemyState enemy = ref enemies[i];
                if (enemy.IsAlive)
                {
                    continue;
                }

                // Copia antes de remover: depois do RemoveAt a referência aponta para outro inimigo.
                int enemyId = enemy.Id;
                double gold = enemy.GoldReward;
                double experience = enemy.ExperienceReward;
                float x = enemy.Position.X;
                float y = enemy.Position.Y;
                enemies.RemoveAt(i);

                _world.Wallet.Add(gold);
                // Morte antes do XP: a tela solta o "+X XP" do monstro e depois a barra (e o nível) mudam.
                _events.RaiseEnemyDied(new EnemyDiedEvent(enemyId, gold, experience, x, y));
                _progression.AddExperience(experience);

                if (_world.Stage.RegisterKill(_config.Stage.KillsToAdvance))
                {
                    _events.RaiseStageChanged(_world.Stage.Number);
                }
            }
        }

        // O herói caiu: a fase recomeça do zero (mesma fase, abates zerados, inimigos removidos).
        private void ResolveHeroDefeat()
        {
            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                _events.RaiseEnemyDespawned(new EnemyDespawnedEvent(enemies[i].Id));
            }

            enemies.Clear();
            _world.Stage.ResetKills();

            HeroState hero = _world.Hero;
            hero.RestoreFullHealth();
            hero.AttackCooldown = 0f;
            _events.RaiseHeroDefeated();
        }
    }
}
