using IdleIdle.Core.Achievements;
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
        /// Atributos de teste, valores redondos. Preço: todos menos a Defesa começam em 10 e dobram a
        /// cada ponto (10, 20, 40…); Defesa custa sempre 10 (crescimento 1, preço fixo).
        /// </summary>
        public static AttributeConfig Attributes() => new AttributeConfig
        {
            AttackGrowthPerStrength = 0.5f,
            HealthGrowthPerVitality = 0.1f,
            DefensePerPoint = 3f,
            AttackSpeedPerPoint = 0.1f,
            MaxAttacksPerSecond = 2f,
            CritChancePerPrecision = 0.1f,
            MaxCritChance = 0.5f,
            CritDamagePerPoint = 0.5f,
            LifeStealPerPoint = 0.1f,
            MaxLifeSteal = 0.5f,
            GoldBonusPerGreed = 0.5f,
            StrengthCost = Doubling(),
            VitalityCost = Doubling(),
            DefenseCost = new AttributeCostConfig { BaseCost = 10d, Growth = 1d },
            AttackSpeedCost = Doubling(),
            PrecisionCost = Doubling(),
            CritDamageCost = Doubling(),
            LifeStealCost = Doubling(),
            GreedCost = Doubling(),
        };

        /// <summary>Preço que começa em 10 e dobra a cada ponto.</summary>
        public static AttributeCostConfig Doubling() => new AttributeCostConfig { BaseCost = 10d, Growth = 2d };

        /// <summary>Ganho offline de teste: até 1 hora, metade do ganho ideal.</summary>
        public static OfflineConfig Offline() => new OfflineConfig { MaxOfflineHours = 1f, Efficiency = 0.5f, MinGapSeconds = 5f };

        /// <summary>Chefe de teste: 4× a vida, 2× o ataque, 10× a recompensa, 10 segundos de prazo.</summary>
        public static BossConfig Boss() => new BossConfig
        {
            HealthMultiplier = 4f,
            AttackMultiplier = 2f,
            RewardMultiplier = 10d,
            TimeLimitSeconds = 10f,
        };

        /// <summary>Renascer de teste: a partir da fase 5, 2 Almas lá, expoente 2, +10% por Alma.</summary>
        public static PrestigeConfig Prestige() => new PrestigeConfig
        {
            UnlockStage = 5,
            SoulsAtUnlock = 2d,
            SoulsExponent = 2d,
            BonusPerSoul = 0.1d,
        };

        /// <summary>Conquistas de teste: 1 abate (+10%), 1 chefe (+20%), fase 3 (+5%), nível 2 e 1 renascimento.</summary>
        public static AchievementConfig Achievements() => new AchievementConfig
        {
            Definitions = new[]
            {
                new AchievementDefinition { Kind = AchievementKind.MonstersDefeated, Target = 1d, Bonus = 0.1d },
                new AchievementDefinition { Kind = AchievementKind.BossesDefeated, Target = 1d, Bonus = 0.2d },
                new AchievementDefinition { Kind = AchievementKind.StageReached, Target = 3d, Bonus = 0.05d },
                new AchievementDefinition { Kind = AchievementKind.HeroLevel, Target = 2d, Bonus = 0.05d },
                new AchievementDefinition { Kind = AchievementKind.Rebirths, Target = 1d, Bonus = 0.1d },
            },
        };

        /// <summary>
        /// Habilidades de teste, valores redondos: todas liberadas no nível 1, recarga de 10 s, dano 2× o
        /// ataque, Chuva com raio 3, queimadura de 1× o ataque por segundo por 2 s em pulsos de 0,5 s,
        /// lentidão de 50% por 2 s e Foco de 4 s com +100% de velocidade e +50% de crítico.
        /// </summary>
        public static SkillConfig Skills() => new SkillConfig
        {
            ArrowRainUnlockLevel = 1, ArrowRainCooldown = 10f, ArrowRainDamageMultiplier = 2f, ArrowRainRadius = 3f,
            FireArrowUnlockLevel = 1, FireArrowCooldown = 10f, FireArrowDamageMultiplier = 2f,
            BurnDamagePerSecondMultiplier = 1f, BurnDuration = 2f, BurnTickInterval = 0.5f,
            FrostArrowUnlockLevel = 1, FrostArrowCooldown = 10f, FrostArrowDamageMultiplier = 2f,
            SlowFraction = 0.5f, SlowDuration = 2f,
            HunterFocusUnlockLevel = 1, HunterFocusCooldown = 10f, HunterFocusDuration = 4f,
            HunterFocusAttackSpeedBonus = 1f, HunterFocusCritChanceBonus = 0.5f,
        };

        /// <summary>Configuração completa de teste.</summary>
        /// <param name="achievements">Conquistas; nulo = nenhuma (os bônus não atrapalham as contas dos outros testes).</param>
        /// <param name="skills">Habilidades; nulo = desligadas (não mexem no combate dos outros testes).</param>
        /// <param name="enemyVariety">Tipos de monstro; nulo = nenhum (o tipo só muda a aparência).</param>
        /// <summary>
        /// Passivas de teste: liberam nos níveis 2, 3 e 4, até 4 pontos, +25% por ponto (4 pontos = sempre),
        /// dano ×0,5 (Tiro múltiplo e Ricochete) e ×0,7 (perfurante), alcance 3, até 2 quiques, preço 10 dobrando.
        /// </summary>
        public static PassiveConfig Passives() => new PassiveConfig
        {
            MultiShot = new PassiveSkillConfig { UnlockLevel = 2, MaxRank = 4, ChancePerRank = 0.25f, DamageFactor = 0.5f, Cost = Doubling() },
            Piercing = new PassiveSkillConfig { UnlockLevel = 3, MaxRank = 4, ChancePerRank = 0.25f, DamageFactor = 0.7f, Cost = Doubling() },
            Ricochet = new PassiveSkillConfig { UnlockLevel = 4, MaxRank = 4, ChancePerRank = 0.25f, DamageFactor = 0.5f, Cost = Doubling() },
            PierceReach = 3f,
            RicochetRadius = 3f,
            MaxRicochets = 2,
        };

        public static GameConfig Game(
            HeroConfig? hero = null,
            EnemyConfig? enemy = null,
            StageConfig? stage = null,
            AttributeConfig? attributes = null,
            OfflineConfig? offline = null,
            BossConfig? boss = null,
            PrestigeConfig? prestige = null,
            AchievementConfig? achievements = null,
            SkillConfig? skills = null,
            EnemyVarietyConfig? enemyVariety = null,
            PassiveConfig? passives = null)
        {
            return new GameConfig(
                new SimulationConfig { TicksPerSecond = 20, MaxTicksPerFrame = 5 },
                hero ?? Hero(),
                enemy ?? Enemy(),
                stage ?? Stage(),
                offline ?? Offline(),
                attributes ?? Attributes(),
                boss ?? Boss(),
                prestige ?? Prestige(),
                achievements ?? new AchievementConfig { Definitions = new AchievementDefinition[0] },
                skills ?? default,
                enemyVariety ?? default,
                passives ?? default);
        }
    }
}
