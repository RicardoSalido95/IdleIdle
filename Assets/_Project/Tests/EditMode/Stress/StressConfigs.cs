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
                HealthGrowthPerStage = 1.16f,
                AttackGrowthPerStage = 1.1f,
                BaseGoldReward = 1d,
                GoldGrowthPerStage = 1.12d,
                BaseExperienceReward = 2d,
                ExperienceGrowthPerStage = 1.1d,
                KindCount = 6,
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
                StrengthCost = new AttributeCostConfig { BaseCost = 10d, Growth = 1.13d },
                VitalityCost = new AttributeCostConfig { BaseCost = 10d, Growth = 1.13d },
                DefenseCost = new AttributeCostConfig { BaseCost = 8d, Growth = 1.14d },
                AttackSpeedCost = new AttributeCostConfig { BaseCost = 12d, Growth = 1.18d },
            });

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
