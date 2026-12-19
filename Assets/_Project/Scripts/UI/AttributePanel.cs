using System;
using System.Text;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Stats;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Aba de atributos na parte de baixo da tela. Fechada mostra só o cabeçalho (pontos livres e o
    /// botão de subir nível); tocada, cresce até a metade da tela e mostra Força, Vida, Defesa e
    /// Velocidade de ataque, cada um com o valor atual e um botão "+" para gastar ponto.
    /// </summary>
    /// <remarks>
    /// Só mostra e repassa ações: os pontos disponíveis e os atributos vêm prontos do Core, e o "+"
    /// só chama <see cref="GameSimulation.TrySpendAttributePoint"/>. Textos mudam apenas por evento.
    /// A câmera do mundo se ajusta à altura da aba (ver <see cref="ViewportInsetProbe"/>), então a aba
    /// nunca cobre o herói e os monstros. Regra em <c>docs/regras/atributos.md</c>.
    /// </remarks>
    public sealed class AttributePanel : MonoBehaviour
    {
        private const int TextBufferCapacity = 48;
        private const string PointsSuffixOne = " ponto";
        private const string PointsSuffixMany = " pontos";
        private const string AttackPrefix = "Ataque ";
        private const string HealthPrefix = "Vida máx. ";
        private const string DefensePrefix = "Defesa ";
        private const string SpeedSuffix = " ataques/s";
        private const char SpentPrefix = '+';
        private const float ChevronOpenDegrees = 180f;
        private const float SnapThreshold = 0.5f;

        /// <summary>Uma linha da aba: um atributo, o valor atual, os pontos gastos e o botão "+".</summary>
        [Serializable]
        public struct AttributeRow
        {
            /// <summary>Atributo da linha.</summary>
            public HeroAttribute Attribute;

            /// <summary>Valor resultante (ex.: "Ataque 22").</summary>
            public TMP_Text ValueText;

            /// <summary>Pontos gastos (ex.: "+4").</summary>
            public TMP_Text SpentText;

            /// <summary>Botão de gastar um ponto.</summary>
            public Button PlusButton;
        }

        [SerializeField, Tooltip("A própria aba: âncora embaixo, a altura é animada.")]
        private RectTransform _sheet;

        [SerializeField, Tooltip("Área que define 'metade da tela' (a Safe Area).")]
        private RectTransform _heightReference;

        [SerializeField, Tooltip("Botão do cabeçalho que abre e fecha a aba.")]
        private Button _toggleButton;

        [SerializeField, Tooltip("Seta que gira ao abrir.")]
        private RectTransform _chevron;

        [SerializeField, Tooltip("Conteúdo abaixo do cabeçalho; só recebe toque com a aba aberta.")]
        private CanvasGroup _body;

        [SerializeField, Tooltip("Pontos livres no cabeçalho.")]
        private TMP_Text _pointsText;

        [SerializeField]
        private AttributeRow[] _rows = Array.Empty<AttributeRow>();

        [SerializeField, Min(0f), Tooltip("Altura fechada (só o cabeçalho), em pixels de referência.")]
        private float _collapsedHeight = 190f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Altura aberta, em fração da área de referência.")]
        private float _expandedFraction = 0.5f;

        [SerializeField, Min(0.01f), Tooltip("Rapidez da animação de abrir e fechar.")]
        private float _animationSpeed = 14f;

        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);
        private UnityAction[] _plusHandlers = Array.Empty<UnityAction>();
        private GameSimulation _simulation;
        private bool _expanded;
        private bool _animating = true;

        /// <summary>Se a aba está aberta (ou abrindo).</summary>
        public bool IsExpanded => _expanded;

        /// <summary>Liga a aba a uma simulação e mostra os valores atuais.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.AttributesChanged += Refresh;
            _toggleButton.onClick.AddListener(Toggle);

            _plusHandlers = new UnityAction[_rows.Length];
            for (int i = 0; i < _rows.Length; i++)
            {
                HeroAttribute attribute = _rows[i].Attribute;
                // Uma closure por linha, criada só no Bind (nunca no meio do jogo).
                _plusHandlers[i] = () => _simulation.TrySpendAttributePoint(attribute);
                _rows[i].PlusButton.onClick.AddListener(_plusHandlers[i]);
            }

            Refresh();
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.AttributesChanged -= Refresh;
            _toggleButton.onClick.RemoveListener(Toggle);
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].PlusButton.onClick.RemoveListener(_plusHandlers[i]);
            }

            _simulation = null;
        }

        /// <summary>Abre ou fecha a aba.</summary>
        public void Toggle()
        {
            SetExpanded(!_expanded);
        }

        /// <summary>Abre ou fecha a aba, com animação.</summary>
        public void SetExpanded(bool expanded)
        {
            _expanded = expanded;
            _animating = true;
            _body.interactable = expanded;
            _body.blocksRaycasts = expanded;
            if (_chevron != null)
            {
                _chevron.localRotation = Quaternion.Euler(0f, 0f, expanded ? ChevronOpenDegrees : 0f);
            }
        }

        private void Awake()
        {
            SetExpanded(false);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        // Só trabalha durante a animação ou quando a área de referência muda de tamanho.
        private void Update()
        {
            float target = TargetHeight();
            Vector2 size = _sheet.sizeDelta;
            if (!_animating && Mathf.Abs(size.y - target) < SnapThreshold)
            {
                return;
            }

            // Aproximação exponencial independente da taxa de quadros: fração = 1 − e^(−velocidade × dt).
            float fraction = 1f - Mathf.Exp(-_animationSpeed * Time.unscaledDeltaTime);
            size.y = Mathf.Lerp(size.y, target, fraction);
            if (Mathf.Abs(size.y - target) < SnapThreshold)
            {
                size.y = target;
                _animating = false;
            }

            _sheet.sizeDelta = size;
        }

        private float TargetHeight()
        {
            if (!_expanded)
            {
                return _collapsedHeight;
            }

            float referenceHeight = _heightReference != null ? _heightReference.rect.height : 0f;
            return Mathf.Max(_collapsedHeight, referenceHeight * _expandedFraction);
        }

        private void Refresh()
        {
            if (_simulation == null)
            {
                return;
            }

            int available = _simulation.HeroProgression.AvailableAttributePoints;
            _textBuffer.Clear();
            NumberFormatter.AppendInteger(_textBuffer, available);
            _textBuffer.Append(available == 1 ? PointsSuffixOne : PointsSuffixMany);
            _pointsText.SetText(_textBuffer);

            var hero = _simulation.World.Hero;
            for (int i = 0; i < _rows.Length; i++)
            {
                AttributeRow row = _rows[i];
                WriteValue(row.Attribute, hero.Stats);
                row.ValueText.SetText(_textBuffer);

                _textBuffer.Clear().Append(SpentPrefix);
                NumberFormatter.AppendInteger(_textBuffer, hero.Attributes.Get(row.Attribute));
                row.SpentText.SetText(_textBuffer);

                row.PlusButton.interactable = available > 0;
            }
        }

        // Escreve no buffer o valor do atributo de combate que o ponto melhora.
        private void WriteValue(HeroAttribute attribute, in CombatStats stats)
        {
            _textBuffer.Clear();
            switch (attribute)
            {
                case HeroAttribute.Strength:
                    _textBuffer.Append(AttackPrefix);
                    NumberFormatter.AppendInteger(_textBuffer, (long)Mathf.Round(stats.Attack));
                    break;
                case HeroAttribute.Vitality:
                    _textBuffer.Append(HealthPrefix);
                    NumberFormatter.AppendInteger(_textBuffer, (long)Mathf.Ceil(stats.MaxHealth));
                    break;
                case HeroAttribute.Defense:
                    _textBuffer.Append(DefensePrefix);
                    NumberFormatter.AppendInteger(_textBuffer, (long)Mathf.Round(stats.Defense));
                    break;
                case HeroAttribute.AttackSpeed:
                    NumberFormatter.AppendTwoDecimals(_textBuffer, stats.AttacksPerSecond);
                    _textBuffer.Append(SpeedSuffix);
                    break;
            }
        }
    }
}
