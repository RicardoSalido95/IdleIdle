using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// HUD principal: ouro, fase, nível e vida do herói, e a barra de XP com os números "+X XP".
    /// </summary>
    /// <remarks>
    /// Só mostra: os textos mudam apenas quando o Core avisa por evento (nunca todo frame).
    /// O nível sobe sozinho com o XP (não há botão); a barra e os números são ligados aqui
    /// junto com a HUD.
    /// </remarks>
    public sealed class HudPresenter : MonoBehaviour
    {
        private const int TextBufferCapacity = 32;
        private const string StagePrefix = "Fase ";
        private const string LevelPrefix = "Nível ";
        private const string HealthPrefix = "Vida ";
        private const char HealthSeparator = '/';

        [SerializeField]
        private TMP_Text _goldText;

        [SerializeField]
        private TMP_Text _stageText;

        [SerializeField]
        private TMP_Text _heroLevelText;

        [SerializeField, Tooltip("Opcional. Vida atual / máxima do herói.")]
        private TMP_Text _heroHealthText;

        [SerializeField, Tooltip("Opcional. Barra de XP.")]
        private ExperienceBar _experienceBar;

        [SerializeField, Tooltip("Opcional. Números \"+X XP\" que voam até a barra.")]
        private ExperienceFlyout _experienceFlyout;

        [SerializeField, Tooltip("Opcional. Números de dano que saltam de quem apanhou.")]
        private DamageNumbers _damageNumbers;

        [SerializeField, Tooltip("Opcional. Moedas que voam do monstro até o ouro.")]
        private GoldFlyout _goldFlyout;

        [SerializeField, Tooltip("Opcional. Anúncio de fase nova, monstro novo e chefe no meio da tela.")]
        private AnnouncementBanner _announcements;

        [SerializeField, Tooltip("Opcional. Pulo do texto do nível quando o herói sobe.")]
        private UiPunch _levelPunch;

        // Um buffer reaproveitado para todos os textos: SetText(StringBuilder) copia o conteúdo.
        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);

        // Vida mostrada agora (inteiro arredondado para cima), para a cura só reescrever quando muda.
        private long _shownHealth = -1;
        private int _shownLevel;
        private GameSimulation _simulation;

        /// <summary>Liga a HUD a uma simulação e mostra os valores atuais.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;

            GameEvents events = simulation.Events;
            events.GoldChanged += OnGoldChanged;
            events.StageChanged += OnStageChanged;
            events.HeroLevelChanged += OnHeroLevelChanged;
            events.HeroHit += OnHeroHit;
            events.HeroHealed += OnHeroHealed;
            events.HeroDefeated += RefreshHeroHealth;
            events.AttributesChanged += RefreshHeroHealth; // ponto em Vida muda a vida máxima

            if (_experienceFlyout != null)
            {
                _experienceFlyout.Bind(simulation);
            }

            if (_damageNumbers != null)
            {
                _damageNumbers.Bind(simulation);
            }

            if (_goldFlyout != null)
            {
                _goldFlyout.Bind(simulation);
            }

            if (_announcements != null)
            {
                _announcements.Bind(simulation);
            }

            if (_experienceBar != null)
            {
                _experienceBar.Bind(simulation);
            }

            OnGoldChanged(simulation.World.Wallet.Gold);
            OnStageChanged(simulation.World.Stage.Number);
            _shownLevel = simulation.World.Hero.Level; // o nível atual não pula, só os próximos
            OnHeroLevelChanged(simulation.World.Hero.Level);
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            GameEvents events = _simulation.Events;
            events.GoldChanged -= OnGoldChanged;
            events.StageChanged -= OnStageChanged;
            events.HeroLevelChanged -= OnHeroLevelChanged;
            events.HeroHit -= OnHeroHit;
            events.HeroHealed -= OnHeroHealed;
            events.HeroDefeated -= RefreshHeroHealth;
            events.AttributesChanged -= RefreshHeroHealth;

            if (_experienceFlyout != null)
            {
                _experienceFlyout.Unbind();
            }

            if (_damageNumbers != null)
            {
                _damageNumbers.Unbind();
            }

            if (_goldFlyout != null)
            {
                _goldFlyout.Unbind();
            }

            if (_announcements != null)
            {
                _announcements.Unbind();
            }

            if (_experienceBar != null)
            {
                _experienceBar.Unbind();
            }

            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnGoldChanged(double gold)
        {
            _textBuffer.Clear();
            NumberFormatter.AppendAbbreviated(_textBuffer, gold);
            _goldText.SetText(_textBuffer);
        }

        private void OnStageChanged(int stage)
        {
            _textBuffer.Clear().Append(StagePrefix);
            NumberFormatter.AppendInteger(_textBuffer, stage);
            _stageText.SetText(_textBuffer);
        }

        private void OnHeroLevelChanged(int level)
        {
            _textBuffer.Clear().Append(LevelPrefix);
            NumberFormatter.AppendInteger(_textBuffer, level);
            _heroLevelText.SetText(_textBuffer);
            if (level > _shownLevel && _levelPunch != null)
            {
                _levelPunch.Punch();
            }

            _shownLevel = level;
            RefreshHeroHealth(); // subir de nível aumenta a vida máxima
        }

        private void OnHeroHit(HeroHitEvent data) => RefreshHeroHealth();

        // Roubo de vida: cura a cada acerto. Só reescreve o texto quando o número inteiro mostrado muda.
        private void OnHeroHealed(float amount)
        {
            var hero = _simulation.World.Hero;
            long shown = (long)Mathf.Ceil(Mathf.Max(0f, hero.Health));
            if (shown == _shownHealth)
            {
                return;
            }

            RefreshHeroHealth();
        }

        private void RefreshHeroHealth()
        {
            if (_heroHealthText == null || _simulation == null)
            {
                return;
            }

            // Vida arredondada para cima: 0,4 de vida ainda aparece como 1, não como 0.
            var hero = _simulation.World.Hero;
            _textBuffer.Clear().Append(HealthPrefix);
            NumberFormatter.AppendInteger(_textBuffer, (long)Mathf.Ceil(Mathf.Max(0f, hero.Health)));
            _textBuffer.Append(HealthSeparator);
            NumberFormatter.AppendInteger(_textBuffer, (long)Mathf.Ceil(hero.Stats.MaxHealth));
            _heroHealthText.SetText(_textBuffer);
            _shownHealth = (long)Mathf.Ceil(Mathf.Max(0f, hero.Health));
        }
    }
}
