using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Boneco do herói arqueiro. Animações procedurais sobre a imagem única, com volume "3D":
    /// <list type="bullet">
    /// <item>corrida: passada com pulinho, achata no apoio e estica no alto, corpo inclinado para frente;</item>
    /// <item>parado: respira, balança de leve e gira um pouco em Y, mostrando o volume da luz;</item>
    /// <item>disparo: tranco da corda que joga o corpo para trás e volta em mola;</item>
    /// <item>volta após derrota: entra girando em Y e "estoura" no tamanho certo.</item>
    /// </list>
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
        private float _runLeanDegrees = 4f;

        [SerializeField, Min(0f), Tooltip("Inclinação do corpo para frente ao correr (desvio por altura).")]
        private float _runBend = 0.08f;

        [SerializeField, Min(0f), Tooltip("Achatar/esticar a cada passo (0,05 = 5%).")]
        private float _runSquash = 0.05f;

        [Header("Parado")]
        [SerializeField, Min(0f), Tooltip("Quanto o corpo estica ao respirar (0,015 = 1,5%).")]
        private float _breathScale = 0.02f;

        [SerializeField, Min(0f)]
        private float _breathsPerSecond = 0.5f;

        [SerializeField, Min(0f), Tooltip("Balanço do corpo parado (desvio por altura).")]
        private float _idleSwayBend = 0.025f;

        [SerializeField, Min(0f), Tooltip("Giro em Y de um lado para o outro quando parado (graus).")]
        private float _idleTurnDegrees = 12f;

        [Header("Disparo")]
        [SerializeField, Min(0f), Tooltip("Recuo para trás no disparo (unidades do mundo).")]
        private float _recoilDistance = 0.16f;

        [SerializeField, Min(0.01f)]
        private float _recoilSeconds = 0.4f;

        [SerializeField, Min(0f), Tooltip("Inclinação para trás no tranco da corda (desvio por altura).")]
        private float _recoilBend = 0.12f;

        [SerializeField, Min(0f), Tooltip("Achatamento no disparo (0,06 = 6%).")]
        private float _recoilSquash = 0.06f;

        [SerializeField, Min(0f), Tooltip("Balanços por segundo da mola do disparo.")]
        private float _recoilFrequency = 4.5f;

        [SerializeField, Min(0f), Tooltip("Quão rápido a mola do disparo para.")]
        private float _recoilDamping = 8f;

        [SerializeField, Tooltip("De onde a flecha sai, a partir dos pés (ponta da flecha no arco).")]
        private Vector2 _arrowLaunchOffset = new Vector2(1.3f, 1.25f);

        [Header("Volta após derrota")]
        [SerializeField, Min(0.01f)]
        private float _respawnSeconds = 0.7f;

        [SerializeField, Min(0f), Tooltip("Voltas completas em Y ao reaparecer.")]
        private float _respawnTurns = 1f;

        private float _runPhase;
        private float _breathPhase;
        private float _recoilAge = float.MaxValue;
        private float _respawnAge = float.MaxValue;

        /// <summary>Ponto de saída da flecha em relação aos pés, em unidades do mundo.</summary>
        public Vector2 ArrowLaunchOffset => _arrowLaunchOffset;

        /// <inheritdoc/>
        // Monstros vêm da direita: o golpe empurra o topo do corpo para a esquerda.
        protected override float HitPushDirection => -1f;

        /// <summary>Toca a volta do herói depois de ser derrotado (gira e reaparece).</summary>
        public void PlayRespawn()
        {
            _respawnAge = 0f;
            _recoilAge = float.MaxValue;
            TriggerRespawnAnimation();
        }

        /// <inheritdoc/>
        public override void ResetVisuals()
        {
            _recoilAge = float.MaxValue;
            _respawnAge = float.MaxValue;
            base.ResetVisuals();
        }

        /// <inheritdoc/>
        protected override void OnAttack()
        {
            _recoilAge = 0f;
        }

        /// <inheritdoc/>
        protected override void Animate(float deltaTime, ref Pose pose)
        {
            float run = MoveWeight;
            float idle = 1f - run;
            _runPhase = Mathf.Repeat(_runPhase + deltaTime * _runStepsPerSecond * Mathf.PI, FullTurn);
            _breathPhase = Mathf.Repeat(_breathPhase + deltaTime * _breathsPerSecond * FullTurn, FullTurn);

            AddRun(run, ref pose);
            AddIdle(idle, ref pose);
            AddRecoil(deltaTime, ref pose);
            AddRespawn(deltaTime, ref pose);
        }

        private void AddRun(float run, ref Pose pose)
        {
            // |seno| dá um pulinho por passo; "alto" vai de −1 (pé no chão) a +1 (no alto do passo).
            float step = Mathf.Abs(Mathf.Sin(_runPhase));
            float high = step * 2f - 1f;
            pose.Offset.y += step * _runBobHeight * run;
            pose.Roll += -_runLeanDegrees * run; // negativo = sentido horário = inclina para a direita
            pose.Stretch.x *= 1f - high * _runSquash * 0.6f * run;
            pose.Stretch.y *= 1f + high * _runSquash * run;
            // Corpo para frente, com um vaivém por passo (o tronco acompanha as pernas).
            pose.Bend += (_runBend + Mathf.Sin(_runPhase * 2f) * _runBend * 0.25f) * run;
        }

        private void AddIdle(float idle, ref Pose pose)
        {
            float breath = Mathf.Sin(_breathPhase);
            pose.Stretch.y *= 1f + breath * _breathScale * idle;
            pose.Stretch.x *= 1f - breath * _breathScale * 0.5f * idle;
            // Balanço e giro na metade do ritmo da respiração, defasados: parece peso mudando de perna.
            float slow = _breathPhase * 0.5f;
            pose.Bend += Mathf.Sin(slow) * _idleSwayBend * idle;
            pose.Yaw += Mathf.Sin(slow + 1f) * _idleTurnDegrees * Mathf.Deg2Rad * idle;
        }

        private void AddRecoil(float deltaTime, ref Pose pose)
        {
            if (_recoilAge >= _recoilSeconds)
            {
                return;
            }

            _recoilAge += deltaTime;
            float fade = 1f - Mathf.Clamp01(_recoilAge / _recoilSeconds);
            // Mola amortecida: tranco para trás que volta, passa um pouco para frente e assenta.
            float spring = ProceduralMotion.DampedSpring(_recoilAge, _recoilFrequency, _recoilDamping) * fade;
            pose.Offset.x -= _recoilDistance * Mathf.Max(0f, spring);
            pose.Bend -= _recoilBend * spring;
            pose.Stretch.x *= 1f - _recoilSquash * spring;
            pose.Stretch.y *= 1f + _recoilSquash * spring;
        }

        private void AddRespawn(float deltaTime, ref Pose pose)
        {
            if (_respawnAge >= _respawnSeconds)
            {
                return;
            }

            _respawnAge += deltaTime;
            float t = Mathf.Clamp01(_respawnAge / _respawnSeconds);
            float grow = ProceduralMotion.EaseOutBack(t);
            pose.Stretch *= Mathf.Max(0.05f, grow);
            // Gira rápido no começo e desacelera até parar de frente.
            pose.Yaw += (1f - ProceduralMotion.EaseOut(t)) * _respawnTurns * FullTurn;
            pose.Alpha *= Mathf.Clamp01(t * 3f);
            pose.Flash += (1f - t) * 0.6f;
        }
    }
}
