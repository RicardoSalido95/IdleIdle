using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace IdleIdle.EditorTools
{
    /// <summary>
    /// Aplica as configurações de build das duas plataformas do jogo: celular (Android) e PC (Steam, Windows).
    /// </summary>
    /// <remarks>
    /// As configurações ficam em código, e não só clicadas no Player Settings, para serem revisáveis,
    /// reaplicáveis e documentadas. Rodar pelo menu <b>IdleIdle &gt; Configurar plataformas</b> ou pela
    /// linha de comando: <c>-executeMethod IdleIdle.EditorTools.PlatformSetup.ApplyAll</c>.
    /// Explicação de cada valor em <c>docs/plataformas/</c>.
    /// </remarks>
    public static class PlatformSetup
    {
        private const string CompanyName = "IdleIdle";
        private const string ProductName = "IdleIdle";
        private const string AndroidPackageName = "com.idleidle.game";

        // Janela vertical no PC, na mesma proporção 9:16 da área de jogo do celular.
        private const int DesktopWindowWidth = 540;
        private const int DesktopWindowHeight = 960;

        /// <summary>Aplica as configurações comuns, do Android e do PC, e salva o projeto.</summary>
        [MenuItem("IdleIdle/Configurar plataformas (Android e PC)")]
        public static void ApplyAll()
        {
            ApplyCommon();
            ApplyAndroid();
            ApplyDesktop();
            AssetDatabase.SaveAssets();
            Debug.Log("IdleIdle: configurações de Android e PC (Steam) aplicadas.");
        }

        private static void ApplyCommon()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;

            // Retrato nas duas plataformas (no PC vale para o formato da janela, abaixo).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        }

        private static void ApplyAndroid()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageName);

            // IL2CPP + ARM64: exigido pela Google Play e mais rápido que Mono no celular.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            // Tela cheia é o padrão do Unity 6 no Android (startInFullscreen ficou obsoleto).

            // Desenha atrás do entalhe da câmera; a UI se afasta dele com o SafeAreaFitter.
            PlayerSettings.Android.renderOutsideSafeArea = true;
        }

        private static void ApplyDesktop()
        {
            // Mono no PC: compila mais rápido e não exige o módulo IL2CPP de Windows nem o C++ do
            // Visual Studio. Pode virar IL2CPP depois, se precisarmos de desempenho ou proteção extra.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            // Janela vertical redimensionável, para deixar o jogo num canto da tela.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = DesktopWindowWidth;
            PlayerSettings.defaultScreenHeight = DesktopWindowHeight;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;

            // Idle no PC continua rodando sem foco ou minimizado (no celular o sistema pausa o app de qualquer jeito).
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;

            // Duas cópias abertas gravariam o mesmo save uma por cima da outra.
            PlayerSettings.forceSingleInstance = true;

            PlayerSettings.usePlayerLog = true;
        }
    }
}
