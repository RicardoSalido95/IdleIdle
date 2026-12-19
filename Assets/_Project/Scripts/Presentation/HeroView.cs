using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Boneco do herói arqueiro. Animações procedurais sobre a imagem única: balanço de corrida
    /// (sobe e desce, inclinado para frente), respiração quando parado e, no disparo, um recuo com
    /// leve achatamento, como o tranco da corda.
    /// </summary>
    public sealed class HeroView : CharacterView
    {
        private const float FullTurn = 2f * Mathf.PI;

        [Header("Corrida")]
        [SerializeField, Min(0f), Tooltip("Altura do pulinho de cada passo (unidades do mundo).")]
        private float _runBobHeight = 0.1f;

        [SerializeField, Min(0f), Tooltip("Passos por segundo.")]
        private float _runStepsPerSecond = 2.6f;

        [SerializeField, Tooltip("Inclinação para frente ao correr (graus).")]
        private float _runLeanDegrees = 5f;

        [Header("Parado")]
        [SerializeField, Min(0f), Tooltip("Quanto o corpo estica ao respirar (0,015 = 1,5%).")]
        private float _breathScale = 0.015f;

        [SerializeField, Min(0f)]
        private float _breathsPerSecond = 0.5f;

        [Header("Disparo")]
        [SerializeField, Min(0f), Tooltip("Recuo para trás no disparo (unidades do mundo).")]
        private float _recoilDistance = 0.14f;

        [SerializeField, Min(0.01f)]
        private float _recoilSeconds = 0.22f;

        [SerializeField, Min(0f), Tooltip("Achatamento no disparo (0,05 = 5%).")]
        private float _recoilSquash = 0.05f;

        [SerializeField, Tooltip("De onde a flecha sai, a partir dos pés (ponta da flecha no arco).")]
        private Vector2 _arrowLaunchOffset = new Vector2(1.3f, 1.25f);

        private float _runPhase;
        private float _breathPhase;
        private float _recoilTimeLeft;

        /// <summary>Ponto de saída da flecha em relação aos pés, em unidades do mundo.</summary>
        public Vector2 ArrowLaunchOffset => _arrowLaunchOffset;

        /// <inheritdoc/>
        public override void ResetVisuals()
        {
            base.ResetVisuals();
            _recoilTimeLeft = 0f;
        }

        /// <inheritdoc/>
        protected override void OnAttack()
        {
            _recoilTimeLeft = _recoilSeconds;
        }

        /// <inheritdoc/>
        protected override void Animate(float deltaTime)
        {
            float run = MoveWeight;
            _runPhase = Mathf.Repeat(_runPhase + deltaTime * _runStepsPerSecond * Mathf.PI, FullTurn);
            _breathPhase = Mathf.Repeat(_breathPhase + deltaTime * _breathsPerSecond * FullTurn, FullTurn);

            // Passo: |seno| dá um pulinho por passo (dois por ciclo completo).
            float bob = Mathf.Abs(Mathf.Sin(_runPhase)) * _runBobHeight * run;
            float lean = -_runLeanDegrees * run; // negativo = gira no sentido horário = inclina para a direita
            float breath = 1f + Mathf.Sin(_breathPhase) * _breathScale * (1f - run);

            // Recuo: começa no máximo e volta suave (curva quadrática).
            float recoil = 0f;
            if (_recoilTimeLeft > 0f)
            {
                _recoilTimeLeft -= deltaTime;
                float t = Mathf.Max(0f, _recoilTimeLeft) / _recoilSeconds;
                recoil = t * t;
            }

            Vector3 baseScale = VisualBaseScale;
            Visual.localPosition = new Vector3(-_recoilDistance * recoil, bob, 0f);
            Visual.localRotation = Quaternion.Euler(0f, 0f, lean);
            Visual.localScale = new Vector3(
                baseScale.x * (1f - _recoilSquash * recoil),
                baseScale.y * breath * (1f + _recoilSquash * recoil),
                baseScale.z);
        }
    }
}
