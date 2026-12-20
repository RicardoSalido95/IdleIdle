using System;
using IdleIdle.Core.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Moedas que saltam do monstro derrotado e voam girando até o contador de ouro do topo; quando
    /// cada uma chega, o contador dá um pulo. Só desenho: o ouro já entrou na carteira na hora da morte.
    /// Regra em <c>docs/regras/efeitos-de-combate.md</c>.
    /// </summary>
    /// <remarks>
    /// Pool fixo de imagens criado no Awake: nada é criado durante o jogo. Sem moeda livre, a morte
    /// simplesmente não solta moeda. A posição do monstro é convertida para a tela uma vez, na morte.
    /// </remarks>
    public sealed class GoldFlyout : MonoBehaviour
    {
        // Razão áurea: espalha as moedas de uma mesma morte em ângulos diferentes, sem sorteio.
        private const float GoldenRatioFraction = 0.618034f;

        // Uma moeda no ar.
        private struct Item
        {
            public RectTransform Rect;
            public Vector2 Start;
            public Vector2 Burst;
            public float Elapsed;
            public float Delay;
            public bool Active;
        }

        [SerializeField, Tooltip("Câmera do mundo, para converter a posição do monstro em posição na tela.")]
        private Camera _worldCamera;

        [SerializeField, Tooltip("Canvas da HUD (Screen Space - Camera).")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Para onde as moedas voam (o texto do ouro).")]
        private RectTransform _target;

        [SerializeField, Tooltip("Opcional. Pulo do contador quando uma moeda chega.")]
        private UiPunch _targetPunch;

        [SerializeField, Tooltip("Modelo da moeda (desativado); o pool é feito de cópias dele.")]
        private Image _template;

        [SerializeField, Min(1)]
        private int _poolSize = 18;

        [SerializeField, Min(1), Tooltip("Moedas soltas por monstro comum.")]
        private int _coinsPerKill = 2;

        [SerializeField, Min(1), Tooltip("Moedas soltas pelo chefe (que vale bem mais).")]
        private int _coinsPerBoss = 8;

        [SerializeField, Min(0f), Tooltip("Altura acima dos pés do monstro onde as moedas nascem, em unidades do mundo.")]
        private float _spawnHeight = 0.9f;

        [SerializeField, Min(0f), Tooltip("Quanto as moedas se espalham ao saltar, em pixels de referência.")]
        private float _burstDistance = 90f;

        [SerializeField, Min(0.01f), Tooltip("Segundos saltando antes de voar.")]
        private float _burstSeconds = 0.3f;

        [SerializeField, Min(0.01f), Tooltip("Segundos voando até o contador.")]
        private float _flySeconds = 0.5f;

        [SerializeField, Min(0f), Tooltip("Atraso entre as moedas de uma mesma morte.")]
        private float _stagger = 0.06f;

        [SerializeField, Min(0f), Tooltip("Voltas por segundo do giro da moeda.")]
        private float _spinTurnsPerSecond = 2.5f;

        private Item[] _items = Array.Empty<Item>();
        private RectTransform _container;
        private GameSimulation _simulation;
        private int _inFlight;
        private int _burstCounter;

        /// <summary>Liga aos eventos de morte da simulação.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.EnemyDied += OnEnemyDied;
        }

        /// <summary>Para de escutar a simulação e recolhe as moedas no ar.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.EnemyDied -= OnEnemyDied;
            _simulation = null;
            for (int i = 0; i < _items.Length; i++)
            {
                Deactivate(ref _items[i]);
            }
        }

        private void Awake()
        {
            _container = (RectTransform)transform;
            _template.gameObject.SetActive(false);
            _items = new Item[_poolSize];
            for (int i = 0; i < _poolSize; i++)
            {
                Image coin = Instantiate(_template, _container);
                coin.gameObject.SetActive(false);
                _items[i] = new Item { Rect = coin.rectTransform };
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnEnemyDied(EnemyDiedEvent data)
        {
            if (!(data.GoldReward > 0d) || !TryWorldToLocal(data.X, data.Y + _spawnHeight, out Vector2 start))
            {
                return;
            }

            // O chefe vale muitas vezes o monstro comum: mais moedas para a vitória pesar.
            int coins = data.IsBoss ? _coinsPerBoss : _coinsPerKill;
            for (int c = 0; c < coins; c++)
            {
                int index = FindFreeItem();
                if (index < 0)
                {
                    return;
                }

                // Ângulo da moeda = fração(n × 0,618) × meia-volta, só para cima (0° a 180°).
                float angle = Mathf.Repeat(_burstCounter++ * GoldenRatioFraction, 1f) * Mathf.PI;
                ref Item item = ref _items[index];
                item.Start = start;
                item.Burst = start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _burstDistance;
                item.Elapsed = 0f;
                item.Delay = c * _stagger;
                item.Active = true;
                item.Rect.anchoredPosition = start;
                item.Rect.localScale = Vector3.zero; // aparece quando o atraso acabar
                item.Rect.gameObject.SetActive(true);
                _inFlight++;
            }
        }

        private void Update()
        {
            if (_inFlight == 0)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            Vector2 target = TargetLocalPosition();
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i].Active)
                {
                    Animate(ref _items[i], deltaTime, target);
                }
            }
        }

        // Duas fases: salta para o lado (desacelerando) e voa até o contador (acelerando, em arco).
        // A largura segue |cos| do giro, o que faz a moeda parecer girar de lado.
        private void Animate(ref Item item, float deltaTime, Vector2 target)
        {
            item.Elapsed += deltaTime;
            float time = item.Elapsed - item.Delay;
            if (time < 0f)
            {
                return;
            }

            float spin = Mathf.Abs(Mathf.Cos(time * _spinTurnsPerSecond * Mathf.PI));
            if (time < _burstSeconds)
            {
                float t = time / _burstSeconds;
                float eased = 1f - (1f - t) * (1f - t);
                item.Rect.anchoredPosition = Vector2.LerpUnclamped(item.Start, item.Burst, eased);
                float grow = Mathf.Min(1f, t * 3f); // cresce rápido no começo do salto
                item.Rect.localScale = new Vector3(spin * grow, grow, 1f);
                return;
            }

            float flight = (time - _burstSeconds) / _flySeconds;
            if (flight >= 1f)
            {
                Deactivate(ref item);
                if (_targetPunch != null)
                {
                    _targetPunch.Punch();
                }

                return;
            }

            // Curva quadrática com o ponto de controle acima do salto: a moeda faz um arco.
            float easedFlight = flight * flight;
            Vector2 control = new Vector2(item.Burst.x, Mathf.Max(item.Burst.y, target.y));
            Vector2 a = Vector2.LerpUnclamped(item.Burst, control, easedFlight);
            Vector2 b = Vector2.LerpUnclamped(control, target, easedFlight);
            item.Rect.anchoredPosition = Vector2.LerpUnclamped(a, b, easedFlight);
            float shrink = Mathf.Lerp(1f, 0.6f, easedFlight);
            item.Rect.localScale = new Vector3(spin * shrink, shrink, 1f);
        }

        private void Deactivate(ref Item item)
        {
            if (!item.Active)
            {
                return;
            }

            item.Active = false;
            item.Rect.gameObject.SetActive(false);
            _inFlight--;
        }

        private int FindFreeItem()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                if (!_items[i].Active)
                {
                    return i;
                }
            }

            return -1;
        }

        // Posição do mundo → tela → posição local dentro deste retângulo (que cobre a tela inteira).
        private bool TryWorldToLocal(float x, float y, out Vector2 local)
        {
            Vector3 screen = _worldCamera.WorldToScreenPoint(new Vector3(x, y, 0f));
            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screen, uiCamera, out local);
        }

        // Centro do contador no espaço local deste retângulo; lido a cada quadro (a janela pode mudar).
        private Vector2 TargetLocalPosition()
        {
            Vector3 world = _target.TransformPoint(_target.rect.center);
            return _container.InverseTransformPoint(world);
        }
    }
}
