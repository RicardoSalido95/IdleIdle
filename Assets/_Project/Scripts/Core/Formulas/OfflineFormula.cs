using System;
using IdleIdle.Core.Common;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Ganho do tempo em que o jogo esteve fechado. Documentado em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    public static class OfflineFormula
    {
        /// <summary>
        /// Segundos que contam para o ganho.
        /// <para>tempoEfetivo = min(tempoFora, limite)</para>
        /// Tempo negativo (relógio do aparelho voltou) dá zero.
        /// </summary>
        public static double EffectiveSeconds(double elapsedSeconds, double maxSeconds)
        {
            return elapsedSeconds > 0d ? Math.Min(elapsedSeconds, maxSeconds) : 0d;
        }

        /// <summary>
        /// Abates estimados no tempo fora.
        /// <para>abates = piso(tempoEfetivo × dpsHerói / vidaInimigo)</para>
        /// </summary>
        /// <remarks>
        /// Ignora o tempo andando até o inimigo e o dano recebido; a eficiência (menor que 1), aplicada
        /// na recompensa, compensa essa estimativa otimista.
        /// </remarks>
        public static double CalculateKills(double elapsedSeconds, double maxSeconds, double heroDamagePerSecond, double enemyHealth)
        {
            if (heroDamagePerSecond <= 0d || enemyHealth <= 0d)
            {
                return 0d;
            }

            double effectiveSeconds = EffectiveSeconds(elapsedSeconds, maxSeconds);
            return Math.Floor(SaturatingMath.Finite(effectiveSeconds * heroDamagePerSecond / enemyHealth));
        }

        /// <summary>
        /// Recompensa (ouro ou XP) dos abates offline.
        /// <para>recompensa = abates × recompensaPorInimigo × eficiência</para>
        /// </summary>
        public static double CalculateReward(double kills, double rewardPerKill, double efficiency)
        {
            // Satura: muito tempo fora numa fase alta não pode virar ouro infinito.
            return kills > 0d ? SaturatingMath.Finite(kills * rewardPerKill * efficiency) : 0d;
        }

        /// <summary>
        /// Calcula o ouro offline (atalho de <see cref="CalculateKills"/> + <see cref="CalculateReward"/>).
        /// <para>ouro = piso(min(tempoFora, limite) × dpsHerói / vidaInimigo) × ouroPorInimigo × eficiência</para>
        /// </summary>
        /// <param name="elapsedSeconds">Segundos desde o último save.</param>
        /// <param name="maxSeconds">Limite de segundos que contam.</param>
        /// <param name="efficiency">Fração do ganho ideal que o jogador recebe.</param>
        /// <param name="heroDamagePerSecond">Dano médio por segundo do herói contra o inimigo da fase.</param>
        /// <param name="enemyHealth">Vida do inimigo da fase atual.</param>
        /// <param name="goldPerKill">Ouro por inimigo da fase atual.</param>
        public static double CalculateGold(
            double elapsedSeconds,
            double maxSeconds,
            double efficiency,
            double heroDamagePerSecond,
            double enemyHealth,
            double goldPerKill)
        {
            double kills = CalculateKills(elapsedSeconds, maxSeconds, heroDamagePerSecond, enemyHealth);
            return CalculateReward(kills, goldPerKill, efficiency);
        }
    }
}
