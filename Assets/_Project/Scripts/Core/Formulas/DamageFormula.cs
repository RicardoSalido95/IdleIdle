using System;
using IdleIdle.Core.Common;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Cálculo de dano: defesa, crítico e dano por segundo esperado.
    /// Funções puras, sem estado. Documentado em <c>docs/regras/combate.md</c>.
    /// </summary>
    public static class DamageFormula
    {
        /// <summary>
        /// Escala da defesa. Com defesa igual a este valor o dano recebido cai pela metade;
        /// com o dobro, cai para um terço. A redução nunca chega a 100%.
        /// </summary>
        public const float DefenseScale = 100f;

        /// <summary>
        /// Dano de um golpe.
        /// <para>dano = ataque × DefenseScale / (DefenseScale + defesa) × (crítico ? multiplicador : 1)</para>
        /// </summary>
        /// <param name="attack">Ataque de quem bate.</param>
        /// <param name="defense">Defesa de quem apanha. Valores negativos contam como zero.</param>
        /// <param name="isCritical">Se o golpe foi crítico.</param>
        /// <param name="critMultiplier">Multiplicador aplicado quando é crítico.</param>
        /// <remarks>Satura no maior float finito: um crítico sobre um ataque gigante não vira infinito.</remarks>
        public static float Calculate(float attack, float defense, bool isCritical, float critMultiplier)
        {
            float critFactor = isCritical ? critMultiplier : 1f;
            return SaturatingMath.Finite(attack * Mitigation(defense) * critFactor);
        }

        /// <summary>
        /// Decide se um golpe é crítico.
        /// </summary>
        /// <param name="critChance">Chance de crítico, de 0 a 1.</param>
        /// <param name="roll">Número sorteado na faixa [0, 1).</param>
        /// <remarks>Recebe o sorteio pronto para continuar pura e fácil de testar.</remarks>
        public static bool RollCritical(float critChance, float roll)
        {
            return roll < critChance;
        }

        /// <summary>
        /// Dano médio por segundo contra um alvo, contando a chance de crítico.
        /// <para>dps = ataque × mitigação × (1 + chanceCrit × (multCrit − 1)) × ataquesPorSegundo</para>
        /// </summary>
        /// <remarks>Usado em estimativas (ganho offline), não no combate em tempo real.</remarks>
        public static float ExpectedDamagePerSecond(in CombatStats attacker, float targetDefense)
        {
            float averageCritFactor = 1f + attacker.CritChance * (attacker.CritMultiplier - 1f);
            return SaturatingMath.Finite(attacker.Attack * Mitigation(targetDefense) * averageCritFactor * attacker.AttacksPerSecond);
        }

        // Fração do dano que passa pela defesa: DefenseScale / (DefenseScale + defesa).
        private static float Mitigation(float defense)
        {
            return DefenseScale / (DefenseScale + MathF.Max(0f, defense));
        }
    }
}
