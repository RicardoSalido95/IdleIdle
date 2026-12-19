namespace IdleIdle.Platform
{
    /// <summary>Família de plataforma em que o jogo roda.</summary>
    public enum PlatformKind
    {
        /// <summary>Celular (Android hoje, iOS no futuro): toque, tela retrato, app pausado em segundo plano.</summary>
        Mobile,

        /// <summary>PC (Steam, Windows): mouse e teclado, janela, continua rodando sem foco.</summary>
        Desktop,
    }

    /// <summary>
    /// Diz em qual plataforma o jogo está. Único lugar do código que olha os símbolos de plataforma
    /// (<c>UNITY_ANDROID</c>, <c>UNITY_IOS</c>): o resto do jogo pergunta aqui, sem <c>#if</c> espalhado.
    /// </summary>
    /// <remarks>
    /// Decidido na compilação. No editor segue o alvo de build ativo: com o perfil Android ativo, o
    /// editor se comporta como celular; com Windows, como PC. Assim dá para testar as duas no editor.
    /// </remarks>
    public static class PlatformInfo
    {
        /// <summary>Plataforma atual.</summary>
#if UNITY_ANDROID || UNITY_IOS
        public const PlatformKind Current = PlatformKind.Mobile;
#else
        public const PlatformKind Current = PlatformKind.Desktop;
#endif

        /// <summary>Se está rodando no celular.</summary>
        public static bool IsMobile => Current == PlatformKind.Mobile;

        /// <summary>Se está rodando no PC.</summary>
        public static bool IsDesktop => Current == PlatformKind.Desktop;
    }
}
