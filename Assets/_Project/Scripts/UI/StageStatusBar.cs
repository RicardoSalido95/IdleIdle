using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Faixa logo abaixo da barra do topo: mostra o andamento da fase ("Monstros 7/10", "CHEFE! 23s" ou
    /// "Treinando") e, em treino, o botão <b>Enfrentar chefe</b>. Regra em <c>docs/regras/chefes.md</c>.
    /// </summary>
    /// <remarks>
    /// Só mostra e repassa o toque para <see cref="GameSimulation.ChallengeBoss"/>. O texto muda quando o
    /// Core avisa (<see cref="GameEvents.StageProgressChanged"/>); a contagem do chefe é conferida a cada
    /// frame, mas o texto só é refeito quando o segundo mostrado muda.
    /// </remarks>
    public sealed class StageStatusBar : MonoBehaviour
    {
        private const int TextCapacity = 48;
        private const int NoSecondsShown = -1;

        [SerializeField, Tooltip("Texto do andamento da fase.")]
        private TMP_Text _statusText;

        [SerializeField, Tooltip("Botão \"Enfrentar chefe\", visível só em treino.")]
        private Button _challengeButton;

        private readonly StringBuilder _text = new StringBuilder(TextCapacity);
        private GameSimulation _simulation;
        private int _bossSecondsShown = NoSecondsShown;

        /// <summary>Liga a faixa à simulação e mostra o estado atual.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.StageProgressChanged += Refresh;
            simulation.Events.StageChanged += OnStageChanged;
            _challengeButton.onClick.AddListener(OnChallengeClicked);
            Refresh();
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.StageProgressChanged -= Refresh;
            _simulation.Events.StageChanged -= OnStageChanged;
            _challengeButton.onClick.RemoveListener(OnChallengeClicked);
            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Update()
        {
            if (_simulation == null || !_simulation.World.Stage.IsBossFight)
            {
                return;
            }

            // Dirty check: só refaz o texto quando o segundo inteiro muda (uma vez por segundo).
            if (ProgressText.BossSecondsShown(_simulation.World.Stage) != _bossSecondsShown)
            {
                Refresh();
            }
        }

        private void OnStageChanged(int stage) => Refresh();

        private void OnChallengeClicked()
        {
            _simulation?.ChallengeBoss();
        }

        private void Refresh()
        {
            if (_simulation == null)
            {
                return;
            }

            var stage = _simulation.World.Stage;
            ProgressText.BuildStageStatus(_text, stage, _simulation.Config.Stage.KillsToAdvance);
            _statusText.SetText(_text);
            _bossSecondsShown = stage.IsBossFight ? ProgressText.BossSecondsShown(stage) : NoSecondsShown;

            bool showChallenge = stage.IsFarming;
            if (_challengeButton.gameObject.activeSelf != showChallenge)
            {
                _challengeButton.gameObject.SetActive(showChallenge);
            }
        }
    }
}
