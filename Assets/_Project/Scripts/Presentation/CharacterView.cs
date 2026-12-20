using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Base visual de um personagem na cena (herói ou monstro). A raiz fica na posição lógica (os pés);
    /// um filho, o "visual", recebe a pose calculada a cada frame pela subclasse (<see cref="Pose"/>).
    /// A base cuida do que é comum: reação a golpe (flash, tremida em mola, achatamento), sombra no chão
    /// e o volume "3D" do shader (inclinação, giro em Y, luz de borda).
    /// Não tem regra de jogo; só obedece ao que o <see cref="WorldPresenter"/> manda.
    /// </summary>
    /// <remarks>
    /// As animações são feitas por código porque a arte atual é uma imagem só por personagem.
    /// O giro em Y é simulado: a largura do desenho encolhe pelo cosseno do ângulo e o shader escurece
    /// o lado que se afasta (seno do ângulo). Com câmera ortográfica isso é o mesmo que girar um cartão 3D.
    /// Para um boneco com ossos (2D Animation) ou modelo 3D: o rig fica dentro do visual, com um Animator
    /// que tem os triggers <c>Attack</c>, <c>Hit</c>, <c>Die</c> e <c>Respawn</c> e o bool <c>Running</c> (ver
    /// <c>IdleIdle/Arte/Criar Animator padrão</c>); os mesmos métodos acionam o Animator, e o peso do
    /// movimento por código (<c>_proceduralWeight</c>) pode ser baixado para as animações do rig mandarem.
    /// Ver <c>docs/regras/arte.md</c>.
    /// </remarks>
    public abstract class CharacterView : MonoBehaviour
    {
        /// <summary>Pose do visual em um frame, calculada pela subclasse.</summary>
        protected struct Pose
        {
            /// <summary>Deslocamento a partir dos pés (unidades do mundo). Y também afasta a sombra.</summary>
            public Vector2 Offset;

            /// <summary>Giro no plano da tela, em graus (positivo = anti-horário).</summary>
            public float Roll;

            /// <summary>Giro em Y, em radianos (0 = de frente para o lado normal).</summary>
            public float Yaw;

            /// <summary>Multiplicadores de largura e altura sobre a escala base (achatar e esticar).</summary>
            public Vector2 Stretch;

            /// <summary>Inclinação do corpo com os pés parados: desvio em X por unidade de altura.</summary>
            public float Bend;

            /// <summary>Opacidade (1 = normal). Vale também para a sombra.</summary>
            public float Alpha;

            /// <summary>Flash claro extra (0 a 1), somado ao do golpe.</summary>
            public float Flash;

            /// <summary>Pose neutra: no lugar, sem giro, escala normal, opaco.</summary>
            public static Pose Neutral => new Pose { Stretch = Vector2.one, Alpha = 1f };
        }

        // Hash calculado uma vez: SetTrigger com string faz busca por nome a cada chamada.
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int HitTrigger = Animator.StringToHash("Hit");
        private static readonly int RunningBool = Animator.StringToHash("Running");
        private static readonly int DieTrigger = Animator.StringToHash("Die");
        private static readonly int RespawnTrigger = Animator.StringToHash("Respawn");

        // Abaixo desta velocidade (unidades/s) o boneco conta como parado.
        private const float MovingSpeedThreshold = 0.05f;

        // Abaixo disto a largura do giro em Y é tratada como "de lado" (evita escala zero).
        private const float MinYawWidth = 0.04f;

        [SerializeField, Tooltip("Filho que recebe as animações (posição, giro e escala locais).")]
        private Transform _visual;

        [SerializeField, Tooltip("Opcional. Sprite do personagem.")]
        private SpriteRenderer _spriteRenderer;

        [SerializeField, Tooltip("Opcional (boneco com ossos ou modelo 3D, dentro do visual). Triggers Attack, Hit, Die, Respawn; bool Running.")]
        private Animator _animator;

        [SerializeField, Tooltip("Opcional. Sombra no chão (fica nos pés e encolhe quando o boneco sobe).")]
        private SpriteRenderer _shadow;

        [SerializeField, Range(0f, 1f), Tooltip("Quanto do movimento por código vale (1 = tudo; com rig animado, 0 a 0,3). Transparência e flash valem sempre.")]
        private float _proceduralWeight = 1f;

        [Header("Golpe")]
        [SerializeField]
        private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f);

        [SerializeField, Min(0.01f), Tooltip("Duração da reação ao golpe (cor, tremida e achatamento).")]
        private float _hitSeconds = 0.45f;

        [SerializeField, Range(0f, 1f), Tooltip("Flash branco no instante do golpe.")]
        private float _hitWhiteFlash = 0.75f;

        [SerializeField, Min(0f), Tooltip("Tremidas por segundo da mola após o golpe.")]
        private float _hitWobbleFrequency = 7f;

        [SerializeField, Min(0f), Tooltip("Quão rápido a tremida para.")]
        private float _hitWobbleDamping = 9f;

        [SerializeField, Min(0f), Tooltip("Inclinação máxima ao ser empurrado pelo golpe.")]
        private float _hitBend = 0.22f;

        [SerializeField, Min(0f), Tooltip("Achatamento no golpe (0,12 = 12%).")]
        private float _hitSquash = 0.12f;

        [Header("Volume e sombra")]
        [SerializeField, Min(0f), Tooltip("Largura da luz de borda, em unidades do mundo.")]
        private float _rimWorldWidth = 0.05f;

        [SerializeField, Min(0f), Tooltip("Largura da sombra em fração da largura do desenho.")]
        private float _shadowWidthFactor = 0.75f;

        [SerializeField, Min(0f), Tooltip("Quanto a sombra encolhe por unidade de altura acima do chão.")]
        private float _shadowShrinkPerUnit = 0.35f;

        [SerializeField, Range(0f, 1f), Tooltip("Tamanho mínimo da sombra (fração), mesmo no alto.")]
        private float _shadowMinScale = 0.45f;

        [SerializeField, Min(0.01f), Tooltip("Rapidez da transição entre parado e andando.")]
        private float _moveBlendSpeed = 8f;

        private Transform _root;
        private Transform _shadowTransform;
        private Vector3 _lastRootPosition;
        private Vector3 _shadowBaseScale = Vector3.one;
        private bool _hasAnimator;
        private bool _hasSprite;
        private bool _hasShadow;
        private bool _wasMoving;
        private SpriteRenderer[] _tintRenderers = System.Array.Empty<SpriteRenderer>();
        private Color[] _tintBaseColors = System.Array.Empty<Color>();
        private Color _shadowBaseColor;
        private float _hitAge = float.MaxValue;
        private float _lastAlpha = -1f;
        private bool _colorDirty;
        private Color _statusTint = Color.white;
        private Color _lookTint = Color.white;

        /// <summary>Filho animado.</summary>
        protected Transform Visual { get; private set; }

        /// <summary>Escala local original do visual.</summary>
        protected Vector3 VisualBaseScale { get; private set; }

        /// <summary>Sprite do personagem (pode ser nulo).</summary>
        protected SpriteRenderer SpriteRenderer => _spriteRenderer;

        /// <summary>De 0 (parado) a 1 (andando), suavizado. Usado para misturar as animações.</summary>
        protected float MoveWeight { get; private set; }

        /// <summary>Sombreado "3D" do sprite (inclinação, giro, flash).</summary>
        protected CharacterShading Shading { get; private set; }

        /// <summary>
        /// Lado de onde os golpes vêm: +1 se vêm da esquerda (o corpo é empurrado para a direita),
        /// −1 se vêm da direita. O herói olha para a direita; os monstros, para a esquerda.
        /// </summary>
        protected abstract float HitPushDirection { get; }

        /// <summary>Posição atual da raiz do boneco (os pés), já com a interpolação do quadro.</summary>
        public Vector3 Position => _root.position;

        /// <summary>Move o boneco (a raiz, nos pés) para a posição informada.</summary>
        public void SetPosition(Vector3 position)
        {
            _root.position = position;
        }

        /// <summary>Soma um deslocamento à posição (usado quando o mundo é recentralizado).</summary>
        public void Translate(Vector3 offset)
        {
            _root.position += offset;
            _lastRootPosition += offset;
        }

        /// <summary>Toca a animação de ataque.</summary>
        public void PlayAttack()
        {
            if (_hasAnimator)
            {
                _animator.SetTrigger(AttackTrigger);
            }

            OnAttack();
        }

        /// <summary>Toca a reação a golpe: flash, tremida em mola e achatamento.</summary>
        public void PlayHit()
        {
            if (_hasAnimator)
            {
                _animator.SetTrigger(HitTrigger);
            }

            _hitAge = 0f;
            OnHit();
        }

        /// <summary>Chamado quando o personagem leva um golpe (depois da reação comum).</summary>
        protected virtual void OnHit()
        {
        }

        /// <summary>
        /// Troca o desenho do personagem (pose diferente) e recalcula sombra e sombreado para ele.
        /// Não faz nada se o sprite for o mesmo, então pode ser chamado todo frame.
        /// </summary>
        /// <param name="sprite">Novo desenho; nulo é ignorado.</param>
        protected void SetSprite(Sprite sprite)
        {
            if (!_hasSprite || sprite == null || _spriteRenderer.sprite == sprite)
            {
                return;
            }

            _spriteRenderer.sprite = sprite;
            RefreshShape();
        }

        /// <summary>Avisa o Animator (se houver) que o personagem morreu.</summary>
        protected void TriggerDeathAnimation()
        {
            if (_hasAnimator)
            {
                _animator.SetTrigger(DieTrigger);
            }
        }

        /// <summary>Avisa o Animator (se houver) que o personagem voltou (renasceu ou saiu do pool).</summary>
        protected void TriggerRespawnAnimation()
        {
            if (_hasAnimator)
            {
                _animator.ResetTrigger(DieTrigger);
                _animator.SetTrigger(RespawnTrigger);
            }
        }

        /// <summary>
        /// Cor de estado multiplicada sobre o desenho: laranja queimando, azul lento, dourado no Foco do
        /// caçador. Branco = sem estado. Só marca para repintar quando a cor muda.
        /// </summary>
        public void SetStatusTint(Color tint)
        {
            if (tint == _statusTint)
            {
                return;
            }

            _statusTint = tint;
            _colorDirty = true;
        }

        /// <summary>
        /// Cor fixa da aparência, multiplicada sobre o desenho (ex.: o Orc lançador é o Orc arroxeado).
        /// Branco = desenho original. Diferente da cor de estado, não é zerada por <see cref="ResetVisuals"/>.
        /// </summary>
        public void SetLookTint(Color tint)
        {
            if (tint == _lookTint)
            {
                return;
            }

            _lookTint = tint;
            _colorDirty = true;
        }

        /// <summary>Volta cor, posição e escala ao normal (usado ao reaproveitar o boneco do pool).</summary>
        public virtual void ResetVisuals()
        {
            _hitAge = float.MaxValue;
            _statusTint = Color.white;
            MoveWeight = 0f;
            _lastRootPosition = _root.position;
            _lastAlpha = -1f;
            _colorDirty = true;
            ApplyPose(Pose.Neutral);
        }

        /// <summary>Guarda as referências e o estado visual inicial.</summary>
        protected virtual void Awake()
        {
            // Cache: a propriedade 'transform' e a comparação com null de objetos Unity custam
            // mais do que um campo comum, e estas chamadas acontecem todo frame.
            _root = transform;
            Visual = _visual != null ? _visual : _root;
            VisualBaseScale = Visual.localScale;
            _lastRootPosition = _root.position;
            _hasAnimator = _animator != null;
            _hasSprite = _spriteRenderer != null;
            _hasShadow = _shadow != null;
            CollectTintRenderers();

            if (_hasShadow)
            {
                _shadowTransform = _shadow.transform;
                _shadowBaseColor = _shadow.color;
            }

            Shading = new CharacterShading(_spriteRenderer);
            RefreshShape();
        }

        /// <summary>
        /// Troca a escala base do visual (quando a aparência muda, ex.: tipo de monstro) e recalcula
        /// a sombra e o sombreado para o novo desenho.
        /// </summary>
        protected void SetVisualBaseScale(Vector3 scale)
        {
            VisualBaseScale = scale;
            RefreshShape();
        }

        /// <summary>Chamado quando o ataque começa; cada personagem faz o próprio movimento.</summary>
        protected abstract void OnAttack();

        /// <summary>Calcula a pose do frame (a base soma a reação a golpe e aplica).</summary>
        /// <param name="deltaTime">Segundos desde o último frame.</param>
        /// <param name="pose">Pose a preencher; chega neutra.</param>
        protected abstract void Animate(float deltaTime, ref Pose pose);

        /// <summary>Atualiza movimento, golpe e pose. Subclasses que sobrescrevem chamam a base.</summary>
        protected virtual void Update()
        {
            float deltaTime = Time.deltaTime;
            UpdateMoveWeight(deltaTime);

            Pose pose = Pose.Neutral;
            Animate(deltaTime, ref pose);
            if (_proceduralWeight < 1f)
            {
                BlendTowardNeutral(ref pose, _proceduralWeight);
            }

            AddHitReaction(deltaTime, ref pose);
            ApplyPose(pose);
        }

        // Com rig animado, o movimento do corpo vem das animações; aqui só se mantém uma fração do
        // movimento por código. pose = neutra + (pose − neutra) × peso. Transparência e flash ficam
        // inteiros: são a entrada, a morte e o golpe, que o rig não faz sozinho.
        private static void BlendTowardNeutral(ref Pose pose, float weight)
        {
            pose.Offset *= weight;
            pose.Roll *= weight;
            pose.Yaw *= weight;
            pose.Bend *= weight;
            pose.Stretch = Vector2.one + (pose.Stretch - Vector2.one) * weight;
        }

        private void AddHitReaction(float deltaTime, ref Pose pose)
        {
            if (_hitAge >= _hitSeconds)
            {
                return;
            }

            _hitAge += deltaTime;
            float fade = 1f - Mathf.Clamp01(_hitAge / _hitSeconds); // 1 no golpe → 0 no fim

            // Mola: o corpo é empurrado para trás e balança de volta até parar.
            float wobble = ProceduralMotion.DampedSpring(_hitAge, _hitWobbleFrequency, _hitWobbleDamping);
            pose.Bend += wobble * _hitBend * HitPushDirection;
            pose.Stretch.x *= 1f + wobble * _hitSquash;
            pose.Stretch.y *= 1f - wobble * _hitSquash;

            // Branco forte no instante do golpe, que some rápido (fade³); a cor vermelha dura mais.
            pose.Flash += _hitWhiteFlash * fade * fade * fade;
            _colorDirty = true;
        }

        private void ApplyPose(in Pose pose)
        {
            // Giro em Y: a largura vira cos(ângulo); passando de 90° o desenho aparece espelhado (o verso).
            float yawWidth = Mathf.Cos(pose.Yaw);
            if (Mathf.Abs(yawWidth) < MinYawWidth)
            {
                yawWidth = yawWidth < 0f ? -MinYawWidth : MinYawWidth;
            }

            Vector3 baseScale = VisualBaseScale;
            Visual.localPosition = new Vector3(pose.Offset.x, pose.Offset.y, 0f);
            Visual.localRotation = Quaternion.Euler(0f, 0f, pose.Roll);
            Visual.localScale = new Vector3(
                baseScale.x * pose.Stretch.x * yawWidth,
                baseScale.y * pose.Stretch.y,
                baseScale.z);

            Shading.Apply(pose.Bend, Mathf.Sin(pose.Yaw), Mathf.Clamp01(pose.Flash));
            ApplyColor(pose.Alpha);
            ApplyShadow(pose);
        }

        // Só escreve a cor quando algo mudou: trocar a cor do SpriteRenderer refaz a malha do sprite.
        private void ApplyColor(float alpha)
        {
            if (!_colorDirty && Mathf.Approximately(alpha, _lastAlpha))
            {
                return;
            }

            bool hitActive = _hitAge < _hitSeconds;
            _colorDirty = hitActive; // continua escrevendo enquanto o vermelho some
            _lastAlpha = alpha;

            // Começa na cor do golpe e volta à normal: fração = 1 − idade / duração. Vale para todos os
            // sprites do visual (um só no desenho atual; várias partes num boneco com ossos).
            float fraction = hitActive ? 1f - _hitAge / _hitSeconds : 0f;
            float hitBlend = fraction * fraction;
            for (int i = 0; i < _tintRenderers.Length; i++)
            {
                Color baseColor = _tintBaseColors[i];
                Color color = Color.Lerp(baseColor * _lookTint * _statusTint, _hitFlashColor, hitBlend);
                color.a = baseColor.a * alpha;
                _tintRenderers[i].color = color;
            }

            if (_hasShadow)
            {
                Color shadowColor = _shadowBaseColor;
                shadowColor.a *= alpha;
                _shadow.color = shadowColor;
            }
        }

        // Sombra presa ao chão: segue o X do corpo e encolhe/clareia quando ele sobe.
        // escala = máx(mínimo, 1 − altura × encolhimento)
        private void ApplyShadow(in Pose pose)
        {
            if (!_hasShadow)
            {
                return;
            }

            float height = Mathf.Max(0f, pose.Offset.y);
            float size = Mathf.Max(_shadowMinScale, 1f - height * _shadowShrinkPerUnit);
            float width = size * Mathf.Lerp(1f, pose.Stretch.x, 0.5f);
            _shadowTransform.localPosition = new Vector3(pose.Offset.x, 0f, 0f);
            _shadowTransform.localScale = new Vector3(_shadowBaseScale.x * width, _shadowBaseScale.y * size, 1f);
        }

        // Todos os sprites dentro do visual recebem a cor do golpe e a transparência. Buscado uma vez:
        // GetComponentsInChildren aloca e não pode rodar todo frame.
        private void CollectTintRenderers()
        {
            _tintRenderers = Visual.GetComponentsInChildren<SpriteRenderer>(true);
            _tintBaseColors = new Color[_tintRenderers.Length];
            for (int i = 0; i < _tintRenderers.Length; i++)
            {
                _tintBaseColors[i] = _tintRenderers[i].color;
            }
        }

        // Tamanho do desenho atual → luz de borda do shader e largura da sombra.
        private void RefreshShape()
        {
            float worldScale = Mathf.Abs(VisualBaseScale.y);
            Shading.RefreshShape(_rimWorldWidth, worldScale);

            if (_hasShadow && _hasSprite && _spriteRenderer.sprite != null && _shadow.sprite != null)
            {
                // A sombra (sprite de 1 unidade de largura) fica com a largura do desenho × fator,
                // e com a metade disso de altura (elipse achatada, luz vinda de cima).
                float spriteWidth = _spriteRenderer.sprite.bounds.size.x * Mathf.Abs(VisualBaseScale.x);
                float shadowSpriteWidth = Mathf.Max(0.0001f, _shadow.sprite.bounds.size.x);
                float scale = spriteWidth * _shadowWidthFactor / shadowSpriteWidth;
                _shadowBaseScale = new Vector3(scale, scale, 1f);
            }
        }

        // O Core não diz "está andando": deduzimos pela mudança de posição entre frames.
        private void UpdateMoveWeight(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 position = _root.position;
            float speed = (position - _lastRootPosition).magnitude / deltaTime;
            _lastRootPosition = position;

            bool moving = speed > MovingSpeedThreshold;
            MoveWeight = Mathf.MoveTowards(MoveWeight, moving ? 1f : 0f, _moveBlendSpeed * deltaTime);
            if (_hasAnimator && moving != _wasMoving)
            {
                _animator.SetBool(RunningBool, moving);
            }

            _wasMoving = moving;
        }
    }
}
