using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Tests
{
    /// <summary>
    /// Configurações previsíveis para os testes: sem crítico e com números redondos, para que o
    /// resultado esperado possa ser calculado de cabeça. Cada teste ajusta só o que precisa.
    /// </summary>
    public static class TestConfigs
    {
        /// <summary>Atributos do herói de teste.</summary>
        public static CombatStats HeroStats() => new CombatStats
        {
            MaxHealth = 100f,
            Attack = 10f,
            AttacksPerSecond = 1f,
            AttackRange = 1f,
            MoveSpeed = 2f,
            Defense = 0f,
            CritChance = 0f,
            CritMultiplier = 2f,
        };

        /// <summary>Atributos do inimigo de teste.</summary>
        public static CombatStats EnemyStats() => new CombatStats
        {
            MaxHealth = 20f,
            Attack = 5f,
            AttacksPerSecond = 1f,
            AttackRange = 1f,
            MoveSpeed = 1f,
            Defense = 0f,
            CritChance = 0f,
            CritMultiplier = 1f,
        };

        /// <summary>Herói de teste.</summary>
        public static HeroConfig Hero(CombatStats? stats = null) => new HeroConfig
        {
            BaseStats = stats ?? HeroStats(),
            ExperienceBaseRequired = 10d,
            ExperienceGrowth = 2d,
            AttackBonusPerLevel = 0.1f,
            HealthBonusPerLevel = 0.1f,
            ProjectileSpeed = 0f, // golpe instantâneo: testes de combate não dependem do voo da flecha
        };

        /// <summary>Inimigo de teste.</summary>
        public static EnemyConfig Enemy(CombatStats? stats = null) => new EnemyConfig
        {
            BaseStats = stats ?? EnemyStats(),
            HealthGrowthPerStage = 2f,
            AttackGrowthPerStage = 2f,
            BaseGoldReward = 5d,
            GoldGrowthPerStage = 2d,
            BaseExperienceReward = 4d,
            ExperienceGrowthPerStage = 2d,
            KindCount = 1,
        };

        /// <summary>Fases de teste.</summary>
        public static StageConfig Stage(int killsToAdvance = 3, int maxAlive = 3) => new StageConfig
        {
            KillsToAdvance = killsToAdvance,
            MaxAliveEnemies = maxAlive,
            SpawnIntervalSeconds = 0.5f,
            SpawnDistance = 3f,
            SpawnSpread = 0f,
            StagesPerBiome = 2,
        };

        /// <summary>
        /// Atributos de teste, valores redondos. Preço: Força, Vida e Velocidade começam em 10 e dobram a
        /// cada ponto (10, 20, 40…); Defesa custa sempre 10 (crescimento 1, preço fixo).
        /// </summary>
        public static AttributeConfig Attributes() => new AttributeConfig
        {
            AttackGrowthPerStrength = 0.5f,
            HealthGrowthPerVitality = 0.1f,
            DefensePerPoint = 3f,
            AttackSpeedPerPoint = 0.1f,
            MaxAttacksPerSecond = 2f,
            StrengthCost = Doubling(),
            VitalityCost = Doubling(),
            DefenseCost = new AttributeCostConfig { BaseCost = 10d, Growth = 1d },
            AttackSpeedCost = Doubling(),
        };

        /// <summary>Preço que começa em 10 e dobra a cada ponto.</summary>
        public static AttributeCostConfig Doubling() => new AttributeCostConfig { BaseCost = 10d, Growth = 2d };

        /// <summary>Configuração completa de teste.</summary>
        public static GameConfig Game(
            HeroConfig? hero = null,
            EnemyConfig? enemy = null,
            StageConfig? stage = null,
            AttributeConfig? attributes = null)
        {
            return new GameConfig(
                new SimulationConfig { TicksPerSecond = 20, MaxTicksPerFrame = 5 },
                hero ?? Hero(),
                enemy ?? Enemy(),
                stage ?? Stage(),
                new OfflineConfig { MaxOfflineHours = 1f, Efficiency = 0.5f, MinGapSeconds = 5f },
                attributes ?? Attributes());
        }
    }
}
