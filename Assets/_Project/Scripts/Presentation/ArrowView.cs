using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Desenho de uma flecha em voo. Posição e ângulo vêm prontos do <see cref="WorldPresenter"/>,
    /// que calcula a trajetória a partir do projétil do Core. Reaproveitada pelo <see cref="ArrowViewPool"/>.
    /// </summary>
    public sealed class ArrowView : MonoBehaviour
    {
        private Transform _transform;

        /// <summary>Id do projétil do Core que esta flecha desenha no momento.</summary>
        public int ProjectileId { get; private set; }

        /// <summary>Liga o desenho a um projétil do Core (ao sair do pool).</summary>
        public void Bind(int projectileId)
        {
            ProjectileId = projectileId;
        }

        /// <summary>Posiciona a flecha apontando para o ângulo informado (graus, 0 = para a direita).</summary>
        public void SetPose(Vector3 position, float angleDegrees)
        {
            _transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angleDegrees));
        }

        private void Awake()
        {
            _transform = transform;
        }
    }
}
