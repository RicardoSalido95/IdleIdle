using IdleIdle.Core.Achievements;
using IdleIdle.Core.Config;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Stats;

namespace IdleIdle.Tests.Stress
{
    /// <summary>
    /// Configuração e ajudas dos testes de estresse. Diferente de <see cref="TestConfigs"/>, que usa
    /// números redondos, aqui os valores copiam o <c>GameBalance.asset</c> do jogo: o objetivo é ver
    /// como o balanceamento de verdade se comporta depois de muito tempo e com números gigantes.
    /// </summary>
    /// <remarks>
    /// Se o <c>GameBalance.asset</c> mudar muito, atualizar estes valores (os testes continuam
    /// passando com outros números, mas deixam de medir o jogo real).
    /// </remarks>
    public static class StressConfigs
    {
        /// <summary>Ticks por segundo do jogo (igual ao asset).</summary>
        public const int TicksPerSecond = 30;

        /// <summary>Segundos em uma hora, para converter horas de jogo em ticks.</summary>
        public const int SecondsPerHour = 3600;

        /// <summary>Semente fixa: o mesmo teste sempre roda a mesma partida.</summary>
        public const uint Seed = 12345u;

        /// <summary>Duração de um tick, em segundos.</summary>
        public const float TickSeconds = 1f / TicksPerSecond;

        /// <summary>Balanceamento igual ao do jogo.</summary>
        public static GameConfig Production() => new GameConfig(
            new SimulationConfig { TicksPerSecond = TicksPerSecond, MaxTicksPerFrame = 10 },
            new HeroConfig
            {
                BaseStats = new CombatStats
                {
                    MaxHealth = 100f, Attack = 10f, AttacksPerSecond = 1f, AttackRange = 5.5f,
                    MoveSpeed = 2.5f, Defense = 0f, CritChance = 0.05f, CritMultiplier = 2f,
                },
                ExperienceBaseRequired = 10d,
                ExperienceGrowth = 1.25d,
                AttackBonusPerLevel = 0.02f,
                HealthBonusPerLevel = 0.02f,
                ProjectileSpeed = 14f,
            },
            new EnemyConfig
            {
                BaseStats = new CombatStats
                {
                    MaxHealth = 20f, Attack = 2f, AttacksPerSecond = 0.8f, AttackRange = 2f,
                    MoveSpeed = 1.6f, Defense = 0f, CritChance = 0f, CritMultiplier = 1f,
                },
                HealthGrowthPerStage = 1.17f,
                AttackGrowthPerStage = 1.1f,
                BaseGoldReward = 1d,
                GoldGrowthPerStage = 1.12d,
                BaseExperienceReward = 2d,
                ExperienceGrowthPerStage = 1.1d,
                KindCount = 6,
                EarlyStagesEnd = 8,
                EarlyStageWeakness = 0.4f,
            },
            new StageConfig
            {
                KillsToAdvance = 10, MaxAliveEnemies = 5, SpawnIntervalSeconds = 1.5f,
                SpawnDistance = 8.5f, SpawnSpread = 2f, StagesPerBiome = 5,
            },
            new OfflineConfig { MaxOfflineHours = 8f, Efficiency = 0.5f, MinGapSeconds = 5f },
            new AttributeConfig
            {
                AttackGrowthPerStrength = 0.07f,
                HealthGrowthPerVitality = 0.1f,
                DefensePerPoint = 4f,
                AttackSpeedPerPoint = 0.04f,
                MaxAttacksPerSecond = 5f,
                CritChancePerPrecision = 0.005f,
                MaxCritChance = 0.6f,
                CritDamagePerPoint = 0.1f,
                LifeStealPerPoint = 0.004f,
                MaxLifeSteal = 0.25f,
                GoldBonusPerGreed = 0.05f,
                StrengthCost = new AttributeCostConfig { BaseCost = 10d, Growth = 1.13d },
                VitalityCost = new AttributeCostConfig { BaseCost = 10d, Growth = 1.13d },
                DefenseCost = new AttributeCostConfig { BaseCost = 8d, Growth = 1.14d },
                AttackSpeedCost = new AttributeCostConfig { BaseCost = 12d, Growth = 1.18d },
                PrecisionCost = new AttributeCostConfig { BaseCost = 25d, Growth = 1.2d },
                CritDamageCost = new AttributeCostConfig { BaseCost = 25d, Growth = 1.2d },
                LifeStealCost = new AttributeCostConfig { BaseCost = 30d, Growth = 1.2d },
                GreedCost = new AttributeCostConfig { BaseCost = 50d, Growth = 1.25d },
            },
            new BossConfig { HealthMultiplier = 6f, AttackMultiplier = 1.5f, RewardMultiplier = 5d, TimeLimitSeconds = 30f },
            new PrestigeConfig { UnlockStage = 25, SoulsAtUnlock = 3d, SoulsExponent = 2d, BonusPerSoul = 0.1d },
            ProductionAchievements(),
            ProductionSkills(),
            ProductionEnemyVariety(),
            ProductionPassives());

        /// <summary>Passivas iguais às do jogo (Tiro múltiplo no 10, perfurante no 20, Ricochete no 30).</summary>
        public static PassiveConfig ProductionPassives() => new PassiveConfig
        {
            MultiShot = new PassiveSkillConfig { UnlockLevel = 10, MaxRank = 20, ChancePerRank = 0.025f, DamageFactor = 0.5f, Cost = new AttributeCostConfig { BaseCost = 150d, Growth = 1.6d } },
            Piercing = new PassiveSkillConfig { UnlockLevel = 20, MaxRank = 20, ChancePerRank = 0.025f, DamageFactor = 0.6f, Cost = new AttributeCostConfig { BaseCost = 400d, Growth = 1.6d } },
            Ricochet = new PassiveSkillConfig { UnlockLevel = 30, MaxRank = 20, ChancePerRank = 0.025f, DamageFactor = 0.5f, Cost = new AttributeCostConfig { BaseCost = 1000d, Growth = 1.6d } },
            PierceReach = 3f,
            RicochetRadius = 3.5f,
            MaxRicochets = 2,
        };

        /// <summary>Tipos de monstro iguais aos do jogo (comum, tanque, rápido, atirador).</summary>
        public static EnemyVarietyConfig ProductionEnemyVariety() => new EnemyVarietyConfig
        {
            Kinds = new[]
            {
                new EnemyKindConfig { SpawnWeight = 4f, FirstStage = 1, HealthMultiplier = 1f, AttackMultiplier = 1f, MoveSpeedMultiplier = 1f, AttackSpeedMultiplier = 1f, RewardMultiplier = 1d },
                new EnemyKindConfig { SpawnWeight = 2f, FirstStage = 5, HealthMultiplier = 2.5f, AttackMultiplier = 1.3f, MoveSpeedMultiplier = 0.6f, AttackSpeedMultiplier = 0.7f, RewardMultiplier = 2d },
                new EnemyKindConfig { SpawnWeight = 2f, FirstStage = 10, HealthMultiplier = 0.6f, AttackMultiplier = 0.7f, MoveSpeedMultiplier = 2f, AttackSpeedMultiplier = 1.6f, RewardMultiplier = 0.8d },
                new EnemyKindConfig { SpawnWeight = 2f, FirstStage = 15, HealthMultiplier = 0.7f, AttackMultiplier = 0.9f, MoveSpeedMultiplier = 0.9f, AttackSpeedMultiplier = 0.8f, AttackRange = 4.5f, ProjectileSpeed = 9f, RewardMultiplier = 1.3d },
            },
        };

        /// <summary>Habilidades iguais às do jogo.</summary>
        public static SkillConfig ProductionSkills() => new SkillConfig
        {
                ArrowRainUnlockLevel = 3,
                ArrowRainCooldown = 15f,
                ArrowRainDamageMultiplier = 1.2f,
                ArrowRainRadius = 2.5f,
                FireArrowUnlockLevel = 6,
                FireArrowCooldown = 12f,
                FireArrowDamageMultiplier = 1.5f,
                BurnDamagePerSecondMultiplier = 0.3f,
                BurnDuration = 4f,
                BurnTickInterval = 0.5f,
                FrostArrowUnlockLevel = 10,
                FrostArrowCooldown = 16f,
                FrostArrowDamageMultiplier = 1.2f,
                SlowFraction = 0.5f,
                SlowDuration = 4f,
                HunterFocusUnlockLevel = 15,
                HunterFocusCooldown = 40f,
                HunterFocusDuration = 6f,
                HunterFocusAttackSpeedBonus = 0.5f,
                HunterFocusCritChanceBonus = 0.2f,
        };

        /// <summary>Conquistas iguais às do jogo.</summary>
        public static AchievementConfig ProductionAchievements() => new AchievementConfig
        {
            Definitions = new[]
            {
                Achievement(AchievementKind.MonstersDefeated, 100d, 0.02d),
                Achievement(AchievementKind.MonstersDefeated, 1000d, 0.03d),
                Achievement(AchievementKind.MonstersDefeated, 10000d, 0.05d),
                Achievement(AchievementKind.MonstersDefeated, 100000d, 0.1d),
                Achievement(AchievementKind.BossesDefeated, 1d, 0.02d),
                Achievement(AchievementKind.BossesDefeated, 10d, 0.03d),
                Achievement(AchievementKind.BossesDefeated, 50d, 0.05d),
                Achievement(AchievementKind.BossesDefeated, 200d, 0.1d),
                Achievement(AchievementKind.StageReached, 10d, 0.02d),
                Achievement(AchievementKind.StageReached, 25d, 0.03d),
                Achievement(AchievementKind.StageReached, 50d, 0.05d),
                Achievement(AchievementKind.StageReached, 100d, 0.1d),
                Achievement(AchievementKind.HeroLevel, 10d, 0.02d),
                Achievement(AchievementKind.HeroLevel, 25d, 0.03d),
                Achievement(AchievementKind.HeroLevel, 50d, 0.05d),
                Achievement(AchievementKind.HeroLevel, 100d, 0.1d),
                Achievement(AchievementKind.Rebirths, 1d, 0.05d),
                Achievement(AchievementKind.Rebirths, 5d, 0.1d),
                Achievement(AchievementKind.Rebirths, 20d, 0.2d),
            },
        };

        private static AchievementDefinition Achievement(AchievementKind kind, double target, double bonus)
        {
            return new AchievementDefinition { Kind = kind, Target = target, Bonus = bonus };
        }

        /// <summary>Ticks equivalentes a <paramref name="hours"/> horas de jogo.</summary>
        public static long TicksFor(double hours) => (long)(hours * SecondsPerHour * TicksPerSecond);

        /// <summary>
        /// Simulação com o balanceamento do jogo, já na fase e com os pontos informados
        /// (ordem: Força, Vida, Defesa, Velocidade de ataque).
        /// </summary>
        public static GameSimulation Simulation(int stage = 1, int[] points = null, double gold = 0d)
        {
            var simulation = new GameSimulation(Production(), Seed);
            simulation.Restore(new GameSnapshot(1, stage, gold, points, 0d));
            return simulation;
        }

        /// <summary>Roda <paramref name="ticks"/> ticks seguidos.</summary>
        public static void Run(GameSimulation simulation, long ticks)
        {
            for (long i = 0; i < ticks; i++)
            {
                simulation.Tick(TickSeconds);
            }
        }
    }
}
