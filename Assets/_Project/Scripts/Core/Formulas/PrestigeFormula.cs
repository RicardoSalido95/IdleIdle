using System;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Almas do Renascer e o bônus permanente que elas dão. Regra em <c>docs/regras/renascer.md</c>.
    /// </summary>
    public static class PrestigeFormula
    {
        /// <summary>
        /// Almas que renascer agora rende.
        /// <para>almas = piso(almasNaFaseMínima × (maiorFase ÷ faseMínima)^expoente), se maiorFase ≥ faseMínima</para>
        /// <para>almas = 0, se maiorFase &lt; faseMínima</para>
        /// </summary>
        /// <param name="highestStage">Maior fase alcançada na jornada atual.</param>
        public static double SoulsForStage(in PrestigeConfig config, int highestStage)
        {
            if (config.UnlockStage <= 0 || highestStage < config.UnlockStage)
            {
                return 0d;
            }

            double ratio = (double)highestStage / config.UnlockStage;
            return Math.Floor(SaturatingMath.Finite(config.SoulsAtUnlock * Math.Pow(ratio, config.SoulsExponent)));
        }

        /// <summary>
        /// Multiplicador de dano e ouro das Almas guardadas.
        /// <para>multiplicador = 1 + almas × bônusPorAlma</para>
        /// Soma (e não juros compostos) para o bônus crescer de forma previsível.
        /// </summary>
        public static double SoulMultiplier(in PrestigeConfig config, double souls)
        {
            return SaturatingMath.Finite(1d + Math.Max(0d, souls) * config.BonusPerSoul);
        }
    }
}
