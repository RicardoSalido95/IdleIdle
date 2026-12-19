using System;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Pontos de atributo: quantos o herói tem e quanto cada um melhora os atributos de combate.
    /// Funções puras. Documentado em <c>docs/regras/atributos.md</c>.
    /// </summary>
    public static class AttributeFormula
    {
        /// <summary>
        /// Pontos que o herói já ganhou no nível informado (gastos ou não).
        /// <para>pontos = pontosPorNível × (nível − 1)</para>
        /// </summary>
        public static int TotalPoints(in AttributeConfig config, int level)
        {
            return config.PointsPerLevel * Math.Max(0, level - HeroLevelFormula.FirstLevel);
        }

        /// <summary>
        /// Aplica os pontos gastos sobre os atributos do nível.
        /// <para>ataque += força × ataquePorForça</para>
        /// <para>vidaMáx += vida × vidaPorPonto</para>
        /// <para>defesa += defesa × defesaPorPonto</para>
        /// <para>ataques/s = min(base × (1 + velocidade × fraçãoPorPonto), teto)</para>
        /// </summary>
        /// <remarks>
        /// A velocidade cresce sobre o valor base (soma de porcentagens, não juros compostos) e tem teto:
        /// sem ele, ataques demais por segundo deixariam o combate e a animação sem sentido.
        /// </remarks>
        public static CombatStats Apply(in CombatStats levelStats, AttributePoints points, in AttributeConfig config)
        {
            CombatStats stats = levelStats;
            stats.Attack += points.Get(HeroAttribute.Strength) * config.AttackPerStrength;
            stats.MaxHealth += points.Get(HeroAttribute.Vitality) * config.HealthPerVitality;
            stats.Defense += points.Get(HeroAttribute.Defense) * config.DefensePerPoint;

            float speedFactor = 1f + points.Get(HeroAttribute.AttackSpeed) * config.AttackSpeedPerPoint;
            float attacksPerSecond = levelStats.AttacksPerSecond * speedFactor;
            stats.AttacksPerSecond = config.MaxAttacksPerSecond > 0f
                ? MathF.Min(attacksPerSecond, config.MaxAttacksPerSecond)
                : attacksPerSecond;
            return stats;
        }
    }
}
