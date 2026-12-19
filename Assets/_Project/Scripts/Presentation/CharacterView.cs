using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Base visual de um personagem na cena (herói ou inimigo): posição, animações e um retorno
    /// visual simples (piscar ao levar dano, "soco" ao atacar) que funciona mesmo sem Animator,
    /// útil enquanto a arte é provisória.
    /// Não tem regra de jogo; só obedece ao que o <see cref="WorldPresenter"/> manda.
    /// </summary>
    public abstract class CharacterView : MonoBehaviour
    {
        // Hash calculado uma vez: SetTrigger com string faz busca por nome a cada chamada.
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int HitTrigger = Animator.StringToHash("Hit");

        [SerializeField, Tooltip("Opcional. Precisa ter os triggers 'Attack' e 'Hit'.")]
        private Animator _animator;

        [SerializeField, Tooltip("Opcional. Sprite que pisca ao levar dano e cresce ao atacar.")]
        private SpriteRenderer _spriteRenderer;

        [SerializeField]
        private Color _hitFlashColor = new Color(1f, 0.25f, 0.25f);

        [SerializeField, Min(0.01f)]
        private float _hitFlashSeconds = 0.12f;

        [SerializeField, Min(1f), Tooltip("Quanto o boneco cresce no golpe (1,2 = 20%).")]
        private float _attackPunchScale = 1.2f;

        [SerializeField, Min(0.01f)]
        private float _attackPunchSeconds = 0.15f;

        private Transform _transform;
        private bool _hasAnimator;
        private bool _hasSprite;
        private Color _baseColor;
        private Vector3 _baseScale;
        private float _hitTimeLeft;
        private float _attackTimeLeft;

        /// <summary>Move o boneco para a posição informada.</summary>
        public void SetPosition(Vector3 position)
        {
            _transform.position = position;
        }

        /// <summary>Toca a animação de ataque.</summary>
        public void PlayAttack()
        {
            if (_hasAnimator)
            {
                _animator.SetTrigger(AttackTrigger);
            }

            _attackTimeLeft = _attackPunchSeconds;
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

        /// <summary>Volta cor e tamanho ao normal (usado ao reaproveitar o boneco do pool).</summary>
        public void ResetVisuals()
        {
            _hitTimeLeft = 0f;
            _attackTimeLeft = 0f;
            _transform.localScale = _baseScale;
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
            _transform = transform;
            _baseScale = _transform.localScale;
            _hasAnimator = _animator != null;
            _hasSprite = _spriteRenderer != null;
            if (_hasSprite)
            {
                _baseColor = _spriteRenderer.color;
            }
        }

        // Só trabalha enquanto um efeito está ativo; parado, são duas comparações por frame.
        private void Update()
        {
            if (_hitTimeLeft > 0f)
            {
                _hitTimeLeft -= Time.deltaTime;
                if (_hasSprite)
                {
                    // Começa na cor do dano e volta à cor normal: fração = tempoRestante / duração.
                    _spriteRenderer.color = Color.Lerp(_baseColor, _hitFlashColor, Mathf.Max(0f, _hitTimeLeft) / _hitFlashSeconds);
                }
            }

            if (_attackTimeLeft > 0f)
            {
                _attackTimeLeft -= Time.deltaTime;
                float punch = Mathf.Lerp(1f, _attackPunchScale, Mathf.Max(0f, _attackTimeLeft) / _attackPunchSeconds);
                _transform.localScale = _baseScale * punch;
            }
        }
    }
}
