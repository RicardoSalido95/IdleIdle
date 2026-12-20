using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Progression;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Resolve as mortes depois do combate: recompensa e remoção dos inimigos derrotados (o chefe
    /// avança a fase) e o que acontece quando o herói cai (chefe vence ou a fase recomeça).
    /// Regras em <c>docs/regras/inimigos.md</c>, <c>docs/regras/progressao.md</c> e <c>docs/regras/chefes.md</c>.
    /// </summary>
    public sealed class DeathSystem
    {
        private readonly GameConfig _config;
        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly HeroProgression _progression;
        private readonly EnemyShotSystem _enemyShots;

        /// <summary>Cria o sistema de mortes. O XP de cada abate vai para <paramref name="progression"/>.</summary>
        /// <param name="enemyShots">Projéteis dos monstros, cancelados quando o herói cai. Nulo = sem atiradores.</param>
        public DeathSystem(GameConfig config, GameWorld world, GameEvents events, HeroProgression progression, EnemyShotSystem enemyShots = null)
        {
            _enemyShots = enemyShots;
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
                bool isBoss = enemy.IsBoss;
                float x = enemy.Position.X;
                float y = enemy.Position.Y;
                enemies.RemoveAt(i);

                _world.Wallet.Add(gold);
                // Morte antes do XP: a tela solta o "+X XP" do monstro e depois a barra (e o nível) mudam.
                _events.RaiseEnemyDied(new EnemyDiedEvent(enemyId, gold, experience, x, y, isBoss));
                _progression.AddExperience(experience);
                _world.Lifetime.AddMonsters(1d);

                if (isBoss)
                {
                    ResolveBossDefeat();
                }
                else if (_world.Stage.RegisterKill(_config.Stage.KillsToAdvance))
                {
                    _events.RaiseStageProgressChanged();
                }
            }
        }

        private void ResolveBossDefeat()
        {
            StageProgress stage = _world.Stage;
            _world.Lifetime.AddBoss();
            if (stage.CompleteBoss())
            {
                _world.Lifetime.ReachStage(stage.Number);
                _events.RaiseStageChanged(stage.Number);
            }

            _events.RaiseStageProgressChanged();
        }

        // O herói caiu: todos os inimigos (e os projéteis deles) saem e a vida enche. Se era a luta contra o chefe, o chefe
        // vence e a fase entra em treino; se caiu para monstros comuns, os abates da fase zeram e ele
        // tenta de novo (o ouro e o XP ganhos ficam, e compram mais força).
        private void ResolveHeroDefeat()
        {
            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                _events.RaiseEnemyDespawned(new EnemyDespawnedEvent(enemies[i].Id));
            }

            enemies.Clear();
            _enemyShots?.CancelAll();

            StageProgress stage = _world.Stage;
            if (stage.IsBossFight)
            {
                stage.FailBoss();
            }
            else
            {
                stage.ResetKills();
            }

            HeroState hero = _world.Hero;
            hero.RestoreFullHealth();
            hero.AttackCooldown = 0f;
            _events.RaiseHeroDefeated();
            _events.RaiseStageProgressChanged();
        }
    }
}
