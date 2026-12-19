using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Tela "Como jogar": o botão ⓘ da barra do topo abre uma janela com rolagem que explica as regras
    /// (fases, ouro, XP e nível, atributos, dano e crítico, ganho offline). Fecha pelo X, tocando fora
    /// da janela ou, como atalho, com Esc no PC e o botão Voltar no Android.
    /// </summary>
    /// <remarks>
    /// Só mostra: o texto é montado uma vez no <see cref="Bind"/> por <see cref="RulesText"/>, a partir do
    /// balanceamento. Abrir e fechar só liga e desliga a camada (<c>_overlay</c>), que tem Canvas próprio
    /// para a rolagem não refazer o resto da HUD. O jogo continua rodando com a janela aberta.
    /// Regra em <c>docs/regras/tela-de-regras.md</c>.
    /// </remarks>
    public sealed class RulesPanel : MonoBehaviour
    {
        // Topo da rolagem no ScrollRect (1 = início do texto).
        private const float ScrollTop = 1f;

        [SerializeField, Tooltip("Botão ⓘ que abre a tela.")]
        private Button _openButton;

        [SerializeField, Tooltip("Botão X da janela.")]
        private Button _closeButton;

        [SerializeField, Tooltip("Fundo escuro que cobre a tela; tocar nele fecha.")]
        private Button _backdropButton;

        [SerializeField, Tooltip("Camada com fundo e janela, ligada só com a tela aberta.")]
        private GameObject _overlay;

        [SerializeField, Tooltip("Texto das regras, dentro da área com rolagem.")]
        private TMP_Text _content;

        [SerializeField, Tooltip("Rolagem do texto; volta ao topo a cada abertura.")]
        private ScrollRect _scroll;

        private readonly StringBuilder _text = new StringBuilder(RulesText.SuggestedCapacity);
        private bool _bound;

        /// <summary>Se a tela está aberta.</summary>
        public bool IsOpen => _overlay.activeSelf;

        /// <summary>Monta o texto a partir do balanceamento da simulação e liga os botões. Começa fechada.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            RulesText.Build(_text, simulation.Config);
            _content.SetText(_text);
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _backdropButton.onClick.AddListener(Close);
            _bound = true;
            Close();
        }

        /// <summary>Solta os botões.</summary>
        public void Unbind()
        {
            if (!_bound)
            {
                return;
            }

            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            _backdropButton.onClick.RemoveListener(Close);
            _bound = false;
        }

        /// <summary>Abre a tela, com o texto no começo.</summary>
        public void Open()
        {
            _overlay.SetActive(true);
            _scroll.verticalNormalizedPosition = ScrollTop;
        }

        /// <summary>Fecha a tela.</summary>
        public void Close()
        {
            _overlay.SetActive(false);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        // Atalho extra, nunca o único jeito de fechar (há o X e o toque fora). No Android, o botão
        // Voltar chega como Escape, então o mesmo atalho serve no celular.
        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }
    }
}
