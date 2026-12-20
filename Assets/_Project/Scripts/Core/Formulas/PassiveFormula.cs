using System;
using IdleIdle.Core.Config;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Contas das passivas do arqueiro (Tiro múltiplo, Flecha perfurante, Ricochete).
    /// Documentado em <c>docs/regras/passivas.md</c>.
    /// </summary>
    public static class PassiveFormula
    {
        /// <summary>
        /// Chance de a passiva disparar.
        /// <para>chance = mín(1, pontos × chancePorPonto); zero sem pontos.</para>
        /// </summary>
        public static float Chance(in PassiveSkillConfig config, int rank)
        {
            if (rank <= 0 || !(config.ChancePerRank > 0f))
            {
                return 0f;
            }

            return MathF.Min(1f, rank * config.ChancePerRank);
        }

        /// <summary>Se a passiva já pode ser comprada no nível do herói (e se ela existe: máximo acima de zero).</summary>
        public static bool IsUnlocked(in PassiveSkillConfig config, int heroLevel)
        {
            return config.MaxRank > 0 && heroLevel >= config.UnlockLevel;
        }

        /// <summary>
        /// Quantos pontos ainda dá para comprar: zero se trancada; senão máximo − pontos que já tem.
        /// </summary>
        public static int RemainingRanks(in PassiveSkillConfig config, int owned, int heroLevel)
        {
            if (!IsUnlocked(config, heroLevel))
            {
                return 0;
            }

            return Math.Max(0, config.MaxRank - Math.Max(0, owned));
        }

        /// <summary>
        /// Dano da flecha extra ou desviada.
        /// <para>dano = danoOriginal × fatorDeDano (fator ≤ 0 ou inválido conta como 1, para não zerar o golpe).</para>
        /// </summary>
        public static float ScaledDamage(float damage, in PassiveSkillConfig config)
        {
            float factor = config.DamageFactor > 0f ? config.DamageFactor : 1f;
            return damage * factor;
        }

        /// <summary>Sorteio: <c>true</c> quando o número sorteado (0 a 1) fica abaixo da chance.</summary>
        public static bool Roll(float chance, float roll)
        {
            return chance > 0f && roll < chance;
        }
    }
}
