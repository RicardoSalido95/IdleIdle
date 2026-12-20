using System.Text;
using IdleIdle.Core.Offline;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Tela "Bem-vindo de volta": ao abrir o jogo (ou voltar do segundo plano) depois de um tempo fora,
    /// mostra quanto tempo passou e o ouro, o XP e os monstros que o herói fez nesse tempo.
    /// Regra em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    /// <remarks>
    /// O ganho já foi creditado pelo Core antes de a tela abrir; o botão <b>Coletar</b> só fecha. Assim
    /// fechar o jogo com a tela aberta não perde nada.
    /// </remarks>
    public sealed class OfflinePanel : MonoBehaviour
    {
        [SerializeField]
        private OverlayWindow _window;

        [SerializeField, Tooltip("Texto do resumo.")]
        private TMP_Text _content;

        [SerializeField, Tooltip("Botão \"Coletar\" (fecha a tela).")]
        private Button _collectButton;

        [SerializeField, Min(0f), Tooltip("Tempo fora mínimo, em segundos, para a tela aparecer. Voltas rápidas não interrompem o jogador.")]
        private float _minSecondsToShow = 60f;

        private readonly StringBuilder _text = new StringBuilder(ProgressText.SuggestedCapacity);

        private void Awake()
        {
            _collectButton.onClick.AddListener(_window.Close);
        }

        private void OnDestroy()
        {
            _collectButton.onClick.RemoveListener(_window.Close);
        }

        /// <summary>Mostra o resumo, se o tempo fora foi longo o bastante e houve ganho.</summary>
        /// <param name="maxOfflineHours">Limite de horas que contam (do balanceamento), para o aviso de limite.</param>
        /// <returns><c>true</c> se a tela abriu.</returns>
        public bool Show(in OfflineReport report, double maxOfflineHours)
        {
            if (!report.HasRewards || report.ElapsedSeconds < _minSecondsToShow)
            {
                return false;
            }

            ProgressText.BuildOfflineReport(_text, report, maxOfflineHours);
            _content.SetText(_text);
            _window.Open();
            return true;
        }
    }
}
