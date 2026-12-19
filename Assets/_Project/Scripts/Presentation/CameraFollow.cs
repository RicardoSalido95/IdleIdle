using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Faz a câmera acompanhar o herói suavemente, mantendo a distância em Z.
    /// Necessário porque o herói anda pelo mundo atrás dos inimigos.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField]
        private Transform _target;

        [SerializeField, Min(0f), Tooltip("Rapidez com que a câmera alcança o alvo. Maior = mais colada.")]
        private float _smoothing = 5f;

        private Transform _transform;
        private bool _hasTarget;
        private float _depth;

        private void Awake()
        {
            _transform = transform;
            _hasTarget = _target != null;
            _depth = _transform.position.z;
        }

        // LateUpdate: o herói já foi posicionado neste frame (no Update do GameBootstrap).
        private void LateUpdate()
        {
            if (!_hasTarget)
            {
                return;
            }

            Vector3 targetPosition = _target.position;
            targetPosition.z = _depth;

            // Suavização independente da taxa de quadros: fração = 1 − e^(−suavização × dt).
            float fraction = 1f - Mathf.Exp(-_smoothing * Time.deltaTime);
            _transform.position = Vector3.Lerp(_transform.position, targetPosition, fraction);
        }
    }
}
