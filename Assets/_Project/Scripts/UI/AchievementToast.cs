using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Aviso curto "Conquista: Derrote 100 monstros (+2% dano e ouro)" quando uma conquista é
    /// desbloqueada. Aparece, fica alguns segundos e some sozinho; não recebe toque.
    /// Regra em <c>docs/regras/conquistas.md</c>.
    /// </summary>
    /// <remarks>
    /// Só trabalha enquanto visível: o <c>Update</c> desliga o componente quando o aviso some. Se várias
    /// conquistas saem juntas, mostra a última (o painel de conquistas tem a lista toda).
    /// </remarks>
    public sealed class AchievementToast : MonoBehaviour
    {
        private const int TextCapacity = 96;

        [SerializeField, Tooltip("Grupo do aviso, para o fade.")]
        private CanvasGroup _group;

        [SerializeField, Tooltip("Texto do aviso.")]
        private TMP_Text _text;

        [SerializeField, Min(0.1f), Tooltip("Segundos com o aviso cheio na tela.")]
        private float _holdSeconds = 2.5f;

        [SerializeField, Min(0.01f), Tooltip("Segundos de fade de saída.")]
        private float _fadeSeconds = 0.5f;

        private readonly StringBuilder _buffer = new StringBuilder(TextCapacity);
        private GameSimulation _simulation;
        private float _age;

        /// <summary>Liga o aviso à simulação. Começa escondido.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            simulation.Events.AchievementUnlocked += OnAchievementUnlocked;
            Hide();
        }

        /// <summary>Para de escutar a simulação.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.AchievementUnlocked -= OnAchievementUnlocked;
            _simulation = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnAchievementUnlocked(int index)
        {
            var definition = _simulation.World.Achievements.Definition(index);
            _buffer.Clear().Append("<color=#FFD159>Conquista!</color> ");
            ProgressText.AppendAchievementName(_buffer, definition);
            _buffer.Append(" (");
            ProgressText.AppendBonus(_buffer, definition.Bonus);
            _buffer.Append(')');
            _text.SetText(_buffer);

            _age = 0f;
            _group.alpha = 1f;
            enabled = true;
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            float fade = (_age - _holdSeconds) / _fadeSeconds;
            if (fade >= 1f)
            {
                Hide();
                return;
            }

            _group.alpha = fade > 0f ? 1f - fade : 1f;
        }

        private void Hide()
        {
            _group.alpha = 0f;
            enabled = false;
        }
    }
}
