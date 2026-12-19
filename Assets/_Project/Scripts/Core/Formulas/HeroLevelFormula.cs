using System;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Custo para subir o herói de nível e atributos que ele ganha por nível.
    /// Documentado em <c>docs/regras/progressao.md</c>.
    /// </summary>
    public static class HeroLevelFormula
    {
        /// <summary>Nível inicial do herói.</summary>
        public const int FirstLevel = 1;

        /// <summary>
        /// Custo em ouro para subir do nível atual para o próximo.
        /// <para>custo(nível) = custoBase × crescimento^(nível − 1)</para>
        /// </summary>
        public static double LevelUpCost(in HeroConfig config, int currentLevel)
        {
            return config.LevelUpBaseCost * Math.Pow(config.LevelUpCostGrowth, currentLevel - FirstLevel);
        }

        /// <summary>
        /// Atributos do herói no nível informado. Crescimento linear:
        /// <para>ataque = ataqueBase + ataquePorNível × (nível − 1)</para>
        /// <para>vidaMáx = vidaBase + vidaPorNível × (nível − 1)</para>
        /// </summary>
        public static CombatStats StatsForLevel(in HeroConfig config, int level)
        {
            int levelsGained = level - FirstLevel;
            CombatStats stats = config.BaseStats;
            stats.Attack = config.BaseStats.Attack + config.AttackPerLevel * levelsGained;
            stats.MaxHealth = config.BaseStats.MaxHealth + config.HealthPerLevel * levelsGained;
            return stats;
        }
    }
}
