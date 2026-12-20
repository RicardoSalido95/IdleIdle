using System;
using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Números de dano que saltam de quem apanhou: brancos quando o herói acerta um monstro, maiores
    /// e dourados no crítico, vermelhos quando o herói apanha. Cada número "estoura" (cresce e volta),
    /// sobe desacelerando, escorrega um pouco para o lado e some.
    /// </summary>
    /// <remarks>
    /// Usa um pool fixo de textos criado no Awake: nada é criado ou destruído durante o jogo. Se
    /// todos estiverem no ar (muitos ataques por segundo), o número mais antigo é reaproveitado.
    /// A posição do mundo (dada pelo Core no evento do golpe) vira posição na tela uma vez, na hora
    /// do golpe. Regra em <c>docs/regras/efeitos-de-combate.md</c>.
    /// </remarks>
    public sealed class DamageNumbers : MonoBehaviour
    {
        private const int TextBufferCapacity = 16;
        private const string HeroDamagePrefix = "-";
        private const string CriticalSuffix = "!";

        // Razão áurea: espalha os números para os dois lados sem repetir o mesmo desvio seguido.
        private const float GoldenRatioFraction = 0.618034f;

        // Um número no ar: o texto, de onde saiu, para onde escorrega e há quanto tempo.
        private struct Item
        {
            public RectTransform Rect;
            public TMP_Text Text;
            public Vector2 Start;
            public float Drift;
            public float BaseScale;
            public float Elapsed;
            public bool Active;
        }

        [SerializeField, Tooltip("Câmera do mundo, para converter a posição do golpe em posição na tela.")]
        private Camera _worldCamera;

        [SerializeField, Tooltip("Canvas da HUD (Screen Space - Camera).")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Modelo do número (desativado); o pool é feito de cópias dele.")]
        private TMP_Text _template;

        [SerializeField, Min(1), Tooltip("Quantos números podem estar no ar ao mesmo tempo.")]
        private int _poolSize = 24;

        [Header("Cores")]
        [SerializeField]
        private Color _normalColor = Color.white;

        [SerializeField]
        private Color _criticalColor = new Color(1f, 0.78f, 0.15f);

        [SerializeField, Tooltip("Dano da queimadura (Flecha de fogo).")]
        private Color _burnColor = new Color(1f, 0.55f, 0.2f);

        [SerializeField, Min(0.1f), Tooltip("Tamanho do número da queimadura em relação ao normal.")]
        private float _burnScale = 0.75f;

        [SerializeField]
        private Color _heroDamageColor = new Color(1f, 0.3f, 0.3f);

        [Header("Tamanho")]
        [SerializeField, Min(0.1f), Tooltip("Tamanho do crítico em relação ao normal.")]
        private float _criticalScale = 1.45f;

        [SerializeField, Min(0.1f), Tooltip("Tamanho do dano no herói em relação ao normal.")]
        private float _heroDamageScale = 0.85f;

        [SerializeField, Min(0f), Tooltip("Quanto o número passa do tamanho final no estouro (0,3 = 30%).")]
        private float _popOvershoot = 0.35f;

        [Header("Posição e tempo")]
        [SerializeField, Min(0f), Tooltip("Altura acima dos pés do monstro onde o número nasce, em unidades do mundo.")]
        private float _enemySpawnHeight = 1.5f;

        [SerializeField, Min(0f), Tooltip("Altura acima dos pés do herói onde o número nasce, em unidades do mundo.")]
        private float _heroSpawnHeight = 2.2f;

        [SerializeField, Min(0f), Tooltip("Quanto o número sobe, em pixels de referência.")]
        private float _riseDistance = 110f;

        [SerializeField, Min(0f), Tooltip("Desvio lateral máximo, em pixels de referência.")]
        private float _maxDrift = 60f;

        [SerializeField, Min(0.01f), Tooltip("Segundos do estouro (crescer e voltar).")]
        private float _popDuration = 0.18f;

        [SerializeField, Min(0.05f), Tooltip("Segundos de vida do número.")]
        private float _lifetime = 0.8f;

        [SerializeField, Range(0.05f, 1f), Tooltip("Fração final da vida em que o número desaparece.")]
        private float _fadeFraction = 0.35f;

        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);
        private Item[] _items = Array.Empty<Item>();
        private RectTransform _container;
        private GameSimulation _simulation;
        private int _active;
        private int _spawnCount;

        /// <summary>Liga aos eventos de golpe da simulação.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.EnemyHit += OnEnemyHit;
            simulation.Events.HeroHit += OnHeroHit;
        }

        /// <summary>Para de escutar a simulação e recolhe os números no ar.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.EnemyHit -= OnEnemyHit;
            _simulation.Events.HeroHit -= OnHeroHit;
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
                TMP_Text text = Instantiate(_template, _container);
                text.gameObject.SetActive(false);
                _items[i] = new Item { Rect = text.rectTransform, Text = text };
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnEnemyHit(EnemyHitEvent data)
        {
            _textBuffer.Clear();
            AppendDamage(data.Damage);
            if (data.IsCritical)
            {
                _textBuffer.Append(CriticalSuffix);
            }

            // Queimadura: número menor e laranja, para não competir com as flechas.
            Color color = data.IsBurn ? _burnColor : data.IsCritical ? _criticalColor : _normalColor;
            float scale = data.IsBurn ? _burnScale : data.IsCritical ? _criticalScale : 1f;
            Spawn(data.X, data.Y + _enemySpawnHeight, color, scale);
        }

        private void OnHeroHit(HeroHitEvent data)
        {
            _textBuffer.Clear().Append(HeroDamagePrefix);
            AppendDamage(data.Damage);
            float scale = _heroDamageScale * (data.IsCritical ? _criticalScale : 1f);
            Spawn(data.X, data.Y + _heroSpawnHeight, _heroDamageColor, scale);
        }

        // Arredonda para cima: um golpe de 0,4 aparece como 1, nunca como 0.
        private void AppendDamage(float damage)
        {
            NumberFormatter.AppendAbbreviated(_textBuffer, Math.Ceiling(damage));
        }

        private void Spawn(float worldX, float worldY, Color color, float scale)
        {
            if (!TryWorldToLocal(worldX, worldY, out Vector2 start))
            {
                return;
            }

            int index = FindFreeOrOldest();
            ref Item item = ref _items[index];
            if (!item.Active)
            {
                _active++;
            }

            // Desvio em [−1, 1] pela sequência da razão áurea: bem espalhado e sem alocar.
            _spawnCount++;
            float spread = Mathf.Repeat(_spawnCount * GoldenRatioFraction, 1f) * 2f - 1f;

            item.Text.SetText(_textBuffer);
            item.Text.color = color;
            item.Start = start;
            item.Drift = spread * _maxDrift;
            item.BaseScale = scale;
            item.Elapsed = 0f;
            item.Active = true;
            item.Rect.anchoredPosition = start;
            item.Rect.localScale = Vector3.zero;
            item.Rect.SetAsLastSibling(); // o mais novo fica por cima
            item.Rect.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_active == 0)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i].Active)
                {
                    Animate(ref _items[i], deltaTime);
                }
            }
        }

        private void Animate(ref Item item, float deltaTime)
        {
            item.Elapsed += deltaTime;
            float t = item.Elapsed / _lifetime;
            if (t >= 1f)
            {
                Deactivate(ref item);
                return;
            }

            // Sobe e escorrega desacelerando: t' = 1 − (1 − t)³.
            float inverse = 1f - t;
            float eased = 1f - inverse * inverse * inverse;
            item.Rect.anchoredPosition = item.Start + new Vector2(item.Drift * eased, _riseDistance * eased);

            float scale = item.BaseScale * PopScale(item.Elapsed);
            item.Rect.localScale = new Vector3(scale, scale, 1f);

            // Some só no fim, para dar tempo de ler o número.
            float fadeStart = 1f - _fadeFraction;
            item.Text.alpha = t <= fadeStart ? 1f : 1f - (t - fadeStart) / _fadeFraction;
        }

        // Estouro: de 0 até (1 + excesso) na primeira metade e de volta a 1 na segunda.
        private float PopScale(float elapsed)
        {
            if (elapsed >= _popDuration)
            {
                return 1f;
            }

            float half = _popDuration * 0.5f;
            float peak = 1f + _popOvershoot;
            return elapsed < half
                ? Mathf.Lerp(0f, peak, elapsed / half)
                : Mathf.Lerp(peak, 1f, (elapsed - half) / half);
        }

        private void Deactivate(ref Item item)
        {
            if (!item.Active)
            {
                return;
            }

            item.Active = false;
            item.Rect.gameObject.SetActive(false);
            _active--;
        }

        // Um livre; se não houver, o que está no ar há mais tempo (já quase sumindo).
        private int FindFreeOrOldest()
        {
            int oldest = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                if (!_items[i].Active)
                {
                    return i;
                }

                if (_items[i].Elapsed > _items[oldest].Elapsed)
                {
                    oldest = i;
                }
            }

            return oldest;
        }

        // Posição do mundo → tela → posição local dentro deste retângulo (que cobre a tela inteira).
        private bool TryWorldToLocal(float x, float y, out Vector2 local)
        {
            Vector3 screen = _worldCamera.WorldToScreenPoint(new Vector3(x, y, 0f));
            Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_container, screen, uiCamera, out local);
        }
    }
}
