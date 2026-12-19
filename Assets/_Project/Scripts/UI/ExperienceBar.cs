using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Barra de XP do herói, embaixo da barra do topo. Mostra quanto falta para o próximo nível
    /// ("12 / 30 XP") e enche com animação quando o XP de um abate chega até ela.
    /// </summary>
    /// <remarks>
    /// Só mostra: o XP e o necessário vêm prontos do Core (<c>HeroProgression</c>). Quando há números
    /// "+X XP" voando (<see cref="ExperienceFlyout"/>), a barra espera o número chegar para encher,
    /// assim o jogador vê o XP sair do monstro e entrar na barra. Ao subir de nível a barra enche até
    /// o fim, volta a zero e continua. Só trabalha no Update enquanto anima.
    /// Regra em <c>docs/regras/progressao.md</c>.
    /// </remarks>
    public sealed class ExperienceBar : MonoBehaviour
    {
        private const int TextBufferCapacity = 32;
        private const string Separator = " / ";
        private const string Suffix = " XP";
        private const float FullFraction = 1f;
        private const float SnapThreshold = 0.001f;

        [SerializeField, Tooltip("Preenchimento: âncora esquerda fixa, a direita vai de 0 a 1.")]
        private RectTransform _fill;

        [SerializeField, Tooltip("Texto \"12 / 30 XP\".")]
        private TMP_Text _text;

        [SerializeField, Tooltip("Opcional. Números que voam até a barra; enquanto houver algum no ar, a barra espera.")]
        private ExperienceFlyout _flyout;

        [SerializeField, Tooltip("Parte que dá um pulinho quando o XP chega.")]
        private RectTransform _punchTarget;

        [SerializeField, Min(0.1f), Tooltip("Velocidade de enchimento, em barras por segundo.")]
        private float _fillSpeed = 1.6f;

        [SerializeField, Range(0f, 0.5f), Tooltip("Quanto a barra cresce no pulinho (0,08 = 8%).")]
        private float _punchScale = 0.08f;

        [SerializeField, Min(0.01f), Tooltip("Duração do pulinho, em segundos.")]
        private float _punchDuration = 0.2f;

        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);
        private GameSimulation _simulation;
        private int _shownLevel;
        private float _shownFraction;
        private int _targetLevel;
        private float _targetFraction;
        private float _punchTimeLeft;
        private bool _pendingSync;

        /// <summary>Liga a barra a uma simulação e mostra o XP atual, sem animação.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.ExperienceChanged += OnExperienceChanged;

            Sync();
            _shownLevel = _targetLevel;
            _shownFraction = _targetFraction;
            ApplyFill();
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.ExperienceChanged -= OnExperienceChanged;
            _simulation = null;
        }

        /// <summary>
        /// Lê o XP atual do Core e passa a animar até ele. Chamado quando um número "+X XP" chega
        /// (ou direto, quando nenhum está voando).
        /// </summary>
        public void Sync()
        {
            if (_simulation == null)
            {
                return;
            }

            _pendingSync = false;
            var progression = _simulation.HeroProgression;
            _targetLevel = _simulation.World.Hero.Level;
            _targetFraction = progression.ExperienceFraction;

            _textBuffer.Clear();
            NumberFormatter.AppendAbbreviated(_textBuffer, _simulation.World.Hero.Experience);
            _textBuffer.Append(Separator);
            NumberFormatter.AppendAbbreviated(_textBuffer, progression.ExperienceToNextLevel);
            _textBuffer.Append(Suffix);
            _text.SetText(_textBuffer);
        }

        /// <summary>Dá o pulinho de "XP chegou".</summary>
        public void Punch()
        {
            _punchTimeLeft = _punchDuration;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnExperienceChanged()
        {
            // Com número voando, espera ele chegar (o flyout chama Sync). Sem flyout, atualiza já.
            if (_flyout != null && _flyout.HasInFlight)
            {
                _pendingSync = true;
                return;
            }

            Sync();
        }

        private void Update()
        {
            // Se os números acabaram sem sincronizar (ex.: pool cheio), não deixa a barra parada para trás.
            if (_pendingSync && (_flyout == null || !_flyout.HasInFlight))
            {
                Sync();
            }

            AnimateFill(Time.unscaledDeltaTime);
            AnimatePunch(Time.unscaledDeltaTime);
        }

        private void AnimateFill(float deltaTime)
        {
            bool levelBehind = _shownLevel < _targetLevel;
            if (!levelBehind && Mathf.Abs(_shownFraction - _targetFraction) < SnapThreshold)
            {
                return;
            }

            // Subiu de nível: enche até o fim, volta a zero no nível seguinte e segue até o alvo.
            float goal = levelBehind ? FullFraction : _targetFraction;
            _shownFraction = Mathf.MoveTowards(_shownFraction, goal, _fillSpeed * deltaTime);
            if (levelBehind && _shownFraction >= FullFraction)
            {
                _shownLevel++;
                _shownFraction = 0f;
                Punch();
            }
            else if (!levelBehind && _shownLevel > _targetLevel)
            {
                _shownLevel = _targetLevel; // save carregado com nível menor: só acompanha
            }

            ApplyFill();
        }

        private void AnimatePunch(float deltaTime)
        {
            if (_punchTarget == null || _punchTimeLeft <= 0f)
            {
                return;
            }

            _punchTimeLeft = Mathf.Max(0f, _punchTimeLeft - deltaTime);
            // Sobe e desce numa meia senoide: escala = 1 + força × sen(π × progresso).
            float progress = 1f - _punchTimeLeft / _punchDuration;
            float scale = 1f + _punchScale * Mathf.Sin(progress * Mathf.PI);
            _punchTarget.localScale = new Vector3(scale, scale, 1f);
        }

        private void ApplyFill()
        {
            Vector2 anchorMax = _fill.anchorMax;
            anchorMax.x = _shownFraction;
            _fill.anchorMax = anchorMax;
        }
    }
}
