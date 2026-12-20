using IdleIdle.Core.Achievements;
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

        // Chefe nunca mais fraco que o monstro comum da fase.
        private const float MinimumBossMultiplier = 1f;

        // Teto da lentidão do gelo: o monstro nunca fica parado de vez.
        private const float MaxSlowFraction = 0.9f;
        private const float MaxEarlyStageWeakness = 0.9f; // 100% deixaria o monstro da fase 1 com vida zero

        // Menor intervalo entre pulsos da queimadura, em segundos.
        private const float MinBurnTickInterval = 0.1f;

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
            ExperienceBaseRequired = 10d,
            ExperienceGrowth = 1.25d,
            AttackBonusPerLevel = 0.02f,
            HealthBonusPerLevel = 0.02f,
            ProjectileSpeed = 16f,
        };

        [SerializeField]
        private EnemyConfig _enemy = new EnemyConfig
        {
            BaseStats = new CombatStats
            {
                MaxHealth = 20f,
                Attack = 2f,
                AttacksPerSecond = 0.8f,
                AttackRange = 2f,
                MoveSpeed = 1.6f,
                Defense = 0f,
                CritChance = 0f,
                CritMultiplier = 1f,
            },
            HealthGrowthPerStage = 1.17f,
            AttackGrowthPerStage = 1.1f,
            BaseGoldReward = 1d,
            GoldGrowthPerStage = 1.12d,
            BaseExperienceReward = 2d,
            ExperienceGrowthPerStage = 1.1d,
            KindCount = 3,
            EarlyStagesEnd = 8,
            EarlyStageWeakness = 0.4f,
        };

        // Tipos de monstro, na ordem de EnemyKind (comum, tanque, rápido, atirador). Ver docs/regras/inimigos.md.
        [SerializeField]
        private EnemyVarietyConfig _enemyVariety = new EnemyVarietyConfig
        {
            Kinds = new[]
            {
                // Comum (Orc): o monstro base da fase.
                Kind(weight: 4f, firstStage: 1, health: 1f, attack: 1f, moveSpeed: 1f, attackSpeed: 1f, range: 0f, projectileSpeed: 0f, reward: 1d),
                // Tanque (Ogro): 2,5× a vida, lento, bate forte e devagar, vale o dobro.
                Kind(weight: 2f, firstStage: 5, health: 2.5f, attack: 1.3f, moveSpeed: 0.6f, attackSpeed: 0.7f, range: 0f, projectileSpeed: 0f, reward: 2d),
                // Rápido (Goblin): pouca vida, corre o dobro e ataca 60% mais rápido.
                Kind(weight: 2f, firstStage: 10, health: 0.6f, attack: 0.7f, moveSpeed: 2f, attackSpeed: 1.6f, range: 0f, projectileSpeed: 0f, reward: 0.8d),
                // Atirador (Orc lançador): fica a 4,5 unidades e arremessa projéteis.
                Kind(weight: 2f, firstStage: 15, health: 0.7f, attack: 0.9f, moveSpeed: 0.9f, attackSpeed: 0.8f, range: 4.5f, projectileSpeed: 9f, reward: 1.3d),
            },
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
        };

        // Passivas do arqueiro, compradas com ouro na aba de atributos depois do nível que as libera.
        // Ver docs/regras/passivas.md.
        [SerializeField]
        private PassiveConfig _passives = new PassiveConfig
        {
            // Tiro múltiplo: +2,5% de chance por ponto (até 50%) de soltar uma segunda flecha com metade do dano.
            MultiShot = Passive(unlockLevel: 10, maxRank: 20, chancePerRank: 0.025f, damageFactor: 0.5f, baseCost: 150d, growth: 1.6d),
            // Flecha perfurante: +2,5% por ponto (até 50%) de atravessar e acertar o monstro de trás com 60% do dano.
            Piercing = Passive(unlockLevel: 20, maxRank: 20, chancePerRank: 0.025f, damageFactor: 0.6f, baseCost: 400d, growth: 1.6d),
            // Ricochete: +2,5% por ponto (até 50%) de quicar para o monstro mais perto com metade do dano (até 2 quiques).
            Ricochet = Passive(unlockLevel: 30, maxRank: 20, chancePerRank: 0.025f, damageFactor: 0.5f, baseCost: 1000d, growth: 1.6d),
            PierceReach = 3f,
            RicochetRadius = 3.5f,
            MaxRicochets = 2,
        };

        [SerializeField]
        private OfflineConfig _offline = new OfflineConfig
        {
            MaxOfflineHours = 8f,
            Efficiency = 0.5f,
            MinGapSeconds = 5f,
        };

        // Chefe = 6 monstros comuns de vida, bate 50% mais forte e vale 5 monstros; 30 s para vencer.
        // Ver docs/regras/chefes.md.
        [SerializeField]
        private BossConfig _boss = new BossConfig
        {
            HealthMultiplier = 6f,
            AttackMultiplier = 1.5f,
            RewardMultiplier = 5d,
            TimeLimitSeconds = 30f,
        };

        // Renascer a partir da fase 25 (3 Almas lá, 12 na fase 50), cada Alma +10% de dano e ouro.
        // Ver docs/regras/renascer.md.
        [SerializeField]
        private PrestigeConfig _prestige = new PrestigeConfig
        {
            UnlockStage = 25,
            SoulsAtUnlock = 3d,
            SoulsExponent = 2d,
            BonusPerSoul = 0.1d,
        };

        // Habilidades ativas. Ver docs/regras/habilidades.md.
        [SerializeField]
        private SkillConfig _skills = new SkillConfig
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

        // Ordem = ordem do save: acrescentar sempre no fim. Ver docs/regras/conquistas.md.
        [SerializeField]
        private AchievementConfig _achievements = new AchievementConfig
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

        /// <summary>Converte o asset na configuração que o Core usa.</summary>
        public GameConfig ToConfig()
        {
            return new GameConfig(_simulation, _hero, _enemy, _stage, _offline, _attributes, _boss, _prestige, _achievements, _skills, _enemyVariety, _passives);
        }

        private static PassiveSkillConfig Passive(int unlockLevel, int maxRank, float chancePerRank, float damageFactor, double baseCost, double growth)
        {
            return new PassiveSkillConfig
            {
                UnlockLevel = unlockLevel,
                MaxRank = maxRank,
                ChancePerRank = chancePerRank,
                DamageFactor = damageFactor,
                Cost = new AttributeCostConfig { BaseCost = baseCost, Growth = growth },
            };
        }

        private static EnemyKindConfig Kind(
            float weight, int firstStage, float health, float attack, float moveSpeed, float attackSpeed, float range, float projectileSpeed, double reward)
        {
            return new EnemyKindConfig
            {
                SpawnWeight = weight,
                FirstStage = firstStage,
                HealthMultiplier = health,
                AttackMultiplier = attack,
                MoveSpeedMultiplier = moveSpeed,
                AttackSpeedMultiplier = attackSpeed,
                AttackRange = range,
                ProjectileSpeed = projectileSpeed,
                RewardMultiplier = reward,
            };
        }

        private static AchievementDefinition Achievement(AchievementKind kind, double target, double bonus)
        {
            return new AchievementDefinition { Kind = kind, Target = target, Bonus = bonus };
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
            _enemy.EarlyStageWeakness = Mathf.Clamp(_enemy.EarlyStageWeakness, 0f, MaxEarlyStageWeakness);
            _hero.ExperienceGrowth = System.Math.Max(1d, _hero.ExperienceGrowth);
            _hero.ProjectileSpeed = Mathf.Max(0f, _hero.ProjectileSpeed);
            _offline.Efficiency = Mathf.Clamp01(_offline.Efficiency);
            _offline.MinGapSeconds = Mathf.Max(MinimumCount, _offline.MinGapSeconds);
            _hero.BaseStats.CritChance = Mathf.Clamp01(_hero.BaseStats.CritChance);
            _enemy.BaseStats.CritChance = Mathf.Clamp01(_enemy.BaseStats.CritChance);
            // Chefe com vida zero morreria ao nascer; prazo zero acabaria na hora.
            _boss.HealthMultiplier = Mathf.Max(MinimumBossMultiplier, _boss.HealthMultiplier);
            _boss.AttackMultiplier = Mathf.Max(0f, _boss.AttackMultiplier);
            _boss.RewardMultiplier = System.Math.Max(0d, _boss.RewardMultiplier);
            _boss.TimeLimitSeconds = Mathf.Max(MinimumCount, _boss.TimeLimitSeconds);
            _prestige.UnlockStage = Mathf.Max(MinimumCount, _prestige.UnlockStage);
            _prestige.SoulsAtUnlock = System.Math.Max(0d, _prestige.SoulsAtUnlock);
            _prestige.BonusPerSoul = System.Math.Max(0d, _prestige.BonusPerSoul);
            // Chances e frações vão de 0 a 1; roubo de vida de 100% deixaria o herói imortal.
            _attributes.MaxCritChance = Mathf.Clamp01(_attributes.MaxCritChance);
            _attributes.MaxLifeSteal = Mathf.Clamp01(_attributes.MaxLifeSteal);
            ValidatePassive(ref _passives.MultiShot);
            ValidatePassive(ref _passives.Piercing);
            ValidatePassive(ref _passives.Ricochet);
            _passives.PierceReach = Mathf.Max(0f, _passives.PierceReach);
            _passives.RicochetRadius = Mathf.Max(0f, _passives.RicochetRadius);
            _passives.MaxRicochets = Mathf.Max(0, _passives.MaxRicochets);
            _attributes.CritChancePerPrecision = Mathf.Max(0f, _attributes.CritChancePerPrecision);
            _attributes.CritDamagePerPoint = Mathf.Max(0f, _attributes.CritDamagePerPoint);
            _attributes.LifeStealPerPoint = Mathf.Max(0f, _attributes.LifeStealPerPoint);
            _attributes.GoldBonusPerGreed = Mathf.Max(0f, _attributes.GoldBonusPerGreed);
            // Lentidão de 100% congelaria o monstro para sempre ao lado do herói; pulso zero travaria o laço.
            _skills.SlowFraction = Mathf.Clamp(_skills.SlowFraction, 0f, MaxSlowFraction);
            _skills.BurnTickInterval = Mathf.Max(MinBurnTickInterval, _skills.BurnTickInterval);
            _skills.HunterFocusCritChanceBonus = Mathf.Clamp01(_skills.HunterFocusCritChanceBonus);
            ValidateEnemyKinds();
        }

        // Peso, fase, alcance e projétil nunca negativos; fase mínima 1. Multiplicadores zero o Core
        // já trata como 1 (sem mudança).
        // Nível, pontos, chance e fator nunca negativos; preço com crescimento de pelo menos 1 (nunca barateia).
        private static void ValidatePassive(ref PassiveSkillConfig passive)
        {
            passive.UnlockLevel = Mathf.Max(1, passive.UnlockLevel);
            passive.MaxRank = Mathf.Max(0, passive.MaxRank);
            passive.ChancePerRank = Mathf.Clamp01(passive.ChancePerRank);
            passive.DamageFactor = Mathf.Max(0f, passive.DamageFactor);
            passive.Cost.BaseCost = System.Math.Max(0d, passive.Cost.BaseCost);
            passive.Cost.Growth = System.Math.Max(1d, passive.Cost.Growth);
        }

        private void ValidateEnemyKinds()
        {
            EnemyKindConfig[] kinds = _enemyVariety.Kinds;
            if (kinds == null)
            {
                return;
            }

            for (int i = 0; i < kinds.Length; i++)
            {
                kinds[i].SpawnWeight = Mathf.Max(0f, kinds[i].SpawnWeight);
                kinds[i].FirstStage = Mathf.Max(MinimumCount, kinds[i].FirstStage);
                kinds[i].AttackRange = Mathf.Max(0f, kinds[i].AttackRange);
                kinds[i].ProjectileSpeed = Mathf.Max(0f, kinds[i].ProjectileSpeed);
                kinds[i].RewardMultiplier = System.Math.Max(0d, kinds[i].RewardMultiplier);
            }
        }
    }
}
