namespace IdleIdle.Core.Offline
{
    /// <summary>
    /// Detecta "buracos" no tempo real entre dois frames: o app ficou em segundo plano (celular),
    /// o PC foi suspenso/hibernado, ou o jogo travou. Esse tempo não foi simulado pelos ticks
    /// (o Unity limita o delta de um frame), então é pago como ganho offline.
    /// Regra em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    /// <remarks>
    /// Recebe o relógio de fora (segundos) para continuar puro e testável; o App passa
    /// <c>DateTime.UtcNow</c>. Não aloca: chamado todo frame.
    /// </remarks>
    public sealed class RealTimeGapDetector
    {
        private readonly double _minGapSeconds;
        private double _lastSampleSeconds;
        private bool _hasSample;

        /// <summary>Cria o detector.</summary>
        /// <param name="minGapSeconds">Intervalos menores que isto são considerados frames normais e ignorados.</param>
        public RealTimeGapDetector(double minGapSeconds)
        {
            _minGapSeconds = minGapSeconds;
        }

        /// <summary>
        /// Registra o horário do frame atual.
        /// </summary>
        /// <param name="nowSeconds">Horário atual, em segundos (qualquer origem fixa).</param>
        /// <returns>
        /// Segundos do buraco desde o frame anterior, se for maior ou igual ao mínimo; senão 0.
        /// A primeira chamada e relógio voltando no tempo também dão 0.
        /// </returns>
        public double Sample(double nowSeconds)
        {
            if (!_hasSample)
            {
                _hasSample = true;
                _lastSampleSeconds = nowSeconds;
                return 0d;
            }

            double gap = nowSeconds - _lastSampleSeconds;
            _lastSampleSeconds = nowSeconds;
            return gap >= _minGapSeconds ? gap : 0d;
        }
    }
}
