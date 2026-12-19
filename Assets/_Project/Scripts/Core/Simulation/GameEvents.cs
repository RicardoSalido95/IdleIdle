using System;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Tudo o que a simulação avisa para fora. É a única "saída" do Core:
    /// Presentation (boneco, inimigos, efeitos) e UI (HUD) se inscrevem aqui para reagir.
    /// </summary>
    /// <remarks>
    /// Só o Core dispara (os métodos <c>Raise</c> são <c>internal</c>). Os eventos são disparados
    /// dentro do tick, então quem escuta deve ser rápido e não alocar memória.
    /// </remarks>
    public sealed class GameEvents
    {
        /// <summary>Um inimigo nasceu.</summary>
        public event Action<EnemySpawnedEvent> EnemySpawned;

        /// <summary>O herói acertou um inimigo.</summary>
        public event Action<EnemyHitEvent> EnemyHit;

        /// <summary>Um inimigo foi derrotado.</summary>
        public event Action<EnemyDiedEvent> EnemyDied;

        /// <summary>Um inimigo saiu do mundo sem ser derrotado.</summary>
        public event Action<EnemyDespawnedEvent> EnemyDespawned;

        /// <summary>Um inimigo acertou o herói.</summary>
        public event Action<HeroHitEvent> HeroHit;

        /// <summary>O herói caiu (vida chegou a zero) e a fase recomeçou.</summary>
        public event Action HeroDefeated;

        /// <summary>O ouro mudou. Recebe o total atual.</summary>
        public event Action<double> GoldChanged;

        /// <summary>A fase mudou. Recebe o número da fase atual.</summary>
        public event Action<int> StageChanged;

        /// <summary>O nível do herói mudou. Recebe o nível atual.</summary>
        public event Action<int> HeroLevelChanged;

        internal void RaiseEnemySpawned(EnemySpawnedEvent data) => EnemySpawned?.Invoke(data);

        internal void RaiseEnemyHit(EnemyHitEvent data) => EnemyHit?.Invoke(data);

        internal void RaiseEnemyDied(EnemyDiedEvent data) => EnemyDied?.Invoke(data);

        internal void RaiseEnemyDespawned(EnemyDespawnedEvent data) => EnemyDespawned?.Invoke(data);

        internal void RaiseHeroHit(HeroHitEvent data) => HeroHit?.Invoke(data);

        internal void RaiseHeroDefeated() => HeroDefeated?.Invoke();

        internal void RaiseGoldChanged(double gold) => GoldChanged?.Invoke(gold);

        internal void RaiseStageChanged(int stage) => StageChanged?.Invoke(stage);

        internal void RaiseHeroLevelChanged(int level) => HeroLevelChanged?.Invoke(level);
    }
}
