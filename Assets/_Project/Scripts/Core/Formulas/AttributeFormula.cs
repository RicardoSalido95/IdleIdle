using System;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Quanto cada ponto de atributo melhora os atributos de combate. Funções puras.
    /// O preço em ouro fica em <see cref="AttributeCostFormula"/>. Documentado em <c>docs/regras/atributos.md</c>.
    /// </summary>
    public static class AttributeFormula
    {
        /// <summary>
        /// Aplica os pontos comprados sobre os atributos iniciais do herói.
        /// <para>ataque = ataqueBase × (1 + crescimentoPorForça)^força</para>
        /// <para>vidaMáx = vidaBase × (1 + crescimentoPorVida)^vida</para>
        /// <para>defesa += defesa × defesaPorPonto</para>
        /// <para>ataques/s = min(base × (1 + velocidade × fraçãoPorPonto), teto)</para>
        /// </summary>
        /// <remarks>
        /// Força e Vida multiplicam (juros compostos): a vida e o ataque dos monstros crescem
        /// exponencialmente por fase, e só um crescimento exponencial do herói acompanha. Somar um valor
        /// fixo por ponto deixava o herói para trás para sempre (ver <c>docs/decisoes/2026-12-19-pontos-multiplicam.md</c>).
        /// Defesa continua somando porque a redução de dano já tem teto natural (nunca chega a 100%);
        /// a velocidade soma porcentagens sobre o valor base e tem teto, senão o combate e a animação perdem o sentido.
        /// </remarks>
        public static CombatStats Apply(in CombatStats baseStats, AttributePoints points, in AttributeConfig config)
        {
            CombatStats stats = baseStats;
            stats.Attack = Compound(baseStats.Attack, config.AttackGrowthPerStrength, points.Get(HeroAttribute.Strength));
            stats.MaxHealth = Compound(baseStats.MaxHealth, config.HealthGrowthPerVitality, points.Get(HeroAttribute.Vitality));
            stats.Defense += points.Get(HeroAttribute.Defense) * config.DefensePerPoint;

            float speedFactor = 1f + points.Get(HeroAttribute.AttackSpeed) * config.AttackSpeedPerPoint;
            float attacksPerSecond = baseStats.AttacksPerSecond * speedFactor;
            stats.AttacksPerSecond = config.MaxAttacksPerSecond > 0f
                ? MathF.Min(attacksPerSecond, config.MaxAttacksPerSecond)
                : attacksPerSecond;
            return stats;
        }

        /// <summary>
        /// Juros compostos de um atributo: <c>base × (1 + crescimento)^pontos</c>, calculado em double e
        /// saturado no maior float (com muitos pontos passaria do que o float aguenta).
        /// </summary>
        public static float Compound(float baseValue, float growthPerPoint, int points)
        {
            return (float)SaturatingMath.Finite(Math.Min(
                baseValue * Math.Pow(1d + growthPerPoint, points), float.MaxValue));
        }
    }
}
