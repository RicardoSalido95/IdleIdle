using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Configuração do relógio da simulação (o tick fixo).
    /// Ver <c>docs/decisoes/2026-12-18-tick-fixo-proprio.md</c>.
    /// </summary>
    [Serializable]
    public struct SimulationConfig
    {
        /// <summary>Quantos ticks de lógica rodam por segundo de jogo.</summary>
        public int TicksPerSecond;

        /// <summary>
        /// Limite de ticks processados em um único frame. Protege contra travadas longas:
        /// o atraso que passar disso é descartado em vez de virar uma avalanche de ticks.
        /// </summary>
        public int MaxTicksPerFrame;

        /// <summary>Duração de um tick, em segundos.</summary>
        public float TickSeconds => 1f / TicksPerSecond;
    }
}
