using System;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Boneco de um monstro. Reaproveitado pelo <see cref="EnemyViewPool"/>: um prefab só, e a
    /// aparência (sprite, tamanho, se voa) muda conforme o tipo sorteado pelo Core.
    /// Animações procedurais: gingado ao andar, flutuação de quem voa, barra de vida e um
    /// esmaecimento ao morrer antes de voltar ao pool.
    /// </summary>
    public sealed class EnemyView : CharacterView
    {
        private const float FullTurn = 2f * Mathf.PI;

        /// <summary>Aparência de um tipo de monstro.</summary>
        [Serializable]
        public struct EnemyLook
        {
            /// <summary>Imagem do monstro (pivô nos pés).</summary>
            public Sprite Sprite;

            /// <summary>Escala do desenho.</summary>
            public float Scale;

            /// <summary>Altura em que flutua acima do chão (0 = anda no chão).</summary>
            public float HoverHeight;
        }

        [SerializeField, Tooltip("Uma aparência por tipo de monstro (índice = tipo do Core).")]
        private EnemyLook[] _looks = Array.Empty<EnemyLook>();

        [Header("Andar")]
        [SerializeField, Tooltip("Gingado de um lado para o outro ao andar (graus).")]
        private float _walkRockDegrees = 7f;

        [SerializeField, Min(0f)]
        private float _walkStepsPerSecond = 2.2f;

        [SerializeField, Min(0f)]
        private float _walkBobHeight = 0.06f;

        [SerializeField, Min(0f), Tooltip("Amplitude da flutuação de quem voa.")]
        private float _hoverAmplitude = 0.15f;

        [SerializeField, Min(0f)]
        private float _hoverCyclesPerSecond = 0.8f;

        [Header("Ataque e morte")]
        [SerializeField, Min(0f), Tooltip("Avanço do bote ao atacar (unidades do mundo).")]
        private float _lungeDistance = 0.25f;

        [SerializeField, Min(0.01f)]
        private float _lungeSeconds = 0.25f;

        [SerializeField, Min(0.01f)]
        private float _deathSeconds = 0.35f;

        [Header("Barra de vida")]
        [SerializeField, Tooltip("Raiz da barra de vida (escondida com vida cheia).")]
        private Transform _healthBar;

        [SerializeField, Tooltip("Preenchimento da barra (pivô à esquerda; a escala X é a fração de vida).")]
        private Transform _healthFill;

        [SerializeField, Min(0f), Tooltip("Espaço entre o topo do monstro e a barra.")]
        private float _healthBarGap = 0.15f;

        private float _walkPhase;
        private float _hoverPhase;
        private float _lungeTimeLeft;
        private float _deathTimeLeft;
        private float _hoverHeight;
        private float _healthFraction = -1f;
        private Action<EnemyView> _onDeathFinished;

        /// <summary>Id do inimigo do Core que este boneco representa no momento.</summary>
        public int EnemyId { get; private set; }

        /// <summary>Altura (acima dos pés) onde as flechas acertam: o meio do corpo.</summary>
        public float HitHeight { get; private set; }

        /// <summary>Se está tocando a animação de morte (já não pertence a nenhum inimigo vivo).</summary>
        public bool IsDying => _deathTimeLeft > 0f;

        /// <summary>Liga o boneco a um inimigo do Core (ao sair do pool) e aplica a aparência do tipo.</summary>
        public void Bind(int enemyId, int kind)
        {
            EnemyId = enemyId;
            _onDeathFinished = null;
            _deathTimeLeft = 0f;
            _lungeTimeLeft = 0f;
            ApplyLook(kind);
            ResetVisuals(); // pode ter voltado ao pool no meio de um efeito
            SetHealth(1f);
        }

        /// <summary>Atualiza a barra de vida. Só mexe na cena quando o valor muda.</summary>
        /// <param name="fraction">Vida atual / vida máxima, de 0 a 1.</param>
        public void SetHealth(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (Mathf.Approximately(fraction, _healthFraction) || _healthBar == null)
            {
                return;
            }

            _healthFraction = fraction;
            bool show = fraction < 1f && fraction > 0f;
            if (_healthBar.gameObject.activeSelf != show)
            {
                _healthBar.gameObject.SetActive(show);
            }

            Vector3 scale = _healthFill.localScale;
            scale.x = fraction;
            _healthFill.localScale = scale;
        }

        /// <summary>
        /// Começa a animação de morte. Ao terminar, chama <paramref name="onFinished"/> (que devolve o
        /// boneco ao pool). Passar sempre o mesmo delegate guardado, para não alocar a cada morte.
        /// </summary>
        public void PlayDeath(Action<EnemyView> onFinished)
        {
            _onDeathFinished = onFinished;
            _deathTimeLeft = _deathSeconds;
            SetHealth(0f);
        }

        /// <inheritdoc/>
        protected override void OnAttack()
        {
            _lungeTimeLeft = _lungeSeconds;
        }

        /// <inheritdoc/>
        protected override void Animate(float deltaTime)
        {
            if (IsDying)
            {
                AnimateDeath(deltaTime);
                return;
            }

            float walk = MoveWeight;
            // Um meio ciclo de seno por passo: o |seno| dá um pulinho por passo e o seno ginga
            // para um lado num passo e para o outro no seguinte.
            _walkPhase = Mathf.Repeat(_walkPhase + deltaTime * _walkStepsPerSecond * Mathf.PI, FullTurn);
            _hoverPhase = Mathf.Repeat(_hoverPhase + deltaTime * _hoverCyclesPerSecond * FullTurn, FullTurn);

            float rock = Mathf.Sin(_walkPhase) * _walkRockDegrees * walk;
            float bob = Mathf.Abs(Mathf.Sin(_walkPhase)) * _walkBobHeight * walk;
            float hover = _hoverHeight > 0f ? _hoverHeight + Mathf.Sin(_hoverPhase) * _hoverAmplitude : 0f;

            // Bote: avança para a esquerda (rumo ao herói) e volta, num arco de seno.
            float lunge = 0f;
            if (_lungeTimeLeft > 0f)
            {
                _lungeTimeLeft -= deltaTime;
                float t = 1f - Mathf.Max(0f, _lungeTimeLeft) / _lungeSeconds;
                lunge = Mathf.Sin(t * Mathf.PI) * _lungeDistance;
            }

            Visual.localPosition = new Vector3(-lunge, bob + hover, 0f);
            Visual.localRotation = Quaternion.Euler(0f, 0f, rock);
        }

        private void AnimateDeath(float deltaTime)
        {
            _deathTimeLeft -= deltaTime;
            float t = Mathf.Max(0f, _deathTimeLeft) / _deathSeconds; // 1 → 0

            // Encolhe, tomba e some.
            Visual.localScale = VisualBaseScale * Mathf.Lerp(0.6f, 1f, t);
            Visual.localRotation = Quaternion.Euler(0f, 0f, (1f - t) * 25f);
            if (SpriteRenderer != null)
            {
                Color color = SpriteRenderer.color;
                color.a = t;
                SpriteRenderer.color = color;
            }

            if (_deathTimeLeft <= 0f)
            {
                _onDeathFinished?.Invoke(this);
            }
        }

        private void ApplyLook(int kind)
        {
            if (_looks.Length == 0)
            {
                HitHeight = 0.5f;
                return;
            }

            // Tipo fora da lista (Core com mais tipos que a arte) usa o resto da divisão.
            EnemyLook look = _looks[Mathf.Abs(kind) % _looks.Length];
            float scale = look.Scale > 0f ? look.Scale : 1f;
            _hoverHeight = look.HoverHeight;

            float height = 1f;
            if (SpriteRenderer != null)
            {
                SpriteRenderer.sprite = look.Sprite;
                height = look.Sprite != null ? look.Sprite.bounds.max.y * scale : 1f;
            }

            Visual.localScale = new Vector3(scale, scale, 1f);
            SetVisualBaseScale(Visual.localScale);
            HitHeight = _hoverHeight + height * 0.5f;

            if (_healthBar != null)
            {
                _healthBar.localPosition = new Vector3(0f, _hoverHeight + height + _healthBarGap, 0f);
            }

            _healthFraction = -1f;
        }
    }
}
