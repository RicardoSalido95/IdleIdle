using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Tela do Renascer: mostra Almas, o bônus delas e quanto renascer agora rende, e o botão de
    /// renascer. Como renascer zera a jornada, o botão pede um segundo toque para confirmar.
    /// Regra em <c>docs/regras/renascer.md</c>.
    /// </summary>
    /// <remarks>Só mostra e repassa o toque para <see cref="GameSimulation.TryRebirth"/>.</remarks>
    public sealed class RebirthPanel : MonoBehaviour
    {
        private const string RebirthLabel = "Renascer";
        private const string ConfirmLabel = "Tocar de novo para confirmar";
        private const string LockedLabel = "Ainda não";

        [SerializeField]
        private OverlayWindow _window;

        [SerializeField, Tooltip("Texto com Almas, bônus e ganho.")]
        private TMP_Text _content;

        [SerializeField, Tooltip("Botão de renascer (pede confirmação).")]
        private Button _rebirthButton;

        [SerializeField, Tooltip("Texto do botão de renascer.")]
        private TMP_Text _rebirthButtonLabel;

        private readonly StringBuilder _text = new StringBuilder(ProgressText.SuggestedCapacity);
        private GameSimulation _simulation;
        private bool _awaitingConfirmation;

        /// <summary>Liga a tela à simulação.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            _window.Opened += Refresh;
            _window.Closed += CancelConfirmation;
            simulation.Events.StageChanged += OnStageChanged;
            _rebirthButton.onClick.AddListener(OnRebirthClicked);
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _window.Opened -= Refresh;
            _window.Closed -= CancelConfirmation;
            _simulation.Events.StageChanged -= OnStageChanged;
            _rebirthButton.onClick.RemoveListener(OnRebirthClicked);
            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        // Fase nova muda quanto o Renascer rende; só refaz com a tela aberta.
        private void OnStageChanged(int stage)
        {
            if (_window.IsOpen)
            {
                Refresh();
            }
        }

        private void OnRebirthClicked()
        {
            if (!_awaitingConfirmation)
            {
                _awaitingConfirmation = true;
                Refresh();
                return;
            }

            _awaitingConfirmation = false;
            if (_simulation.TryRebirth())
            {
                _window.Close();
            }
            else
            {
                Refresh();
            }
        }

        private void CancelConfirmation()
        {
            _awaitingConfirmation = false;
        }

        private void Refresh()
        {
            ProgressText.BuildRebirthInfo(_text, _simulation);
            _content.SetText(_text);

            bool canRebirth = _simulation.CanRebirth;
            _rebirthButton.interactable = canRebirth;
            if (!canRebirth)
            {
                _awaitingConfirmation = false;
            }

            _rebirthButtonLabel.text = !canRebirth ? LockedLabel : _awaitingConfirmation ? ConfirmLabel : RebirthLabel;
        }
    }
}
