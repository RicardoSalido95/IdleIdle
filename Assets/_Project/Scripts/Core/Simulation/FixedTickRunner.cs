namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Converte o tempo variável dos frames em ticks de duração fixa.
    /// </summary>
    /// <remarks>
    /// A cada frame recebe o delta de tempo e responde quantos ticks rodar. Assim a lógica dá o
    /// mesmo resultado em celular lento ou rápido. Ver <c>docs/decisoes/2026-12-18-tick-fixo-proprio.md</c>
    /// e <c>docs/fluxos/tick-da-simulacao.md</c>.
    /// </remarks>
    public sealed class FixedTickRunner
    {
        private readonly int _maxStepsPerFrame;
        private float _accumulator;

        /// <summary>Cria o contador de ticks.</summary>
        /// <param name="stepSeconds">Duração de um tick, em segundos.</param>
        /// <param name="maxStepsPerFrame">Máximo de ticks devolvidos num frame (no mínimo 1).</param>
        public FixedTickRunner(float stepSeconds, int maxStepsPerFrame)
        {
            StepSeconds = stepSeconds;
            _maxStepsPerFrame = maxStepsPerFrame < 1 ? 1 : maxStepsPerFrame;
        }

        /// <summary>Duração de um tick, em segundos.</summary>
        public float StepSeconds { get; }

        /// <summary>
        /// Quanto já se passou rumo ao próximo tick, de 0 a 1. A Presentation usa para
        /// interpolar a posição entre o tick anterior e o atual.
        /// </summary>
        public float Alpha => _accumulator / StepSeconds;

        /// <summary>
        /// Acumula o tempo do frame e devolve quantos ticks devem rodar agora.
        /// </summary>
        /// <param name="deltaTime">Segundos desde o último frame.</param>
        public int Advance(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return 0;
            }

            _accumulator += deltaTime;
            int steps = 0;
            while (_accumulator >= StepSeconds && steps < _maxStepsPerFrame)
            {
                _accumulator -= StepSeconds;
                steps++;
            }

            // Se ainda sobrou atraso, o frame foi longo demais (travada, app em segundo plano).
            // Descartamos o resto para não entrar numa espiral de ticks atrasados; tempo fora
            // de verdade é tratado pelo ganho offline.
            if (_accumulator >= StepSeconds)
            {
                _accumulator = 0f;
            }

            return steps;
        }
    }
}
