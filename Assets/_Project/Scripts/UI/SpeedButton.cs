using IdleIdle.Core.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Botão de velocidade do jogo no canto do campo de batalha: mostra "1x", "2x" ou "3x" e, a cada
    /// toque ou clique, passa para a próxima (1x → 2x → 3x → 1x). Regra em
    /// <c>docs/regras/velocidade-do-jogo.md</c>.
    /// </summary>
    /// <remarks>
    /// Só repassa o toque para <see cref="GameSimulation.CycleGameSpeed"/> e redesenha quando o Core
    /// avisa (<see cref="GameEvents.GameSpeedChanged"/>). Quem acelera o relógio é o App.
    /// </remarks>
    public sealed class SpeedButton : MonoBehaviour
    {
        [SerializeField]
        private Button _button;

        [SerializeField, Tooltip("Texto \"1x\", \"2x\" ou \"3x\".")]
        private TMP_Text _label;

        [SerializeField, Tooltip("Fundo do botão: muda de cor quando o jogo está acelerado.")]
        private Image _background;

        [SerializeField]
        private Color _normalColor = new Color(0.22f, 0.17f, 0.12f, 0.9f);

        [SerializeField]
        private Color _fastColor = new Color(0.95f, 0.7f, 0.15f, 0.95f);

        [SerializeField]
        private Color _normalTextColor = Color.white;

        [SerializeField]
        private Color _fastTextColor = new Color(0.15f, 0.1f, 0f);

        private GameSimulation _simulation;

        /// <summary>Liga o botão à simulação e mostra a velocidade atual.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.GameSpeedChanged += Refresh;
            _button.onClick.AddListener(OnClicked);
            Refresh(simulation.World.GameSpeed);
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.GameSpeedChanged -= Refresh;
            _button.onClick.RemoveListener(OnClicked);
            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnClicked()
        {
            _simulation?.CycleGameSpeed();
        }

        private void Refresh(int speed)
        {
            _label.SetText("{0}x", speed);
            bool fast = speed > GameSpeed.Normal;
            _background.color = fast ? _fastColor : _normalColor;
            _label.color = fast ? _fastTextColor : _normalTextColor;
        }
    }
}
