using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Regras do ganho offline (o que o jogador recebe enquanto o jogo esteve fechado).
    /// Ver <see cref="Formulas.OfflineFormula"/> e <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    [Serializable]
    public struct OfflineConfig
    {
        private const double SecondsPerHour = 3600d;

        /// <summary>Máximo de horas fora que contam para o ganho.</summary>
        public float MaxOfflineHours;

        /// <summary>Fração do ganho "ideal" que o jogador recebe (0,5 = metade).</summary>
        public float Efficiency;

        /// <summary>
        /// Com o jogo aberto, buracos de tempo real a partir deste valor (em segundos) viram ganho
        /// offline: app em segundo plano no celular, PC suspenso. Ver <see cref="Offline.RealTimeGapDetector"/>.
        /// </summary>
        public float MinGapSeconds;

        /// <summary>Limite de tempo fora, em segundos.</summary>
        public double MaxOfflineSeconds => MaxOfflineHours * SecondsPerHour;
    }
}
