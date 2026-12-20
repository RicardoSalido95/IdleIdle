using IdleIdle.Core.Enemies;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Progression
{
    /// <summary>
    /// Relógio da luta contra o chefe: se o tempo acaba, o chefe vai embora e a fase entra em modo
    /// treino. Regra em <c>docs/regras/chefes.md</c>.
    /// </summary>
    public sealed class BossSystem
    {
        private readonly GameWorld _world;
        private readonly GameEvents _events;

        /// <summary>Cria o sistema.</summary>
        public BossSystem(GameWorld world, GameEvents events)
        {
            _world = world;
            _events = events;
        }

        /// <summary>Desconta o tempo do chefe e resolve o fim do prazo.</summary>
        public void Tick(float deltaTime)
        {
            if (!_world.Stage.TickBossTimer(deltaTime))
            {
                return;
            }

            RemoveBoss();
            _world.Stage.FailBoss();
            _events.RaiseStageProgressChanged();
        }

        // O chefe sai sem morrer (sem recompensa). Os monstros comuns que estavam vivos continuam.
        private void RemoveBoss()
        {
            EnemyBuffer enemies = _world.Enemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (!enemies[i].IsBoss)
                {
                    continue;
                }

                int enemyId = enemies[i].Id;
                enemies.RemoveAt(i);
                _events.RaiseEnemyDespawned(new EnemyDespawnedEvent(enemyId));
            }
        }
    }
}
