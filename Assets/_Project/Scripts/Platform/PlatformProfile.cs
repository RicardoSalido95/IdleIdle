using System;

namespace IdleIdle.Platform
{
    /// <summary>
    /// Ajustes de execução de uma plataforma: taxa de quadros, VSync e tela ligada.
    /// Valores em <see cref="PlatformSettings"/> e explicados em <c>docs/plataformas/tela-e-entrada.md</c>.
    /// </summary>
    [Serializable]
    public struct PlatformProfile
    {
        /// <summary>Valor do Unity para "sem limite de quadros" (o VSync é quem limita).</summary>
        public const int UnlimitedFrameRate = -1;

        /// <summary>Valor para "não reduzir quadros sem foco".</summary>
        public const int NoBackgroundThrottle = 0;

        /// <summary>
        /// Quadros por segundo com o jogo em foco. No Android o padrão do Unity é 30, por isso definimos.
        /// Use <see cref="UnlimitedFrameRate"/> para deixar o VSync limitar.
        /// </summary>
        public int TargetFrameRate;

        /// <summary>VSync com o jogo em foco: 0 = desligado, 1 = a cada atualização do monitor. Ignorado no celular.</summary>
        public int VSyncCount;

        /// <summary>
        /// Quadros por segundo quando a janela perde o foco (PC). A lógica continua igual; só a tela
        /// desenha menos, poupando CPU e GPU enquanto o jogador faz outra coisa.
        /// <see cref="NoBackgroundThrottle"/> desliga a redução.
        /// </summary>
        public int BackgroundFrameRate;

        /// <summary>Se a tela do celular deve ficar sempre ligada. Desligado poupa bateria; o ganho offline cobre o tempo apagado.</summary>
        public bool KeepScreenOn;
    }
}
