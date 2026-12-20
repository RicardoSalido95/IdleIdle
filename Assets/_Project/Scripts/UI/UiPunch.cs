using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// "Pulo" de um elemento da HUD: cresce um pouco e volta, para chamar a atenção quando o valor muda
    /// (ouro recebendo moedas, nível novo). Só mexe na escala; fica parado (desligado) entre pulos.
    /// </summary>
    /// <remarks>
    /// Usa o tempo sem escala: com o jogo em 2x ou 3x o pulo continua com a mesma duração na tela.
    /// </remarks>
    public sealed class UiPunch : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Quanto cresce no pico (0,15 = 15%).")]
        private float _scale = 0.15f;

        [SerializeField, Min(0.01f), Tooltip("Duração do pulo, em segundos.")]
        private float _duration = 0.22f;

        private Transform _transform;
        private Vector3 _baseScale = Vector3.one;
        private float _timeLeft;

        /// <summary>Começa (ou recomeça) o pulo.</summary>
        public void Punch()
        {
            _timeLeft = _duration;
            enabled = true;
        }

        private void Awake()
        {
            _transform = transform;
            _baseScale = _transform.localScale;
            enabled = false;
        }

        private void Update()
        {
            _timeLeft -= Time.unscaledDeltaTime;
            if (_timeLeft <= 0f)
            {
                _transform.localScale = _baseScale;
                enabled = false;
                return;
            }

            // Sobe e desce numa meia senoide: escala = 1 + pico × sen(π × progresso).
            float progress = 1f - _timeLeft / _duration;
            float grow = 1f + _scale * Mathf.Sin(Mathf.PI * progress);
            _transform.localScale = _baseScale * grow;
        }
    }
}
