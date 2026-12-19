using UnityEngine;

namespace IdleIdle.Platform
{
    /// <summary>
    /// Aplica o <see cref="PlatformProfile"/> da plataforma atual ao iniciar e ao ganhar/perder foco.
    /// Colocar um na cena inicial.
    /// </summary>
    public sealed class PlatformRuntime : MonoBehaviour
    {
        [SerializeField]
        private PlatformSettings _settings;

        private PlatformProfile _profile;

        private void Awake()
        {
            _profile = _settings.Current;
            Screen.sleepTimeout = _profile.KeepScreenOn ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            ApplyForeground();
        }

        // No PC a janela perde o foco sem pausar o jogo (runInBackground). Reduzimos só o desenho;
        // a lógica segue no mesmo ritmo porque o tick fixo independe da taxa de quadros.
        // No celular o app é pausado ao sair, então isto quase não tem efeito.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                ApplyForeground();
            }
            else
            {
                ApplyBackground();
            }
        }

        private void ApplyForeground()
        {
            QualitySettings.vSyncCount = _profile.VSyncCount;
            Application.targetFrameRate = _profile.TargetFrameRate;
        }

        private void ApplyBackground()
        {
            if (_profile.BackgroundFrameRate == PlatformProfile.NoBackgroundThrottle)
            {
                return;
            }

            // Com VSync ligado o Unity ignora targetFrameRate; por isso desligamos enquanto sem foco.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _profile.BackgroundFrameRate;
        }
    }
}
