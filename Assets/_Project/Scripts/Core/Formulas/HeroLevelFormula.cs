using System;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// XP para subir o herói de nível e bônus que cada nível dá.
    /// Documentado em <c>docs/regras/progressao.md</c>.
    /// </summary>
    public static class HeroLevelFormula
    {
        /// <summary>Nível inicial do herói.</summary>
        public const int FirstLevel = 1;

        /// <summary>
        /// Nível máximo: o maior <c>int</c>, só para "nível + 1" nunca estourar. Na prática o XP
        /// necessário vira infinito bem antes (ver <c>docs/regras/numeros-grandes.md</c>).
        /// </summary>
        public const int MaxLevel = int.MaxValue;

        /// <summary>
        /// XP para subir do nível atual para o próximo.
        /// <para>xpNecessário(nível) = xpBase × crescimento^(nível − 1)</para>
        /// </summary>
        public static double ExperienceToNextLevel(in HeroConfig config, int currentLevel)
        {
            int levelsGained = Math.Max(0, currentLevel - FirstLevel);
            return config.ExperienceBaseRequired * Math.Pow(config.ExperienceGrowth, levelsGained);
        }

        /// <summary>
        /// Aplica o bônus do nível sobre os atributos já com os pontos comprados.
        /// <para>ataque = ataque × (1 + bônusAtaquePorNível × (nível − 1))</para>
        /// <para>vidaMáx = vidaMáx × (1 + bônusVidaPorNível × (nível − 1))</para>
        /// </summary>
        /// <remarks>
        /// Porcentagem pequena e somada (não juros compostos): o nível ajuda sempre um pouco, mas a força
        /// principal vem dos atributos comprados com ouro.
        /// </remarks>
        public static CombatStats ApplyLevelBonus(in CombatStats stats, in HeroConfig config, int level)
        {
            int levelsGained = Math.Max(0, level - FirstLevel);
            CombatStats result = stats;
            // Saturado: o bônus sobre um atributo já no maior float viraria infinito.
            result.Attack = SaturatingMath.Finite(result.Attack * (1f + config.AttackBonusPerLevel * levelsGained));
            result.MaxHealth = SaturatingMath.Finite(result.MaxHealth * (1f + config.HealthBonusPerLevel * levelsGained));
            return result;
        }
    }
}
