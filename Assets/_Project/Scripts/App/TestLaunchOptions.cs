using System;

namespace IdleIdle.App
{
    /// <summary>
    /// Opções de inicialização para testes. Hoje: começar do zero, sem carregar o último save.
    /// Fluxo em <c>docs/fluxos/inicializacao-e-save.md</c>.
    /// </summary>
    /// <remarks>
    /// Só vale quando é pedida, para o jogador nunca perder o progresso sem querer:
    /// <list type="bullet">
    /// <item>No editor: ligada por padrão, menu <i>IdleIdle → Teste → Começar do zero ao dar Play</i>.</item>
    /// <item>No executável: abrir com o argumento <c>-fresh</c> (ex.: <c>IdleIdle.exe -fresh</c>).
    /// No celular não há argumento de linha de comando, então nunca liga.</item>
    /// </list>
    /// </remarks>
    public static class TestLaunchOptions
    {
        /// <summary>Argumento de linha de comando que pede para começar do zero.</summary>
        public const string FreshStartArgument = "-fresh";

        /// <summary>Chave no EditorPrefs da opção "começar do zero" do editor.</summary>
        public const string FreshStartEditorPrefKey = "IdleIdle.Test.FreshStart";

        /// <summary>Valor da opção do editor quando ninguém mexeu nela.</summary>
        public const bool FreshStartEditorDefault = true;

        /// <summary>
        /// Se esta execução deve ignorar o save e começar um jogo novo. O jogo novo salva normalmente
        /// depois, por cima do save anterior.
        /// </summary>
        public static bool StartFresh => IsFreshStartInEditor() || HasCommandLineArgument(FreshStartArgument);

        private static bool IsFreshStartInEditor()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(FreshStartEditorPrefKey, FreshStartEditorDefault);
#else
            return false;
#endif
        }

        // Lido uma vez, na inicialização: aloca o array de argumentos, mas fora de qualquer loop.
        private static bool HasCommandLineArgument(string argument)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], argument, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
