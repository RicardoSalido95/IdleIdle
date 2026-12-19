using System;
using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Números "+X XP" que saem do monstro derrotado, sobem um pouco e voam até a barra de XP.
    /// Quando um chega, a barra (<see cref="ExperienceBar"/>) enche com o XP novo.
    /// </summary>
    /// <remarks>
    /// Usa um pool fixo de textos criado no Awake: nenhum objeto é criado ou destruído durante o jogo.
    /// Se todos estiverem no ar, o XP entra na barra direto, sem número. Converte a posição do mundo
    /// (dada pelo Core no evento de morte) para a posição na tela uma vez, na hora da morte.
    /// Regra em <c>docs/regras/progressao.md</c>.
    /// </remarks>
    public sealed class ExperienceFlyout : MonoBehaviour
    {
        private const int TextBufferCapacity = 24;
        private const string Prefix = "+";
        private const string Suffix = " XP";

        // Um número no ar: o texto e em que ponto da animação ele está.
        private struct Item
        {
            public RectTransform Rect;
            public TMP_Text Text;
            public Vector2 Start;
            public float Elapsed;
            public bool Active;
        }

        [SerializeField, Tooltip("Câmera do mundo, para converter a posição do monstro em posição na tela.")]
        private Camera _worldCamera;

        [SerializeField, Tooltip("Canvas da HUD (Screen Space - Camera).")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Para onde os números voam (a barra de XP).")]
        private RectTransform _target;

        [SerializeField, Tooltip("Barra que enche quando um número chega.")]
        private ExperienceBar _bar;

        [SerializeField, Tooltip("Modelo do número (desativado); o pool é feito de cópias dele.")]
        private TMP_Text _template;

        [SerializeField, Min(1), Tooltip("Quantos números podem estar no ar ao mesmo tempo.")]
        private int _poolSize = 12;

        [SerializeField, Min(0f), Tooltip("Altura acima dos pés do monstro onde o número nasce, em unidades do mundo.")]
        private float _spawnHeight = 1.2f;

        [SerializeField, Min(0f), Tooltip("Quanto o número sobe antes de voar, em pixels de referência.")]
        private float _riseDistance = 70f;

        [SerializeField, Min(0.01f), Tooltip("Segundos subindo antes de voar.")]
        private float _riseDuration = 0.35f;

        [SerializeField, Min(0.01f), Tooltip("Segundos voando até a barra.")]
        private float _flyDuration = 0.55f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Tamanho do número ao chegar, em fração do tamanho inicial.")]
        private float _arrivalScale = 0.55f;

        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);
        private Item[] _items = Array.Empty<Item>();
        private RectTransform _container;
        private GameSimulation _simulation;
        private int _inFlight;

        /// <summary>Se há algum número voando (a barra espera ele chegar para encher).</summary>
        public bool HasInFlight => _inFlight > 0;

        /// <summary>Liga aos eventos de morte da simulação.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.EnemyDied += OnEnemyDied;
        }

        /// <summary>Para de escutar a simulação e recolhe os números no ar.</summary>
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
                TMP_Text text = Instantiate(_template, _container);
                text.gameObject.SetActive(false);
                _items[i] = new Item { Rect = text.rectTransform, Text = text };
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnEnemyDied(EnemyDiedEvent data)
        {
            if (!(data.ExperienceReward > 0d))
            {
                return;
            }

            int index = FindFreeItem();
            if (index < 0 || !TryWorldToLocal(data.X, data.Y + _spawnHeight, out Vector2 start))
            {
                return; // sem número: a barra atualiza sozinha (ExperienceChanged sem nada no ar)
            }

            ref Item item = ref _items[index];
            _textBuffer.Clear().Append(Prefix);
            NumberFormatter.AppendAbbreviated(_textBuffer, data.ExperienceReward);
            _textBuffer.Append(Suffix);
            item.Text.SetText(_textBuffer);
            item.Start = start;
            item.Elapsed = 0f;
            item.Active = true;
            item.Rect.anchoredPosition = start;
            item.Rect.localScale = Vector3.one;
            item.Rect.gameObject.SetActive(true);
            _inFlight++;
        }

        private void Update()
        {
            if (_inFlight == 0)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            Vector2 targetPosition = TargetLocalPosition();
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i].Active)
                {
                    Animate(ref _items[i], deltaTime, targetPosition);
                }
            }
        }

        // Duas fases: sobe devagar (desacelerando) e depois voa acelerando até a barra, encolhendo.
        private void Animate(ref Item item, float deltaTime, Vector2 targetPosition)
        {
            item.Elapsed += deltaTime;
            Vector2 risen = item.Start + new Vector2(0f, _riseDistance);
            if (item.Elapsed < _riseDuration)
            {
                // Desaceleração: t' = 1 − (1 − t)².
                float t = item.Elapsed / _riseDuration;
                float eased = 1f - (1f - t) * (1f - t);
                item.Rect.anchoredPosition = Vector2.LerpUnclamped(item.Start, risen, eased);
                return;
            }

            float flight = (item.Elapsed - _riseDuration) / _flyDuration;
            if (flight >= 1f)
            {
                Arrive(ref item);
                return;
            }

            // Aceleração: t' = t². Curva quadrática com o ponto de controle acima do caminho,
            // para o número fazer um arco em vez de uma reta.
            float easedFlight = flight * flight;
            Vector2 control = new Vector2(risen.x, Mathf.Max(risen.y, targetPosition.y));
            Vector2 a = Vector2.LerpUnclamped(risen, control, easedFlight);
            Vector2 b = Vector2.LerpUnclamped(control, targetPosition, easedFlight);
            item.Rect.anchoredPosition = Vector2.LerpUnclamped(a, b, easedFlight);
            float scale = Mathf.Lerp(1f, _arrivalScale, easedFlight);
            item.Rect.localScale = new Vector3(scale, scale, 1f);
        }

        private void Arrive(ref Item item)
        {
            Deactivate(ref item);
            if (_bar != null)
            {
                _bar.Sync();
                _bar.Punch();
            }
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

        // Centro da barra no espaço local deste retângulo. Lido a cada quadro porque a barra pode
        // mudar de lugar (janela redimensionada no PC, entalhe do celular).
        private Vector2 TargetLocalPosition()
        {
            Vector3 world = _target.TransformPoint(_target.rect.center);
            return _container.InverseTransformPoint(world);
        }
    }
}
