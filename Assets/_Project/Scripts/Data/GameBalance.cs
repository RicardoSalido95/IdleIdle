using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;
using UnityEngine;

namespace IdleIdle.Data
{
    /// <summary>
    /// Asset com todo o balanceamento do jogo, editável no Inspector sem mexer em código.
    /// Criar em: Assets &gt; Create &gt; IdleIdle &gt; Game Balance (guardar em <c>Assets/_Project/Data</c>).
    /// </summary>
    /// <remarks>
    /// Os valores iniciais abaixo são o ponto de partida do balanceamento e estão explicados em
    /// <c>docs/regras/</c>. Ao mudar um valor de propósito, atualizar o documento da regra.
    /// </remarks>
    [CreateAssetMenu(fileName = "GameBalance", menuName = "IdleIdle/Game Balance")]
    public sealed class GameBalance : ScriptableObject
    {
        // Mínimo para contagens que não podem ser zero (ticks, inimigos, abates).
        private const int MinimumCount = 1;

        [SerializeField]
        private SimulationConfig _simulation = new SimulationConfig
        {
            TicksPerSecond = 30,
            MaxTicksPerFrame = 10,
        };

        [SerializeField]
        private HeroConfig _hero = new HeroConfig
        {
            BaseStats = new CombatStats
            {
                MaxHealth = 100f,
                Attack = 10f,
                AttacksPerSecond = 1f,
                AttackRange = 5.5f,
                MoveSpeed = 2.5f,
                Defense = 0f,
                CritChance = 0.05f,
                CritMultiplier = 2f,
            },
            AttackPerLevel = 2f,
            HealthPerLevel = 10f,
            LevelUpBaseCost = 10d,
            LevelUpCostGrowth = 1.15d,
            ProjectileSpeed = 16f,
        };

        [SerializeField]
        private EnemyConfig _enemy = new EnemyConfig
        {
            BaseStats = new CombatStats
            {
                MaxHealth = 30f,
                Attack = 4f,
                AttacksPerSecond = 0.8f,
                AttackRange = 2f,
                MoveSpeed = 1.6f,
                Defense = 0f,
                CritChance = 0f,
                CritMultiplier = 1f,
            },
            HealthGrowthPerStage = 1.15f,
            AttackGrowthPerStage = 1.1f,
            BaseGoldReward = 2d,
            GoldGrowthPerStage = 1.12d,
            KindCount = 6,
        };

        [SerializeField]
        private StageConfig _stage = new StageConfig
        {
            KillsToAdvance = 10,
            MaxAliveEnemies = 5,
            SpawnIntervalSeconds = 1.5f,
            SpawnDistance = 8.5f,
            SpawnSpread = 2f,
            StagesPerBiome = 5,
        };

        [SerializeField]
        private AttributeConfig _attributes = new AttributeConfig
        {
            PointsPerLevel = 3,
            AttackPerStrength = 1.5f,
            HealthPerVitality = 12f,
            DefensePerPoint = 4f,
            AttackSpeedPerPoint = 0.04f,
            MaxAttacksPerSecond = 5f,
        };

        [SerializeField]
        private OfflineConfig _offline = new OfflineConfig
        {
            MaxOfflineHours = 8f,
            Efficiency = 0.5f,
            MinGapSeconds = 5f,
        };

        /// <summary>Converte o asset na configuração que o Core usa.</summary>
        public GameConfig ToConfig()
        {
            return new GameConfig(_simulation, _hero, _enemy, _stage, _offline, _attributes);
        }

        // Impede no Inspector valores que travariam a simulação (divisão por zero, buffer vazio).
        private void OnValidate()
        {
            _simulation.TicksPerSecond = Mathf.Max(MinimumCount, _simulation.TicksPerSecond);
            _simulation.MaxTicksPerFrame = Mathf.Max(MinimumCount, _simulation.MaxTicksPerFrame);
            _stage.MaxAliveEnemies = Mathf.Max(MinimumCount, _stage.MaxAliveEnemies);
            _stage.KillsToAdvance = Mathf.Max(MinimumCount, _stage.KillsToAdvance);
            _stage.StagesPerBiome = Mathf.Max(MinimumCount, _stage.StagesPerBiome);
            _enemy.KindCount = Mathf.Max(MinimumCount, _enemy.KindCount);
            _attributes.PointsPerLevel = Mathf.Max(0, _attributes.PointsPerLevel);
            _hero.ProjectileSpeed = Mathf.Max(0f, _hero.ProjectileSpeed);
            _offline.Efficiency = Mathf.Clamp01(_offline.Efficiency);
            _offline.MinGapSeconds = Mathf.Max(MinimumCount, _offline.MinGapSeconds);
            _hero.BaseStats.CritChance = Mathf.Clamp01(_hero.BaseStats.CritChance);
            _enemy.BaseStats.CritChance = Mathf.Clamp01(_enemy.BaseStats.CritChance);
        }
    }
}
