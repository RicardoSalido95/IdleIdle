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

        private Transform _transform;
        private bool _trailNeedsReset;

        /// <summary>Id do projétil do Core que esta flecha desenha no momento.</summary>
        public int ProjectileId { get; private set; }

        /// <summary>Liga o desenho a um projétil do Core (ao sair do pool).</summary>
        public void Bind(int projectileId)
        {
            ProjectileId = projectileId;

            // A flecha ainda está onde terminou o último voo: o rastro só liga depois que ela for
            // colocada na saída do arco, senão desenharia uma risca do lugar antigo até o novo.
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
        }
    }
}
