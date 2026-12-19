using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Base visual de um personagem na cena (herói ou monstro). A raiz fica na posição lógica (os pés);
    /// um filho, o "visual", recebe as animações procedurais (balanço da corrida, recuo do ataque,
    /// respiração), e o sprite pisca ao levar dano.
    /// Não tem regra de jogo; só obedece ao que o <see cref="WorldPresenter"/> manda.
    /// </summary>
    /// <remarks>
    /// As animações são feitas por código porque a arte atual é uma imagem só por personagem.
    /// Quando houver modelo 3D com animações, basta pôr o modelo no lugar do sprite e um Animator com
    /// os triggers <c>Attack</c> e <c>Hit</c> e o bool <c>Running</c>: os mesmos métodos acionam o Animator.
    /// Ver <c>docs/regras/arte.md</c>.
    /// </remarks>
    public abstract class CharacterView : MonoBehaviour
    {
        // Hash calculado uma vez: SetTrigger com string faz busca por nome a cada chamada.
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int HitTrigger = Animator.StringToHash("Hit");
        private static readonly int RunningBool = Animator.StringToHash("Running");

        // Abaixo desta velocidade (unidades/s) o boneco conta como parado.
        private const float MovingSpeedThreshold = 0.05f;

        [SerializeField, Tooltip("Filho que recebe as animações (posição, giro e escala locais).")]
        private Transform _visual;

        [SerializeField, Tooltip("Opcional. Sprite que pisca ao levar dano.")]
        private SpriteRenderer _spriteRenderer;

        [SerializeField, Tooltip("Opcional (modelo 3D no futuro). Triggers 'Attack' e 'Hit', bool 'Running'.")]
        private Animator _animator;

        [SerializeField]
        private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f);

        [SerializeField, Min(0.01f)]
        private float _hitFlashSeconds = 0.12f;

        [SerializeField, Min(0.01f), Tooltip("Rapidez da transição entre parado e andando.")]
        private float _moveBlendSpeed = 8f;

        private Transform _root;
        private Vector3 _lastRootPosition;
        private bool _hasAnimator;
        private bool _hasSprite;
        private bool _wasMoving;
        private Color _baseColor;
        private float _hitTimeLeft;

        /// <summary>Filho animado.</summary>
        protected Transform Visual { get; private set; }

        /// <summary>Escala local original do visual.</summary>
        protected Vector3 VisualBaseScale { get; private set; }

        /// <summary>Sprite do personagem (pode ser nulo).</summary>
        protected SpriteRenderer SpriteRenderer => _spriteRenderer;

        /// <summary>De 0 (parado) a 1 (andando), suavizado. Usado para misturar as animações.</summary>
        protected float MoveWeight { get; private set; }

        /// <summary>Cor normal do sprite (sem o piscar de dano).</summary>
        protected Color BaseColor => _baseColor;

        /// <summary>Move o boneco (a raiz, nos pés) para a posição informada.</summary>
        public void SetPosition(Vector3 position)
        {
            _root.position = position;
        }

        /// <summary>Soma um deslocamento à posição (usado quando o mundo é recentralizado).</summary>
        public void Translate(Vector3 offset)
        {
            _root.position += offset;
            _lastRootPosition += offset;
        }

        /// <summary>Toca a animação de ataque.</summary>
        public void PlayAttack()
        {
            if (_hasAnimator)
            {
                _animator.SetTrigger(AttackTrigger);
            }

            OnAttack();
        }

        /// <summary>Toca a animação de levar dano.</summary>
        public void PlayHit()
        {
            if (_hasAnimator)
            {
                _animator.SetTrigger(HitTrigger);
            }

            _hitTimeLeft = _hitFlashSeconds;
        }

        /// <summary>Volta cor, posição e escala ao normal (usado ao reaproveitar o boneco do pool).</summary>
        public virtual void ResetVisuals()
        {
            _hitTimeLeft = 0f;
            MoveWeight = 0f;
            _lastRootPosition = _root.position;
            Visual.localPosition = Vector3.zero;
            Visual.localRotation = Quaternion.identity;
            Visual.localScale = VisualBaseScale;
            if (_hasSprite)
            {
                _spriteRenderer.color = _baseColor;
            }
        }

        /// <summary>Guarda as referências e o estado visual inicial.</summary>
        protected virtual void Awake()
        {
            // Cache: a propriedade 'transform' e a comparação com null de objetos Unity custam
            // mais do que um campo comum, e estas chamadas acontecem todo frame.
            _root = transform;
            Visual = _visual != null ? _visual : _root;
            VisualBaseScale = Visual.localScale;
            _lastRootPosition = _root.position;
            _hasAnimator = _animator != null;
            _hasSprite = _spriteRenderer != null;
            if (_hasSprite)
            {
                _baseColor = _spriteRenderer.color;
            }
        }

        /// <summary>Troca a escala base do visual (quando a aparência muda, ex.: tipo de monstro).</summary>
        protected void SetVisualBaseScale(Vector3 scale)
        {
            VisualBaseScale = scale;
        }

        /// <summary>Chamado quando o ataque começa; cada personagem faz o próprio movimento.</summary>
        protected abstract void OnAttack();

        /// <summary>Aplica as animações procedurais do frame no <see cref="Visual"/>.</summary>
        /// <param name="deltaTime">Segundos desde o último frame.</param>
        protected abstract void Animate(float deltaTime);

        /// <summary>Atualiza movimento, piscar de dano e animação. Subclasses que sobrescrevem chamam a base.</summary>
        protected virtual void Update()
        {
            float deltaTime = Time.deltaTime;
            UpdateMoveWeight(deltaTime);
            UpdateHitFlash(deltaTime);
            Animate(deltaTime);
        }

        // O Core não diz "está andando": deduzimos pela mudança de posição entre frames.
        private void UpdateMoveWeight(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 position = _root.position;
            float speed = (position - _lastRootPosition).magnitude / deltaTime;
            _lastRootPosition = position;

            bool moving = speed > MovingSpeedThreshold;
            MoveWeight = Mathf.MoveTowards(MoveWeight, moving ? 1f : 0f, _moveBlendSpeed * deltaTime);
            if (_hasAnimator && moving != _wasMoving)
            {
                _animator.SetBool(RunningBool, moving);
            }

            _wasMoving = moving;
        }

        private void UpdateHitFlash(float deltaTime)
        {
            if (_hitTimeLeft <= 0f)
            {
                return;
            }

            _hitTimeLeft -= deltaTime;
            if (_hasSprite)
            {
                // Começa na cor do dano e volta à cor normal: fração = tempoRestante / duração.
                float fraction = Mathf.Max(0f, _hitTimeLeft) / _hitFlashSeconds;
                Color color = Color.Lerp(_baseColor, _hitFlashColor, fraction);
                color.a = _spriteRenderer.color.a; // não desfaz um esmaecimento em andamento
                _spriteRenderer.color = color;
            }
        }
    }
}
