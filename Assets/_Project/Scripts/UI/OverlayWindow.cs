using System;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Janela por cima do jogo (fundo escuro + janela): abre por um botão opcional, fecha pelo X, tocando
    /// fora ou, como atalho, com Esc no PC e o botão Voltar no Android. Usada pelas telas de Renascer,
    /// conquistas e "Bem-vindo de volta".
    /// </summary>
    /// <remarks>
    /// Abrir e fechar só liga e desliga a camada (<c>_overlay</c>), que tem Canvas próprio para não
    /// refazer o resto da HUD. O jogo continua rodando com a janela aberta. Toque e clique chegam pelos
    /// botões do uGUI, iguais nas duas plataformas; o teclado é só atalho extra.
    /// </remarks>
    public sealed class OverlayWindow : MonoBehaviour
    {
        [SerializeField, Tooltip("Opcional. Botão da HUD que abre a janela.")]
        private Button _openButton;

        [SerializeField, Tooltip("Botão X da janela.")]
        private Button _closeButton;

        [SerializeField, Tooltip("Fundo escuro que cobre a tela; tocar nele fecha.")]
        private Button _backdropButton;

        [SerializeField, Tooltip("Camada com fundo e janela, ligada só com a janela aberta.")]
        private GameObject _overlay;

        private bool _bound;

        /// <summary>A janela acabou de abrir (a tela dona atualiza o conteúdo aqui).</summary>
        public event Action Opened;

        /// <summary>A janela acabou de fechar.</summary>
        public event Action Closed;

        /// <summary>Se a janela está aberta.</summary>
        public bool IsOpen => _overlay.activeSelf;

        private void Awake()
        {
            if (_openButton != null)
            {
                _openButton.onClick.AddListener(Open);
            }

            _closeButton.onClick.AddListener(Close);
            _backdropButton.onClick.AddListener(Close);
            _bound = true;
            _overlay.SetActive(false); // começa fechada
        }

        private void OnDestroy()
        {
            if (!_bound)
            {
                return;
            }

            if (_openButton != null)
            {
                _openButton.onClick.RemoveListener(Open);
            }

            _closeButton.onClick.RemoveListener(Close);
            _backdropButton.onClick.RemoveListener(Close);
        }

        /// <summary>Abre a janela.</summary>
        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            _overlay.SetActive(true);
            Opened?.Invoke();
        }

        /// <summary>Fecha a janela.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _overlay.SetActive(false);
            Closed?.Invoke();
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
