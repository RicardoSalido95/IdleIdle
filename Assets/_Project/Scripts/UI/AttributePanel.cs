using System;
using System.Text;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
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
    /// Aba de atributos na parte de baixo da tela. Fechada mostra só o cabeçalho (título e ouro
    /// disponível); tocada, cresce até a metade da tela e mostra a escolha de quantidade
    /// (+1, +10, +100, Máx) e uma linha por atributo (oito, numa lista que rola), cada uma com o valor atual e
    /// um botão que compra a quantidade escolhida com ouro, mostrando quantos pontos e o preço.
    /// </summary>
    /// <remarks>
    /// Só mostra e repassa ações: preços e atributos vêm prontos do Core, e o botão só chama
    /// <see cref="GameSimulation.TryBuyAttributePoints"/> com a quantidade escolhida (o Core limita
    /// ao que o ouro paga). Textos mudam apenas por evento (ouro, atributos) ou ao trocar a quantidade.
    /// A câmera do mundo se ajusta à altura da aba (ver <see cref="ViewportInsetProbe"/>), então a aba
    /// nunca cobre o herói e os monstros. Regra em <c>docs/regras/atributos.md</c>.
    /// </remarks>
    public sealed class AttributePanel : MonoBehaviour
    {
        private const int TextBufferCapacity = 48;
        private const string GoldSuffix = " de ouro";
        private const char CountPrefix = '+';
        private const string AttackPrefix = "Ataque ";
        private const string HealthPrefix = "Vida máx. ";
        private const string DefensePrefix = "Defesa ";
        private const string SpeedSuffix = " ataques/s";
        private const string CritChancePrefix = "Crítico ";
        private const string CritDamagePrefix = "Dano crítico x";
        private const string LifeStealPrefix = "Cura ";
        private const string LifeStealSuffix = " do dano";
        private const string GreedPrefix = "Ouro +";
        private const char SpentPrefix = '+';
        private const string MultiShotPrefix = "2ª flecha ";
        private const string PiercingPrefix = "Atravessa ";
        private const string RicochetPrefix = "Quica ";
        private const string LockedPrefix = "Libera no nível ";
        private const string MaxedLabel = "Máx";
        private const string MaxedCost = "—";
        private const float ChevronOpenDegrees = 180f;
        private const float SnapThreshold = 0.5f;

        /// <summary>Uma linha da aba: um atributo, o valor atual, os pontos comprados e o botão de compra.</summary>
        [Serializable]
        public struct AttributeRow
        {
            /// <summary>Atributo da linha.</summary>
            public HeroAttribute Attribute;

            /// <summary>Valor resultante (ex.: "Ataque 22").</summary>
            public TMP_Text ValueText;

            /// <summary>Pontos comprados (ex.: "+4").</summary>
            public TMP_Text SpentText;

            /// <summary>Botão que compra a quantidade escolhida.</summary>
            public Button PlusButton;

            /// <summary>No botão: quantos pontos o toque compra (ex.: "+10").</summary>
            public TMP_Text CountText;

            /// <summary>No botão: preço em ouro desses pontos.</summary>
            public TMP_Text CostText;
        }

        /// <summary>Uma opção de quantidade (+1, +10, +100, Máx): quantos pontos o "+" gasta por toque.</summary>
        [Serializable]
        public struct AmountOption
        {
            /// <summary>Pontos pedidos por toque; <see cref="AttributeSpendAmounts.All"/> = o máximo possível.</summary>
            public int Amount;

            /// <summary>Botão que escolhe esta opção.</summary>
            public Button Button;

            /// <summary>Fundo do botão, que muda de cor quando a opção está escolhida.</summary>
            public Image Background;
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

        [SerializeField, Tooltip("Ouro disponível, no cabeçalho.")]
        private TMP_Text _goldText;

        [SerializeField]
        private AttributeRow[] _rows = Array.Empty<AttributeRow>();

        [SerializeField, Tooltip("Opções de quantidade, na ordem da tela. A primeira começa escolhida.")]
        private AmountOption[] _amountOptions = Array.Empty<AmountOption>();

        [SerializeField, Tooltip("Cor do botão de quantidade escolhido.")]
        private Color _amountSelectedColor = new Color(0.95f, 0.7f, 0.15f);

        [SerializeField, Tooltip("Cor dos botões de quantidade não escolhidos.")]
        private Color _amountNormalColor = new Color(1f, 1f, 1f, 0.12f);

        [SerializeField, Min(0f), Tooltip("Altura fechada (só o cabeçalho), em pixels de referência.")]
        private float _collapsedHeight = 190f;

        [SerializeField, Range(0.1f, 1f), Tooltip("Altura aberta, em fração da área de referência.")]
        private float _expandedFraction = 0.5f;

        [SerializeField, Min(0.01f), Tooltip("Rapidez da animação de abrir e fechar.")]
        private float _animationSpeed = 14f;

        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);
        private UnityAction[] _plusHandlers = Array.Empty<UnityAction>();
        private UnityAction[] _amountHandlers = Array.Empty<UnityAction>();
        private int _selectedAmountIndex;
        private GameSimulation _simulation;
        private bool _expanded;
        private bool _animating = true;

        /// <summary>Se a aba está aberta (ou abrindo).</summary>
        public bool IsExpanded => _expanded;

        /// <summary>Pontos que um toque no "+" pede agora (1 se não houver opções configuradas).</summary>
        public int SelectedAmount =>
            _amountOptions.Length > 0 ? _amountOptions[_selectedAmountIndex].Amount : 1;

        /// <summary>Liga a aba a uma simulação e mostra os valores atuais.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.AttributesChanged += Refresh;
            simulation.Events.GoldChanged += OnGoldChanged;
            _toggleButton.onClick.AddListener(Toggle);

            _plusHandlers = new UnityAction[_rows.Length];
            for (int i = 0; i < _rows.Length; i++)
            {
                HeroAttribute attribute = _rows[i].Attribute;
                // Uma closure por linha, criada só no Bind (nunca no meio do jogo).
                _plusHandlers[i] = () => _simulation.TryBuyAttributePoints(attribute, SelectedAmount);
                _rows[i].PlusButton.onClick.AddListener(_plusHandlers[i]);
            }

            _amountHandlers = new UnityAction[_amountOptions.Length];
            for (int i = 0; i < _amountOptions.Length; i++)
            {
                int index = i;
                _amountHandlers[i] = () => SelectAmount(index);
                _amountOptions[i].Button.onClick.AddListener(_amountHandlers[i]);
            }

            SelectAmount(_selectedAmountIndex);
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
            _simulation.Events.GoldChanged -= OnGoldChanged;
            _toggleButton.onClick.RemoveListener(Toggle);
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].PlusButton.onClick.RemoveListener(_plusHandlers[i]);
            }

            for (int i = 0; i < _amountOptions.Length; i++)
            {
                _amountOptions[i].Button.onClick.RemoveListener(_amountHandlers[i]);
            }

            _simulation = null;
        }

        /// <summary>
        /// Escolhe quantos pontos o "+" gasta (índice em <c>_amountOptions</c>) e destaca o botão.
        /// A escolha vale só para esta sessão; ao abrir o jogo volta para a primeira opção.
        /// </summary>
        public void SelectAmount(int index)
        {
            if (_amountOptions.Length == 0)
            {
                return;
            }

            _selectedAmountIndex = Mathf.Clamp(index, 0, _amountOptions.Length - 1);
            for (int i = 0; i < _amountOptions.Length; i++)
            {
                Image background = _amountOptions[i].Background;
                if (background != null)
                {
                    background.color = i == _selectedAmountIndex ? _amountSelectedColor : _amountNormalColor;
                }
            }

            Refresh(); // os botões mostram quantos pontos e o preço da quantidade escolhida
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

            _textBuffer.Clear();
            NumberFormatter.AppendAbbreviated(_textBuffer, _simulation.World.Wallet.Gold);
            _textBuffer.Append(GoldSuffix);
            _goldText.SetText(_textBuffer);

            var hero = _simulation.World.Hero;
            int requested = SelectedAmount;
            for (int i = 0; i < _rows.Length; i++)
            {
                AttributeRow row = _rows[i];
                WriteValue(row.Attribute, hero);
                row.ValueText.SetText(_textBuffer);

                _textBuffer.Clear().Append(SpentPrefix);
                NumberFormatter.AppendInteger(_textBuffer, hero.Attributes.Get(row.Attribute));
                row.SpentText.SetText(_textBuffer);

                RefreshBuyButton(row, requested);
            }
        }

        // Botão de compra: "+N" (quantos o toque compra agora) e o preço em ouro. Sem ouro nem para
        // um ponto, fica desabilitado e mostra o preço do pedido, para o jogador saber quanto falta.
        private void RefreshBuyButton(in AttributeRow row, int requested)
        {
            var progression = _simulation.HeroProgression;
            double cost = progression.PurchaseCost(row.Attribute, requested, out int count);
            row.PlusButton.interactable = count > 0;

            // Passiva no teto: o botão mostra "Máx" e nenhum preço.
            if (progression.IsMaxed(row.Attribute))
            {
                // Comparação explícita com null: o ?. ignora o "null" do Unity em objetos destruídos.
                if (row.CountText != null)
                {
                    row.CountText.SetText(MaxedLabel);
                }

                if (row.CostText != null)
                {
                    row.CostText.SetText(MaxedCost);
                }

                return;
            }

            if (row.CountText != null)
            {
                int shown = count > 0 ? count : (requested == AttributeSpendAmounts.All ? 1 : requested);
                _textBuffer.Clear().Append(CountPrefix);
                NumberFormatter.AppendInteger(_textBuffer, shown);
                row.CountText.SetText(_textBuffer);
            }

            if (row.CostText != null)
            {
                _textBuffer.Clear();
                NumberFormatter.AppendAbbreviated(_textBuffer, cost);
                row.CostText.SetText(_textBuffer);
            }
        }

        private void OnGoldChanged(double gold) => Refresh();

        // Escreve no buffer o valor do atributo de combate que o ponto melhora.
        // Passiva: "Libera no nível 10" enquanto trancada; depois a chance atual ("Atravessa 16%"), que vem da
        // fórmula do Core.
        private void WritePassive(HeroAttribute attribute, HeroState hero, string prefix)
        {
            var progression = _simulation.HeroProgression;
            if (!progression.IsUnlocked(attribute))
            {
                _textBuffer.Append(LockedPrefix);
                NumberFormatter.AppendInteger(_textBuffer, progression.UnlockLevel(attribute));
                return;
            }

            PassiveSkillConfig config = _simulation.Config.Passives.For(attribute);
            _textBuffer.Append(prefix);
            RulesText.AppendPercent(_textBuffer, PassiveFormula.Chance(config, hero.Attributes.Get(attribute)));
        }

        private void WriteValue(HeroAttribute attribute, HeroState hero)
        {
            CombatStats stats = hero.Stats;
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
                case HeroAttribute.Precision:
                    _textBuffer.Append(CritChancePrefix);
                    RulesText.AppendPercent(_textBuffer, stats.CritChance);
                    break;
                case HeroAttribute.CritDamage:
                    _textBuffer.Append(CritDamagePrefix);
                    NumberFormatter.AppendTwoDecimals(_textBuffer, stats.CritMultiplier);
                    break;
                case HeroAttribute.LifeSteal:
                    _textBuffer.Append(LifeStealPrefix);
                    RulesText.AppendPercent(_textBuffer, stats.LifeSteal);
                    _textBuffer.Append(LifeStealSuffix);
                    break;
                case HeroAttribute.Greed:
                    // Só mostra: o multiplicador vem da fórmula do Core.
                    _textBuffer.Append(GreedPrefix);
                    RulesText.AppendPercent(_textBuffer, AttributeFormula.GoldMultiplier(hero.Attributes, _simulation.Config.Attributes) - 1d);
                    break;
                case HeroAttribute.MultiShot:
                    WritePassive(attribute, hero, MultiShotPrefix);
                    break;
                case HeroAttribute.Piercing:
                    WritePassive(attribute, hero, PiercingPrefix);
                    break;
                case HeroAttribute.Ricochet:
                    WritePassive(attribute, hero, RicochetPrefix);
                    break;
            }
        }
    }
}
