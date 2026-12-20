using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Efeitos de partícula do combate: faíscas e um clarão em estrela quando a flecha acerta,
    /// clarão maior e dourado no crítico, faíscas vermelhas quando o herói apanha e uma nuvem com
    /// brilhos dourados quando o monstro morre e brilhos dourados subindo do herói quando ele sobe de
    /// nível. Também pede tremidas à câmera.
    /// O <see cref="WorldPresenter"/> chama os métodos a partir dos eventos do Core.
    /// </summary>
    /// <remarks>
    /// Cada tipo de efeito é um único <see cref="ParticleSystem"/> em espaço do mundo, sem emissão
    /// própria: aqui ele é movido até o ponto do golpe e solta um punhado de partículas com
    /// <see cref="ParticleSystem.Emit(ParticleSystem.EmitParams, int)"/>. As partículas já soltas ficam
    /// onde nasceram. Assim todos os golpes usam o mesmo sistema (uma chamada de desenho por tipo) e
    /// nada é criado durante o jogo; o limite de partículas de cada sistema segura os picos.
    /// Regra em <c>docs/regras/efeitos-de-combate.md</c>.
    /// </remarks>
    public sealed class CombatEffects : MonoBehaviour
    {
        [SerializeField, Tooltip("Faíscas esticadas que voam do ponto do golpe.")]
        private ParticleSystem _sparks;

        [SerializeField, Tooltip("Clarão em estrela (uma partícula por golpe).")]
        private ParticleSystem _flash;

        [SerializeField, Tooltip("Nuvem macia da morte do monstro.")]
        private ParticleSystem _puff;

        [SerializeField, Tooltip("Opcional. Brilhos dourados que sobem do herói ao subir de nível.")]
        private ParticleSystem _rise;

        [SerializeField, Tooltip("Câmera que treme no crítico e quando o herói apanha.")]
        private SideScrollCamera _camera;

        [Header("Golpe do herói")]
        [SerializeField, Min(0)]
        private int _hitSparkCount = 6;

        [SerializeField, Min(0)]
        private int _criticalSparkCount = 14;

        [SerializeField]
        private Color _hitColor = new Color(1f, 0.95f, 0.75f);

        [SerializeField]
        private Color _criticalColor = new Color(1f, 0.75f, 0.2f);

        [SerializeField, Min(0f), Tooltip("Tamanho do clarão normal, em unidades do mundo.")]
        private float _hitFlashSize = 0.9f;

        [SerializeField, Min(0f), Tooltip("Tamanho do clarão do crítico, em unidades do mundo.")]
        private float _criticalFlashSize = 1.8f;

        [Header("Golpe no herói")]
        [SerializeField, Min(0)]
        private int _heroHitSparkCount = 5;

        [SerializeField]
        private Color _heroHitColor = new Color(1f, 0.35f, 0.3f);

        [Header("Morte do monstro")]
        [SerializeField, Min(0)]
        private int _deathPuffCount = 10;

        [SerializeField, Min(0)]
        private int _deathSparkleCount = 8;

        [SerializeField]
        private Color _deathSparkleColor = new Color(1f, 0.85f, 0.3f);

        [Header("Subida de nível")]
        [SerializeField, Min(0), Tooltip("Brilhos que sobem do herói.")]
        private int _levelUpRiseCount = 28;

        [SerializeField]
        private Color _levelUpColor = new Color(1f, 0.85f, 0.35f);

        [SerializeField, Min(0f), Tooltip("Tamanho do clarão no peito do herói, em unidades do mundo.")]
        private float _levelUpFlashSize = 2.8f;

        [Header("Tremida da câmera (0 a 1)")]
        [SerializeField, Range(0f, 1f)]
        private float _criticalShake = 0.35f;

        [SerializeField, Range(0f, 1f)]
        private float _heroHitShake = 0.25f;

        private Transform _sparksTransform;
        private Transform _flashTransform;
        private Transform _puffTransform;
        private Transform _riseTransform;
        private ParticleSystem.Particle[] _shiftBuffer = System.Array.Empty<ParticleSystem.Particle>();

        /// <summary>A flecha (ou golpe) do herói acertou um monstro neste ponto.</summary>
        public void PlayEnemyHit(Vector3 position, bool isCritical)
        {
            Color color = isCritical ? _criticalColor : _hitColor;
            Emit(_sparks, _sparksTransform, position, isCritical ? _criticalSparkCount : _hitSparkCount, color);
            EmitFlash(position, color, isCritical ? _criticalFlashSize : _hitFlashSize);
            if (isCritical)
            {
                Shake(_criticalShake);
            }
        }

        /// <summary>Um monstro acertou o herói neste ponto.</summary>
        public void PlayHeroHit(Vector3 position)
        {
            Emit(_sparks, _sparksTransform, position, _heroHitSparkCount, _heroHitColor);
            Shake(_heroHitShake);
        }

        /// <summary>Um monstro morreu; o ponto é o meio do corpo dele.</summary>
        public void PlayEnemyDeath(Vector3 position)
        {
            if (_puff != null)
            {
                _puffTransform.position = position;
                _puff.Emit(_deathPuffCount);
            }

            Emit(_sparks, _sparksTransform, position, _deathSparkleCount, _deathSparkleColor);
        }

        /// <summary>
        /// O herói subiu de nível: brilhos dourados sobem dos pés dele e um clarão dourado acende no peito.
        /// </summary>
        /// <param name="feet">Pés do herói.</param>
        /// <param name="chest">Peito do herói (onde fica o clarão).</param>
        public void PlayLevelUp(Vector3 feet, Vector3 chest)
        {
            if (_rise != null)
            {
                Emit(_rise, _riseTransform, feet, _levelUpRiseCount, _levelUpColor);
            }

            EmitFlash(chest, _levelUpColor, _levelUpFlashSize);
        }

        /// <summary>Acompanha a recentralização do mundo feita pelo Core: move emissores e partículas no ar.</summary>
        public void ShiftWorld(Vector3 offset)
        {
            // Partículas em espaço do mundo não andam com o objeto; sem isto, as que estão no ar
            // dariam um salto na tela no quadro da recentralização (que é rara).
            ShiftSystem(_sparks, _sparksTransform, offset);
            ShiftSystem(_flash, _flashTransform, offset);
            ShiftSystem(_puff, _puffTransform, offset);
            ShiftSystem(_rise, _riseTransform, offset);
        }

        private void Awake()
        {
            _sparksTransform = _sparks != null ? _sparks.transform : transform;
            _flashTransform = _flash != null ? _flash.transform : transform;
            _puffTransform = _puff != null ? _puff.transform : transform;
            _riseTransform = _rise != null ? _rise.transform : transform;

            // Buffer único, do tamanho do maior sistema, criado uma vez para a recentralização.
            int capacity = Mathf.Max(MaxParticles(_sparks), Mathf.Max(MaxParticles(_flash), MaxParticles(_puff)));
            capacity = Mathf.Max(capacity, MaxParticles(_rise));
            _shiftBuffer = new ParticleSystem.Particle[capacity];
        }

        private static int MaxParticles(ParticleSystem system)
        {
            return system != null ? system.main.maxParticles : 0;
        }

        private void ShiftSystem(ParticleSystem system, Transform emitter, Vector3 offset)
        {
            if (system == null)
            {
                return;
            }

            emitter.position += offset;
            int count = system.GetParticles(_shiftBuffer);
            for (int i = 0; i < count; i++)
            {
                _shiftBuffer[i].position += offset;
            }

            system.SetParticles(_shiftBuffer, count);
        }

        // EmitParams é struct: sobrescreve só a cor e mantém o resto (velocidade, tamanho, vida)
        // sorteado pelo próprio sistema. Não aloca.
        private static void Emit(ParticleSystem system, Transform emitter, Vector3 position, int count, Color color)
        {
            if (system == null || count <= 0)
            {
                return;
            }

            emitter.position = position;
            var emit = new ParticleSystem.EmitParams { startColor = color };
            system.Emit(emit, count);
        }

        private void EmitFlash(Vector3 position, Color color, float size)
        {
            if (_flash == null || size <= 0f)
            {
                return;
            }

            _flashTransform.position = position;
            var emit = new ParticleSystem.EmitParams { startColor = color, startSize = size };
            _flash.Emit(emit, 1);
        }

        private void Shake(float amount)
        {
            if (_camera != null && amount > 0f)
            {
                _camera.AddShake(amount);
            }
        }
    }
}
