using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleIdle.UI
{
    /// <summary>
    /// HUD principal: ouro, fase, nível do herói e botão de subir nível.
    /// </summary>
    /// <remarks>
    /// Só mostra e repassa ações: os textos mudam apenas quando o Core avisa por evento (nunca
    /// todo frame) e o clique só chama <see cref="GameSimulation.TryLevelUpHero"/>; o custo e a
    /// permissão vêm prontos do Core.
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

        [SerializeField]
        private TMP_Text _levelUpCostText;

        [SerializeField, Tooltip("Opcional. Vida atual / máxima do herói.")]
        private TMP_Text _heroHealthText;

        [SerializeField]
        private Button _levelUpButton;

        // Um buffer reaproveitado para todos os textos: SetText(StringBuilder) copia o conteúdo.
        private readonly StringBuilder _textBuffer = new StringBuilder(TextBufferCapacity);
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
            events.HeroDefeated += RefreshHeroHealth;
            _levelUpButton.onClick.AddListener(OnLevelUpClicked);

            OnGoldChanged(simulation.World.Wallet.Gold);
            OnStageChanged(simulation.World.Stage.Number);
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
            events.HeroDefeated -= RefreshHeroHealth;
            _levelUpButton.onClick.RemoveListener(OnLevelUpClicked);
            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnLevelUpClicked()
        {
            _simulation.TryLevelUpHero();
        }

        private void OnGoldChanged(double gold)
        {
            _textBuffer.Clear();
            NumberFormatter.AppendAbbreviated(_textBuffer, gold);
            _goldText.SetText(_textBuffer);
            RefreshLevelUpButton();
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

            _textBuffer.Clear();
            NumberFormatter.AppendAbbreviated(_textBuffer, _simulation.HeroProgression.NextLevelCost);
            _levelUpCostText.SetText(_textBuffer);
            RefreshLevelUpButton();
            RefreshHeroHealth(); // subir de nível aumenta a vida máxima
        }

        private void OnHeroHit(HeroHitEvent data) => RefreshHeroHealth();

        private void RefreshHeroHealth()
        {
            if (_heroHealthText == null)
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
        }

        private void RefreshLevelUpButton()
        {
            _levelUpButton.interactable = _simulation.HeroProgression.CanLevelUp;
        }
    }
}
