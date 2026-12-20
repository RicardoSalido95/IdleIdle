using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Boneco do herói arqueiro. Com folha de animação (<see cref="HeroClips"/>), toca quadro a quadro
    /// parado, correndo, puxando e soltando a flecha no ritmo dos disparos, levando golpe e caindo; sem
    /// ela, troca entre desenhos soltos por ação. Nos dois casos soma animações procedurais por cima:
    /// <list type="bullet">
    /// <item>corrida: passada com pulinho, achata no apoio e estica no alto, corpo inclinado para frente;</item>
    /// <item>parado: respira, balança de leve e gira um pouco em Y, mostrando o volume da luz;</item>
    /// <item>disparo: tranco da corda que joga o corpo para trás e volta em mola;</item>
    /// <item>derrota: fica caído um instante, some e volta girando em Y, "estourando" no tamanho certo.</item>
    /// </list>
    /// </summary>
    public sealed class HeroView : CharacterView
    {
        private const float FullTurn = 2f * Mathf.PI;

        // Acima deste peso de movimento (0 parado, 1 andando) o desenho de corrida entra.
        private const float RunPoseThreshold = 0.5f;

        // Segue mirando enquanto o último disparo foi há menos que isto × o intervalo entre disparos;
        // depois disso o combate acabou e ele volta a ficar parado.
        private const float AimHoldIntervals = 1.6f;

        // Parte do tempo até o próximo disparo usada para puxar a corda; o resto fica segurando a mira.
        private const float DrawTimeFraction = 0.8f;

        // Intervalos maiores que isto não são ritmo de combate (foi uma pausa): não entram na medida.
        private const float MaxMeasuredIntervalSeconds = 3f;

        /// <summary>
        /// Animações quadro a quadro do herói (folha de pixel art). Com elas, os desenhos soltos
        /// (<c>_idleSprite</c> etc.) deixam de ser usados.
        /// </summary>
        [System.Serializable]
        public struct HeroClips
        {
            /// <summary>Parado (repete).</summary>
            public FrameClip Idle;

            /// <summary>Correndo (repete).</summary>
            public FrameClip Run;

            /// <summary>Disparo inteiro: descansa, encaixa a flecha, puxa, solta e acompanha.</summary>
            public FrameClip Shoot;

            /// <summary>Levando golpe (uma vez).</summary>
            public FrameClip Hit;

            /// <summary>Caindo derrotado (uma vez, para no último quadro).</summary>
            public FrameClip Death;

            /// <summary>Quadro do disparo em que a flecha sai do arco.</summary>
            public int ShootReleaseFrame;

            /// <summary>Se a folha foi carregada.</summary>
            public bool HasFrames => Idle.HasFrames;
        }

        [Header("Animação quadro a quadro (opcional; substitui as poses)")]
        [SerializeField]
        private HeroClips _clips;

        [Header("Poses (opcionais; sem elas fica o desenho atual)")]
        [SerializeField]
        private Sprite _idleSprite;

        [SerializeField]
        private Sprite _runSprite;

        [SerializeField, Tooltip("Desenho logo após soltar a flecha.")]
        private Sprite _shootSprite;

        [SerializeField, Tooltip("Desenho ao levar golpe.")]
        private Sprite _hitSprite;

        [SerializeField, Tooltip("Desenho caído, ao ser derrotado.")]
        private Sprite _downSprite;

        [SerializeField, Min(0f), Tooltip("Quanto tempo o desenho de disparo fica depois de cada flecha.")]
        private float _shootPoseSeconds = 0.25f;

        [SerializeField, Min(0f), Tooltip("Quanto tempo o desenho de golpe fica.")]
        private float _hitPoseSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("Quanto tempo fica caído antes de voltar (0 = volta direto).")]
        private float _downSeconds = 0.8f;

        [Header("Corrida")]
        [SerializeField, Min(0f), Tooltip("Altura do pulinho de cada passo (unidades do mundo).")]
        private float _runBobHeight = 0.1f;

        [SerializeField, Min(0f), Tooltip("Passos por segundo.")]
        private float _runStepsPerSecond = 2.6f;

        [SerializeField, Tooltip("Inclinação para frente ao correr (graus).")]
        private float _runLeanDegrees = 1.5f;

        [SerializeField, Min(0f), Tooltip("Inclinação do corpo para frente ao correr (desvio por altura).")]
        private float _runBend = 0.03f;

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
        private float _downAge = float.MaxValue;
        private float _shootPoseAge = float.MaxValue;
        private float _hitPoseAge = float.MaxValue;

        // Quadro a quadro: tempo das animações que repetem, tempo desde o último disparo e o intervalo
        // medido entre disparos (a View não conhece a velocidade de ataque; mede pelo próprio ritmo).
        private float _loopTime;
        private float _timeSinceAttack = float.MaxValue;
        private float _attackInterval = 1f;

        // Desenho que está na tela: comparado aqui para só trocar o sprite quando a pose muda.
        private Sprite _currentSprite;

        /// <summary>Ponto de saída da flecha em relação aos pés, em unidades do mundo.</summary>
        public Vector2 ArrowLaunchOffset => _arrowLaunchOffset;

        /// <inheritdoc/>
        // Monstros vêm da direita: o golpe empurra o topo do corpo para a esquerda.
        protected override float HitPushDirection => -1f;

        /// <summary>
        /// Toca a derrota e a volta do herói: fica caído por <c>_downSeconds</c> (se houver desenho caído),
        /// some e reaparece girando.
        /// </summary>
        public void PlayRespawn()
        {
            _recoilAge = float.MaxValue;
            _shootPoseAge = float.MaxValue;
            _hitPoseAge = float.MaxValue;
            _timeSinceAttack = float.MaxValue;
            bool showDown = (_downSprite != null || _clips.Death.HasFrames) && _downSeconds > 0f;
            _downAge = showDown ? 0f : float.MaxValue;
            _respawnAge = showDown ? float.MaxValue : 0f;
            if (!showDown)
            {
                TriggerRespawnAnimation();
            }
        }

        /// <inheritdoc/>
        public override void ResetVisuals()
        {
            _recoilAge = float.MaxValue;
            _respawnAge = float.MaxValue;
            _downAge = float.MaxValue;
            _shootPoseAge = float.MaxValue;
            _hitPoseAge = float.MaxValue;
            _timeSinceAttack = float.MaxValue;
            base.ResetVisuals();
        }

        /// <inheritdoc/>
        protected override void Awake()
        {
            base.Awake();
            _currentSprite = SpriteRenderer != null ? SpriteRenderer.sprite : null;
        }

        /// <inheritdoc/>
        protected override void OnAttack()
        {
            _recoilAge = 0f;
            _shootPoseAge = 0f;
            if (_timeSinceAttack < MaxMeasuredIntervalSeconds)
            {
                _attackInterval = _timeSinceAttack;
            }

            _timeSinceAttack = 0f;
        }

        /// <inheritdoc/>
        protected override void OnHit()
        {
            _hitPoseAge = 0f;
        }

        /// <inheritdoc/>
        protected override void Animate(float deltaTime, ref Pose pose)
        {
            float run = MoveWeight;
            float idle = 1f - run;
            _runPhase = Mathf.Repeat(_runPhase + deltaTime * _runStepsPerSecond * Mathf.PI, FullTurn);
            _breathPhase = Mathf.Repeat(_breathPhase + deltaTime * _breathsPerSecond * FullTurn, FullTurn);

            _shootPoseAge += deltaTime;
            _hitPoseAge += deltaTime;
            _timeSinceAttack += deltaTime;
            _loopTime += deltaTime;
            if (AddDown(deltaTime, ref pose))
            {
                return;
            }

            AddRun(run, ref pose);
            AddIdle(idle, ref pose);
            AddRecoil(deltaTime, ref pose);
            AddRespawn(deltaTime, ref pose);
            ShowSprite(_clips.HasFrames ? ChooseFrame(run) : ChoosePoseSprite(run));
        }

        // Quadro a quadro. Prioridade: mira (em combate e parado) > golpe > corrida > parado. A mira vem
        // antes do golpe porque os monstros batem a toda hora; se o golpe mandasse, o arco travaria.
        private Sprite ChooseFrame(float run)
        {
            if (IsAiming(run))
            {
                return AimFrame();
            }

            if (_hitPoseAge < _clips.Hit.Duration)
            {
                return _clips.Hit.FrameAt(_hitPoseAge, false);
            }

            FrameClip loop = run > RunPoseThreshold && _clips.Run.HasFrames ? _clips.Run : _clips.Idle;
            return loop.FrameAt(_loopTime, true);
        }

        private bool IsAiming(float run)
        {
            return _clips.Shoot.HasFrames && run <= RunPoseThreshold && _timeSinceAttack < _attackInterval * AimHoldIntervals;
        }

        // Ciclo do arco preso ao ritmo real dos disparos: no disparo mostra a flecha saindo e o
        // acompanhamento (do quadro de soltar até o fim), depois puxa a corda de novo (quadros 1 até o
        // anterior ao de soltar) a tempo do próximo disparo e segura a mira no último.
        private Sprite AimFrame()
        {
            Sprite[] frames = _clips.Shoot.Frames;
            int release = Mathf.Clamp(_clips.ShootReleaseFrame, 2, frames.Length - 1);
            // Ataque muito rápido: acelera os quadros para o ciclo inteiro caber no intervalo.
            float frameTime = Mathf.Min(1f / _clips.Shoot.FramesPerSecond, _attackInterval / (frames.Length - 1));
            int followFrames = frames.Length - release;
            float followTime = followFrames * frameTime;
            if (_timeSinceAttack < followTime)
            {
                return frames[release + Mathf.Min(followFrames - 1, (int)(_timeSinceAttack / frameTime))];
            }

            int drawFrames = release - 1;
            float drawTime = Mathf.Max(frameTime, (_attackInterval - followTime) * DrawTimeFraction);
            float progress = (_timeSinceAttack - followTime) / drawTime;
            return frames[1 + Mathf.Min(drawFrames - 1, (int)(progress * drawFrames))];
        }

        // Prioridade: golpe > disparo > corrida > parado. Pose sem desenho cai para a seguinte.
        private Sprite ChoosePoseSprite(float run)
        {
            if (_hitPoseAge < _hitPoseSeconds && _hitSprite != null)
            {
                return _hitSprite;
            }

            if (_shootPoseAge < _shootPoseSeconds && _shootSprite != null)
            {
                return _shootSprite;
            }

            if (run > RunPoseThreshold && _runSprite != null)
            {
                return _runSprite;
            }

            return _idleSprite;
        }

        private void ShowSprite(Sprite sprite)
        {
            if (sprite == null || ReferenceEquals(sprite, _currentSprite))
            {
                return;
            }

            _currentSprite = sprite;
            if (_clips.HasFrames && SpriteRenderer != null)
            {
                // Quadros da folha têm o mesmo tamanho e os pés no mesmo ponto: sombra e sombreado
                // não mudam, então troca direto sem o recálculo de forma do SetSprite.
                SpriteRenderer.sprite = sprite;
                return;
            }

            SetSprite(sprite);
        }

        // Caído: desenho parado no chão, que some no último terço; ao fim começa a volta.
        // Devolve true enquanto está caído (as outras animações ficam de fora).
        private bool AddDown(float deltaTime, ref Pose pose)
        {
            if (_downAge >= _downSeconds)
            {
                return false;
            }

            _downAge += deltaTime;
            ShowSprite(_clips.Death.HasFrames ? _clips.Death.FrameAt(_downAge, false) : _downSprite);
            float t = Mathf.Clamp01(_downAge / _downSeconds);
            pose.Alpha *= Mathf.Clamp01((1f - t) * 3f);
            if (_downAge >= _downSeconds)
            {
                _respawnAge = 0f;
                ShowSprite(_clips.HasFrames ? _clips.Idle.Frames[0] : _idleSprite);
                TriggerRespawnAnimation();
            }

            return true;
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
