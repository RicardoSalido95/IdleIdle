using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Mantém a área de jogo em retrato em qualquer tela: se a tela (ou a janela do PC) ficar mais
    /// larga que <c>_maxAspect</c>, a câmera é estreitada e sobram faixas pretas nas laterais.
    /// Regra em <c>docs/plataformas/tela-e-entrada.md</c>.
    /// </summary>
    /// <remarks>
    /// Necessário porque no PC a janela é redimensionável (e pode ir para tela cheia num monitor
    /// paisagem) e tablets são mais largos que celulares. Celulares altos (mais estreitos que 9:16)
    /// usam a tela toda. O Canvas da UI deve ser "Screen Space - Camera" com esta câmera para
    /// acompanhar a mesma área.
    /// </remarks>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraAspectFitter : MonoBehaviour
    {
        private const float FullViewport = 1f;

        [SerializeField, Tooltip("Largura máxima da área de jogo dividida pela altura. 0,5625 = 9:16.")]
        private float _maxAspect = 9f / 16f;

        [SerializeField, Tooltip("Cor das faixas laterais.")]
        private Color _barColor = Color.black;

        private Camera _camera;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            CreateBarCamera();
            Fit();
        }

        // Comparar dois inteiros por frame é praticamente grátis; o cálculo só roda quando a tela muda.
        private void Update()
        {
            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                Fit();
            }
        }

        private void Fit()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            if (_lastScreenHeight <= 0)
            {
                return;
            }

            float screenAspect = (float)_lastScreenWidth / _lastScreenHeight;
            if (screenAspect <= _maxAspect)
            {
                _camera.rect = new Rect(0f, 0f, FullViewport, FullViewport);
                return;
            }

            // Fração da largura usada: maxAspect / aspectoDaTela; o resto vira duas faixas iguais.
            float widthFraction = _maxAspect / screenAspect;
            float sideMargin = (FullViewport - widthFraction) * 0.5f;
            _camera.rect = new Rect(sideMargin, 0f, widthFraction, FullViewport);
        }

        // As faixas fora da área da câmera não são limpas por ela; uma câmera de fundo, que não
        // desenha nada além da cor, evita restos de imagem ali. Criada uma vez, no início.
        private void CreateBarCamera()
        {
            var barObject = new GameObject("Aspect Bars Camera");
            barObject.transform.SetParent(transform, false);

            Camera barCamera = barObject.AddComponent<Camera>();
            barCamera.depth = _camera.depth - 1f;
            barCamera.clearFlags = CameraClearFlags.SolidColor;
            barCamera.backgroundColor = _barColor;
            barCamera.cullingMask = 0;
        }
    }
}
