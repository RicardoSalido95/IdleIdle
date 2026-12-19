using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Câmera do mundo horizontal numa tela em retrato. Mostra sempre a mesma largura de mundo (o
    /// herói enxerga a mesma distância em qualquer celular ou janela), segue o herói em X de forma
    /// rígida (ele fica parado na tela e o cenário corre) e posiciona o chão no meio da área livre
    /// entre a barra do topo e a aba de baixo, que pode crescer até a metade da tela.
    /// Regra em <c>docs/plataformas/tela-e-entrada.md</c> e <c>docs/regras/cenario.md</c>.
    /// </summary>
    /// <remarks>
    /// As faixas ocupadas pela UI chegam como frações da tela (0 a 1) por <see cref="SetTopInset"/> e
    /// <see cref="SetBottomInset"/>, ligadas pelo App. A Presentation não conhece a UI.
    /// </remarks>
    [RequireComponent(typeof(Camera))]
    public sealed class SideScrollCamera : MonoBehaviour
    {
        // Sementes do ruído de Perlin: uma por eixo, para os eixos não tremerem iguais.
        private const float ShakeSeedX = 0.17f;
        private const float ShakeSeedY = 3.71f;

        [SerializeField, Tooltip("Quem a câmera segue em X (a raiz do herói).")]
        private Transform _target;

        [SerializeField, Tooltip("Cenário que acompanha a câmera.")]
        private ParallaxBackground _background;

        [SerializeField, Min(1f), Tooltip("Largura de mundo visível, em unidades.")]
        private float _visibleWorldWidth = 8f;

        [SerializeField, Range(0f, 1f), Tooltip("Onde o herói fica na tela, da esquerda (0) à direita (1).")]
        private float _targetScreenX = 0.22f;

        [SerializeField, Range(0f, 1f), Tooltip("Altura do chão dentro da área livre, de baixo (0) para cima (1).")]
        private float _groundInFreeArea = 0.22f;

        [SerializeField, Tooltip("Y do chão no mundo (o Core usa 0).")]
        private float _groundWorldY;

        [SerializeField, Min(0.01f), Tooltip("Rapidez com que a câmera acompanha mudanças na área livre (aba abrindo).")]
        private float _insetSmoothing = 12f;

        [Header("Tremida")]
        [SerializeField, Min(0f), Tooltip("Deslocamento máximo da tremida, em unidades do mundo.")]
        private float _maxShakeOffset = 0.18f;

        [SerializeField, Min(0.01f), Tooltip("Quanto da tremida some por segundo (1 = some em 1 s).")]
        private float _shakeDecay = 2.2f;

        [SerializeField, Min(0.01f), Tooltip("Rapidez da vibração.")]
        private float _shakeFrequency = 22f;

        private Camera _camera;
        private Transform _transform;
        private float _lastAspect = -1f;
        private float _topInset;
        private float _bottomInset;
        private float _groundFraction = -1f;
        private float _shake;

        /// <summary>Fração da tela (a partir do topo) coberta pela barra superior da UI.</summary>
        public void SetTopInset(float fraction)
        {
            _topInset = Mathf.Clamp01(fraction);
        }

        /// <summary>Fração da tela (a partir de baixo) coberta pela aba inferior da UI.</summary>
        public void SetBottomInset(float fraction)
        {
            _bottomInset = Mathf.Clamp01(fraction);
        }

        /// <summary>
        /// Treme a câmera (crítico, herói apanhando). Os pedidos se somam até 1 e somem sozinhos.
        /// </summary>
        /// <param name="amount">Força, de 0 a 1.</param>
        public void AddShake(float amount)
        {
            _shake = Mathf.Clamp01(_shake + amount);
        }

        /// <summary>Acompanha a recentralização do mundo feita pelo Core.</summary>
        public void ShiftWorld(float shiftX)
        {
            Vector3 position = _transform.position;
            position.x += shiftX;
            _transform.position = position;
            if (_background != null)
            {
                _background.ShiftWorld(shiftX);
            }
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _transform = transform;
        }

        // LateUpdate: o herói já foi posicionado neste frame (no Update do GameBootstrap).
        private void LateUpdate()
        {
            FitWidth();
            float viewHeight = _camera.orthographicSize * 2f;

            // Fração da tela (de baixo para cima) onde o chão deve ficar: dentro da faixa livre.
            float freeBottom = _bottomInset;
            float freeTop = Mathf.Max(freeBottom, 1f - _topInset);
            float targetFraction = freeBottom + (freeTop - freeBottom) * _groundInFreeArea;

            // Suaviza só quando muda (aba abrindo/fechando); independente da taxa de quadros:
            // fração = 1 − e^(−suavização × dt).
            _groundFraction = _groundFraction < 0f
                ? targetFraction
                : Mathf.Lerp(_groundFraction, targetFraction, 1f - Mathf.Exp(-_insetSmoothing * Time.deltaTime));

            Vector3 position = _transform.position;
            if (_target != null)
            {
                position.x = _target.position.x + (0.5f - _targetScreenX) * _visibleWorldWidth;
            }

            // O chão fica a (fração − 0,5) × altura abaixo do centro da câmera.
            position.y = _groundWorldY - (_groundFraction - 0.5f) * viewHeight;
            _transform.position = position;

            if (_background != null)
            {
                _background.Scroll(position.x, _visibleWorldWidth, position.y - viewHeight * 0.5f);
            }

            ApplyShake(position);
        }

        // Tremida por "trauma": a força cai em linha reta e o efeito usa força², que deixa os golpes
        // fracos quase imperceptíveis e os fortes bem marcados. O ruído de Perlin dá um tremor
        // contínuo (sem saltos aleatórios a cada quadro). Só desloca, sem girar: a HUD (Canvas
        // Screen Space - Camera) acompanha a câmera e giraria junto. O cenário já foi posicionado
        // pela posição sem tremida, então o mundo todo treme junto na tela e a HUD fica parada.
        private void ApplyShake(Vector3 basePosition)
        {
            if (_shake <= 0f)
            {
                return;
            }

            float strength = _shake * _shake;
            float time = Time.unscaledTime * _shakeFrequency;
            float x = Mathf.PerlinNoise(time, ShakeSeedX) * 2f - 1f;
            float y = Mathf.PerlinNoise(ShakeSeedY, time) * 2f - 1f;
            _transform.position = basePosition + new Vector3(x, y, 0f) * (_maxShakeOffset * strength);
            _shake = Mathf.Max(0f, _shake - _shakeDecay * Time.unscaledDeltaTime);
        }

        // Tamanho ortográfico = metade da altura visível; altura = largura / aspecto.
        // Só recalcula quando a proporção muda (girar, redimensionar a janela do PC).
        private void FitWidth()
        {
            float aspect = _camera.aspect;
            if (Mathf.Approximately(aspect, _lastAspect) || aspect <= 0f)
            {
                return;
            }

            _lastAspect = aspect;
            _camera.orthographicSize = _visibleWorldWidth / aspect * 0.5f;
        }
    }
}
