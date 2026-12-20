using System.Text;
using IdleIdle.Core.Simulation;
using IdleIdle.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Anúncio grande no meio do campo de batalha: "Fase N" (com o monstro ou o cenário novo, se houver)
    /// quando a fase sobe, e "CHEFE!" quando o chefe entra. Entra crescendo, fica um pouco e some.
    /// Vários anúncios seguidos entram numa fila curta e aparecem um depois do outro.
    /// Só mostra; não recebe toque. Regra em <c>docs/regras/efeitos-de-combate.md</c>.
    /// </summary>
    /// <remarks>
    /// A fila tem tamanho fixo e os textos de cada vaga são <see cref="StringBuilder"/> criados uma vez:
    /// nada é alocado durante o jogo. Tempo sem escala: no 3x o anúncio continua legível.
    /// </remarks>
    public sealed class AnnouncementBanner : MonoBehaviour
    {
        private const int QueueSize = 4;
        private const int TextCapacity = 48;

        private enum Style
        {
            Stage,
            Boss,
        }

        // Uma vaga da fila: estilo e os dois textos.
        private sealed class Entry
        {
            public readonly StringBuilder Title = new StringBuilder(TextCapacity);
            public readonly StringBuilder Subtitle = new StringBuilder(TextCapacity);
            public Style Style;
        }

        [SerializeField, Tooltip("Grupo do anúncio, para o fade.")]
        private CanvasGroup _group;

        [SerializeField, Tooltip("O que cresce ao entrar (título e subtítulo juntos).")]
        private RectTransform _content;

        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private TMP_Text _subtitle;

        [SerializeField, Tooltip("Cor do título de fase nova.")]
        private Color _stageColor = new Color(1f, 0.85f, 0.35f);

        [SerializeField, Tooltip("Cor do título do chefe.")]
        private Color _bossColor = new Color(1f, 0.3f, 0.25f);

        [SerializeField, Min(0.01f), Tooltip("Segundos entrando (crescendo e aparecendo).")]
        private float _enterSeconds = 0.25f;

        [SerializeField, Min(0f), Tooltip("Segundos parado na tela.")]
        private float _holdSeconds = 1.3f;

        [SerializeField, Min(0.01f), Tooltip("Segundos sumindo.")]
        private float _exitSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("Tamanho ao começar a entrar (1,6 = 60% maior).")]
        private float _enterScale = 1.6f;

        private readonly Entry[] _queue = new Entry[QueueSize];
        private GameSimulation _simulation;
        private int _head;
        private int _count;
        private int _lastStage;
        private float _age;
        private bool _showing;

        /// <summary>Liga aos eventos da simulação. A fase atual não é anunciada (só as próximas).</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;
            _lastStage = simulation.World.Stage.Number;
            simulation.Events.StageChanged += OnStageChanged;
            simulation.Events.EnemySpawned += OnEnemySpawned;
            Clear();
        }

        /// <summary>Para de escutar a simulação e esconde o anúncio.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            _simulation.Events.StageChanged -= OnStageChanged;
            _simulation.Events.EnemySpawned -= OnEnemySpawned;
            _simulation = null;
            Clear();
        }

        private void Awake()
        {
            for (int i = 0; i < QueueSize; i++)
            {
                _queue[i] = new Entry();
            }

            Clear();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        // Só fase maior que a última anunciada: Renascer (volta à 1) e carregar o save não anunciam.
        private void OnStageChanged(int stage)
        {
            bool advanced = stage > _lastStage;
            _lastStage = stage;
            if (!advanced || !TryEnqueue(Style.Stage, out Entry entry))
            {
                return;
            }

            AnnouncementText.BuildStage(entry.Title, entry.Subtitle, stage, _simulation.Config);
            StartIfIdle();
        }

        private void OnEnemySpawned(EnemySpawnedEvent data)
        {
            if (!data.IsBoss || !TryEnqueue(Style.Boss, out Entry entry))
            {
                return;
            }

            AnnouncementText.BuildBoss(entry.Title, entry.Subtitle, _simulation.Config.Boss.TimeLimitSeconds);
            StartIfIdle();
        }

        // Fila cheia: o anúncio novo é descartado (a fila só enche com muitas fases seguidas no 3x).
        private bool TryEnqueue(Style style, out Entry entry)
        {
            entry = null;
            if (_count >= QueueSize)
            {
                return false;
            }

            entry = _queue[(_head + _count) % QueueSize];
            entry.Style = style;
            _count++;
            return true;
        }

        private void StartIfIdle()
        {
            if (!_showing)
            {
                ShowHead();
            }
        }

        private void ShowHead()
        {
            Entry entry = _queue[_head];
            _title.SetText(entry.Title);
            _title.color = entry.Style == Style.Boss ? _bossColor : _stageColor;
            _subtitle.SetText(entry.Subtitle);
            _subtitle.gameObject.SetActive(entry.Subtitle.Length > 0);
            _age = 0f;
            _showing = true;
            enabled = true;
            Animate();
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age < _enterSeconds + _holdSeconds + _exitSeconds)
            {
                Animate();
                return;
            }

            // Acabou: passa para o próximo da fila ou esconde.
            _head = (_head + 1) % QueueSize;
            _count--;
            if (_count > 0)
            {
                ShowHead();
            }
            else
            {
                Hide();
            }
        }

        // Entrada: cresce do tamanho grande até o normal desacelerando (1 − (1 − t)²) e aparece;
        // saída: some em linha reta.
        private void Animate()
        {
            float alpha = 1f;
            float scale = 1f;
            if (_age < _enterSeconds)
            {
                float t = _age / _enterSeconds;
                float eased = 1f - (1f - t) * (1f - t);
                scale = Mathf.Lerp(_enterScale, 1f, eased);
                alpha = t;
            }
            else
            {
                float exit = (_age - _enterSeconds - _holdSeconds) / _exitSeconds;
                if (exit > 0f)
                {
                    alpha = 1f - Mathf.Clamp01(exit);
                }
            }

            _group.alpha = alpha;
            _content.localScale = new Vector3(scale, scale, 1f);
        }

        private void Clear()
        {
            _head = 0;
            _count = 0;
            Hide();
        }

        private void Hide()
        {
            _showing = false;
            if (_group != null)
            {
                _group.alpha = 0f;
            }

            enabled = false;
        }
    }
}
