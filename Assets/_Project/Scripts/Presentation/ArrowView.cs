using IdleIdle.Core.Skills;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Desenho de uma flecha em voo, com um rastro curto de luz atrás. Posição e ângulo vêm prontos
    /// do <see cref="WorldPresenter"/>, que calcula a trajetória a partir do projétil do Core.
    /// Reaproveitada pelo <see cref="ArrowViewPool"/>.
    /// </summary>
    public sealed class ArrowView : MonoBehaviour
    {
        [SerializeField, Tooltip("Opcional. Rastro atrás da flecha.")]
        private TrailRenderer _trail;

        [SerializeField, Tooltip("Opcional. Desenho da flecha, pintado nas flechas de fogo e gelo.")]
        private SpriteRenderer _sprite;

        [SerializeField, Tooltip("Cor da flecha de fogo (desenho e rastro).")]
        private Color _fireColor = new Color(1f, 0.55f, 0.2f);

        [SerializeField, Tooltip("Cor da flecha de gelo (desenho e rastro).")]
        private Color _frostColor = new Color(0.55f, 0.85f, 1f);

        [SerializeField, Tooltip("Cor do projétil arremessado pelos monstros atiradores (desenho e rastro).")]
        private Color _hostileColor = new Color(0.75f, 0.35f, 0.9f);

        private Transform _transform;
        private bool _trailNeedsReset;
        private Color _spriteBaseColor = Color.white;
        private Gradient _trailBaseGradient;
        private Gradient _fireGradient;
        private Gradient _frostGradient;
        private Gradient _hostileGradient;

        /// <summary>Id do projétil do Core que esta flecha desenha no momento.</summary>
        public int ProjectileId { get; private set; }

        /// <summary>Efeito da flecha (fogo, gelo ou nenhum), para a explosão na chegada.</summary>
        public ArrowEffect Effect { get; private set; }

        /// <summary>Liga o desenho a um projétil comum do Core (ao sair do pool).</summary>
        public void Bind(int projectileId)
        {
            Bind(projectileId, ArrowEffect.None);
        }

        /// <summary>Liga o desenho a um projétil do Core, pintado conforme o efeito (ao sair do pool).</summary>
        public void Bind(int projectileId, ArrowEffect effect)
        {
            ProjectileId = projectileId;
            Effect = effect;
            ApplyEffectColor(effect);

            // A flecha ainda está onde terminou o último voo: o rastro só liga depois que ela for
            // colocada na saída do arco, senão desenharia uma risca do lugar antigo até o novo.
            RestartTrail();
        }

        /// <summary>
        /// Volta à cor de flecha comum sem reiniciar o rastro: a flecha de fogo ou gelo que atravessou ou quicou
        /// perde o efeito (ele fica só no primeiro acerto).
        /// </summary>
        public void ClearEffect()
        {
            Effect = ArrowEffect.None;
            ApplyEffectColor(ArrowEffect.None);
        }

        /// <summary>
        /// Liga o desenho a um projétil arremessado por um monstro (ao sair do pool), na cor dos inimigos.
        /// O id é o do projétil do monstro (<c>EnemyShotState.Id</c>), que tem numeração própria.
        /// </summary>
        public void BindHostile(int shotId)
        {
            ProjectileId = shotId;
            Effect = ArrowEffect.None;
            if (_sprite != null)
            {
                _sprite.color = _hostileColor;
            }

            if (_trail != null && _hostileGradient != null)
            {
                _trail.colorGradient = _hostileGradient;
            }

            RestartTrail();
        }

        /// <summary>
        /// Apaga o rastro e o religa no próximo <see cref="SetPose"/>. Usado ao sair do pool e quando o
        /// mundo é recentralizado (a flecha salta de lugar e o rastro antigo viraria uma risca).
        /// </summary>
        public void RestartTrail()
        {
            if (_trail != null)
            {
                _trail.emitting = false;
                _trailNeedsReset = true;
            }
        }

        /// <summary>Posiciona a flecha apontando para o ângulo informado (graus, 0 = para a direita).</summary>
        public void SetPose(Vector3 position, float angleDegrees)
        {
            _transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angleDegrees));
            if (_trailNeedsReset)
            {
                _trail.Clear();
                _trail.emitting = true;
                _trailNeedsReset = false;
            }
        }

        private void Awake()
        {
            _transform = transform;
            if (_sprite != null)
            {
                _spriteBaseColor = _sprite.color;
            }

            // Gradientes do rastro criados uma vez: trocar a cor a cada disparo não aloca.
            if (_trail != null)
            {
                _trailBaseGradient = _trail.colorGradient;
                _fireGradient = TintedGradient(_trailBaseGradient, _fireColor);
                _frostGradient = TintedGradient(_trailBaseGradient, _frostColor);
                _hostileGradient = TintedGradient(_trailBaseGradient, _hostileColor);
            }
        }

        private void ApplyEffectColor(ArrowEffect effect)
        {
            if (_sprite != null)
            {
                _sprite.color = effect == ArrowEffect.Fire ? _fireColor
                    : effect == ArrowEffect.Frost ? _frostColor
                    : _spriteBaseColor;
            }

            if (_trail != null && _trailBaseGradient != null)
            {
                _trail.colorGradient = effect == ArrowEffect.Fire ? _fireGradient
                    : effect == ArrowEffect.Frost ? _frostGradient
                    : _trailBaseGradient;
            }
        }

        // Mesmo gradiente do rastro, com as cores trocadas pela cor do efeito (a transparência fica).
        private static Gradient TintedGradient(Gradient source, Color color)
        {
            GradientColorKey[] colors = source.colorKeys;
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i].color = color;
            }

            var gradient = new Gradient();
            gradient.SetKeys(colors, source.alphaKeys);
            return gradient;
        }
    }
}
