using System;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// Barra das habilidades ativas, no cabeçalho da aba de atributos: um botão por habilidade com o
    /// relógio da recarga e o botão <b>Auto</b>, que liga e desliga o uso automático.
    /// Toque ou clique usa a habilidade; no PC as teclas 1 a 4 também (atalho extra, nunca o único jeito).
    /// Regra em <c>docs/regras/habilidades.md</c>.
    /// </summary>
    /// <remarks>
    /// Só mostra e repassa ações para <see cref="GameSimulation"/>. O relógio (preenchimento radial) é
    /// atualizado a cada frame porque anda continuamente, mas só mexe num float; os textos só são
    /// refeitos quando o número mostrado muda (segundos inteiros, nível que libera).
    /// </remarks>
    public sealed class SkillBar : MonoBehaviour
    {
        private const int NothingShown = int.MinValue;
        private const int ReadyShown = -1;

        /// <summary>Peças de um botão de habilidade na tela.</summary>
        [Serializable]
        public struct SkillButton
        {
            /// <summary>Habilidade que o botão usa.</summary>
            public SkillId Skill;

            /// <summary>Botão (toque e mouse).</summary>
            public Button Button;

            /// <summary>Ícone da habilidade (escurece enquanto bloqueada).</summary>
            public Image Icon;

            /// <summary>Sombra radial da recarga (preenchimento = fração que falta).</summary>
            public Image CooldownFill;

            /// <summary>Texto no meio: segundos da recarga ou "Nv 6" enquanto bloqueada.</summary>
            public TMP_Text Label;

            /// <summary>Opcional. Tecla do atalho no canto ("1"), mostrada só no PC.</summary>
            public TMP_Text KeyHint;

            /// <summary>Opcional. Moldura acesa enquanto a habilidade está valendo (Foco do caçador).</summary>
            public Image ActiveFrame;
        }

        [SerializeField, Tooltip("Um por habilidade, na ordem das teclas 1 a 4.")]
        private SkillButton[] _buttons = Array.Empty<SkillButton>();

        [SerializeField, Tooltip("Botão Auto: liga e desliga o uso automático.")]
        private Button _autoButton;

        [SerializeField]
        private Image _autoBackground;

        [SerializeField]
        private Color _autoOnColor = new Color(0.35f, 0.75f, 0.3f);

        [SerializeField]
        private Color _autoOffColor = new Color(0.3f, 0.26f, 0.22f);

        [SerializeField, Tooltip("Cor do ícone enquanto a habilidade está bloqueada pelo nível.")]
        private Color _lockedIconColor = new Color(0.25f, 0.25f, 0.25f, 1f);

        private GameSimulation _simulation;
        private UnityAction[] _clickHandlers = Array.Empty<UnityAction>();
        private int[] _shownValues = Array.Empty<int>();
        private bool[] _shownActive = Array.Empty<bool>();
        private bool _keysEnabled;

        /// <summary>Liga a barra à simulação.</summary>
        /// <param name="simulation">Simulação do jogo.</param>
        /// <param name="showKeyHints">Mostra as teclas 1 a 4 nos botões (PC). O App decide pela plataforma.</param>
        public void Bind(GameSimulation simulation, bool showKeyHints)
        {
            Unbind();
            _simulation = simulation;
            _keysEnabled = showKeyHints;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Button.onClick.AddListener(_clickHandlers[i]);
                if (_buttons[i].KeyHint != null)
                {
                    _buttons[i].KeyHint.gameObject.SetActive(showKeyHints);
                }
            }

            _autoButton.onClick.AddListener(OnAutoClicked);
            simulation.Events.SkillAutoCastChanged += RefreshAuto;
            simulation.Events.HeroLevelChanged += OnHeroLevelChanged;
            MarkAllDirty();
            RefreshAuto();
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].Button.onClick.RemoveListener(_clickHandlers[i]);
            }

            _autoButton.onClick.RemoveListener(OnAutoClicked);
            _simulation.Events.SkillAutoCastChanged -= RefreshAuto;
            _simulation.Events.HeroLevelChanged -= OnHeroLevelChanged;
            _simulation = null;
        }

        private void Awake()
        {
            // Delegates criados uma vez: um lambda por clique alocaria a cada Bind.
            _clickHandlers = new UnityAction[_buttons.Length];
            _shownValues = new int[_buttons.Length];
            _shownActive = new bool[_buttons.Length];
            for (int i = 0; i < _buttons.Length; i++)
            {
                SkillId skill = _buttons[i].Skill;
                _clickHandlers[i] = () => Cast(skill);
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Update()
        {
            if (_simulation == null)
            {
                return;
            }

            if (_keysEnabled)
            {
                ReadShortcutKeys();
            }

            for (int i = 0; i < _buttons.Length; i++)
            {
                RefreshButton(i);
            }
        }

        // Teclas 1 a 4 (fileira de cima ou teclado numérico) usam o botão da mesma posição.
        private void ReadShortcutKeys()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    Cast(_buttons[i].Skill);
                }
            }
        }

        private void Cast(SkillId skill)
        {
            _simulation?.TryCastSkill(skill);
        }

        private void OnAutoClicked()
        {
            if (_simulation != null)
            {
                _simulation.SetSkillAutoCast(!_simulation.World.Skills.AutoCast);
            }
        }

        private void OnHeroLevelChanged(int level) => MarkAllDirty();

        private void MarkAllDirty()
        {
            for (int i = 0; i < _shownValues.Length; i++)
            {
                _shownValues[i] = NothingShown;
            }
        }

        private void RefreshButton(int index)
        {
            ref SkillButton button = ref _buttons[index];
            SkillSystem skills = _simulation.Skills;
            SkillState state = _simulation.World.Skills;
            SkillId skill = button.Skill;

            bool unlocked = skills.IsUnlocked(skill);
            float remaining = state.CooldownRemaining(skill);
            float cooldown = _simulation.Config.Skills.CooldownFor(skill);
            button.CooldownFill.fillAmount = unlocked ? SkillFormula.CooldownFraction(remaining, cooldown) : 1f;

            // Valor mostrado no texto: nível que libera (negado para não colidir com segundos), segundos
            // inteiros da recarga, ou "pronta". Só refaz o texto quando muda.
            int shown = !unlocked ? -_simulation.Config.Skills.UnlockLevelFor(skill) - 1
                : remaining > 0f ? Mathf.CeilToInt(remaining)
                : ReadyShown;
            if (shown != _shownValues[index])
            {
                _shownValues[index] = shown;
                WriteLabel(ref button, unlocked, shown);
            }

            bool active = skill == SkillId.HunterFocus && state.IsFocusActive;
            if (button.ActiveFrame != null && active != _shownActive[index])
            {
                _shownActive[index] = active;
                button.ActiveFrame.enabled = active;
            }
        }

        private void WriteLabel(ref SkillButton button, bool unlocked, int shown)
        {
            button.Icon.color = unlocked ? Color.white : _lockedIconColor;
            if (!unlocked)
            {
                button.Label.SetText("Nv {0}", -shown - 1);
            }
            else if (shown == ReadyShown)
            {
                button.Label.SetText(string.Empty);
            }
            else
            {
                button.Label.SetText("{0}", shown);
            }
        }

        private void RefreshAuto()
        {
            if (_simulation == null)
            {
                return;
            }

            bool on = _simulation.World.Skills.AutoCast;
            if (_autoBackground != null)
            {
                _autoBackground.color = on ? _autoOnColor : _autoOffColor;
            }

        }
    }
}
