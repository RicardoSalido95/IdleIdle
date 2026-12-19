using UnityEngine;

namespace IdleIdle.Platform
{
    /// <summary>
    /// Asset com os ajustes de execução do celular e do PC.
    /// Criar em: Assets &gt; Create &gt; IdleIdle &gt; Platform Settings (guardar em <c>Assets/_Project/Data</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "PlatformSettings", menuName = "IdleIdle/Platform Settings")]
    public sealed class PlatformSettings : ScriptableObject
    {
        [SerializeField, Tooltip("Celular: 60 quadros, sem manter a tela ligada.")]
        private PlatformProfile _mobile = new PlatformProfile
        {
            TargetFrameRate = 60,
            VSyncCount = 0,
            BackgroundFrameRate = PlatformProfile.NoBackgroundThrottle,
            KeepScreenOn = false,
        };

        [SerializeField, Tooltip("PC: VSync em foco; 15 quadros quando a janela está sem foco.")]
        private PlatformProfile _desktop = new PlatformProfile
        {
            TargetFrameRate = PlatformProfile.UnlimitedFrameRate,
            VSyncCount = 1,
            BackgroundFrameRate = 15,
            KeepScreenOn = false,
        };

        /// <summary>Perfil da plataforma em que o jogo está rodando.</summary>
        public PlatformProfile Current => PlatformInfo.IsMobile ? _mobile : _desktop;

        private void OnValidate()
        {
            _mobile.BackgroundFrameRate = Mathf.Max(PlatformProfile.NoBackgroundThrottle, _mobile.BackgroundFrameRate);
            _desktop.BackgroundFrameRate = Mathf.Max(PlatformProfile.NoBackgroundThrottle, _desktop.BackgroundFrameRate);
        }
    }
}
