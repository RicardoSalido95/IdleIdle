using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Ajusta um painel da UI para a área segura da tela: fora do entalhe da câmera, dos cantos
    /// arredondados e da barra de gestos do celular. No PC a área segura é a janela inteira, então
    /// não muda nada. Colocar no painel raiz da HUD (filho direto do Canvas).
    /// </summary>
    /// <remarks>Regra em <c>docs/plataformas/tela-e-entrada.md</c>.</remarks>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField, Tooltip("Câmera do Canvas (Screen Space - Camera). Vazio = tela inteira.")]
        private Camera _canvasCamera;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Rect _lastViewArea;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            Apply();
        }

        // Rect é struct: comparar por frame não aloca. Só recalcula quando a tela gira, a janela
        // muda de tamanho ou a câmera muda de área.
        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || ViewArea() != _lastViewArea)
            {
                Apply();
            }
        }

        private Rect ViewArea()
        {
            return _canvasCamera != null ? _canvasCamera.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
        }

        private void Apply()
        {
            _lastSafeArea = Screen.safeArea;
            _lastViewArea = ViewArea();
            if (_lastViewArea.width <= 0f || _lastViewArea.height <= 0f)
            {
                return;
            }

            // Área segura recortada para dentro da área da câmera e convertida em âncoras (0 a 1)
            // relativas a ela: âncora = (pontoSeguro − origemDaCâmera) / tamanhoDaCâmera.
            float xMin = Mathf.Max(_lastSafeArea.xMin, _lastViewArea.xMin);
            float yMin = Mathf.Max(_lastSafeArea.yMin, _lastViewArea.yMin);
            float xMax = Mathf.Min(_lastSafeArea.xMax, _lastViewArea.xMax);
            float yMax = Mathf.Min(_lastSafeArea.yMax, _lastViewArea.yMax);

            _rectTransform.anchorMin = new Vector2(
                (xMin - _lastViewArea.x) / _lastViewArea.width,
                (yMin - _lastViewArea.y) / _lastViewArea.height);
            _rectTransform.anchorMax = new Vector2(
                (xMax - _lastViewArea.x) / _lastViewArea.width,
                (yMax - _lastViewArea.y) / _lastViewArea.height);
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
