using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Tela de conquistas: lista com rolagem, cada conquista com o bônus e o progresso.
    /// Regra em <c>docs/regras/conquistas.md</c>.
    /// </summary>
    /// <remarks>
    /// Só mostra. A lista é refeita ao abrir e quando uma conquista é desbloqueada com a tela aberta;
    /// fechada, não custa nada.
    /// </remarks>
    public sealed class AchievementsPanel : MonoBehaviour
    {
        // Topo da rolagem no ScrollRect (1 = início da lista).
        private const float ScrollTop = 1f;

        [SerializeField]
        private OverlayWindow _window;

        [SerializeField, Tooltip("Texto da lista, dentro da área com rolagem.")]
        private TMP_Text _content;

        [SerializeField, Tooltip("Rolagem da lista; volta ao topo a cada abertura.")]
        private ScrollRect _scroll;

        private readonly StringBuilder _text = new StringBuilder(ProgressText.SuggestedCapacity);
        private GameSimulation _simulation;

        /// <summary>Liga a tela à simulação.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            _window.Opened += OnOpened;
            simulation.Events.AchievementUnlocked += OnAchievementUnlocked;
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _window.Opened -= OnOpened;
            _simulation.Events.AchievementUnlocked -= OnAchievementUnlocked;
            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnOpened()
        {
            Refresh();
            _scroll.verticalNormalizedPosition = ScrollTop;
        }

        private void OnAchievementUnlocked(int index)
        {
            if (_window.IsOpen)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            ProgressText.BuildAchievementList(_text, _simulation.World);
            _content.SetText(_text);
        }
    }
}
