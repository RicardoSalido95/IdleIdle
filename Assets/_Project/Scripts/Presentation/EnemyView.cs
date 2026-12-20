using System;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Boneco de um monstro. Reaproveitado pelo <see cref="EnemyViewPool"/>: um prefab só, e a
    /// aparência (sprite, tamanho, se voa) muda conforme o tipo sorteado pelo Core.
    /// Animações procedurais com volume "3D":
    /// <list type="bullet">
    /// <item>entrada: "estoura" do chão com um pulinho;</item>
    /// <item>andar: passos com pulinho, achata no apoio, gingado e corpo inclinado rumo ao herói;</item>
    /// <item>parado: respira e gira um pouco em Y; quem voa flutua e balança mais;</item>
    /// <item>ataque: bote esticado, com o corpo inclinado à frente;</item>
    /// <item>morte: pula, gira em Y mostrando o verso, encolhe e some.</item>
    /// </list>
    /// Monstros com folha de animação (quadros desenhados de andar, parado, golpe, dano e morte) tocam
    /// os quadros e guardam só uma fração do movimento por código, para não brigar com o desenho.
    /// </summary>
    public sealed class EnemyView : CharacterView
    {
        private const float FullTurn = 2f * Mathf.PI;

        // Razão áurea: espalha a fase de cada monstro (pelo Id) para não andarem todos no mesmo passo.
        private const float PhaseSpread = 0.618034f;

        /// <summary>Aparência de um tipo de monstro.</summary>
        [Serializable]
        public struct EnemyLook
        {
            /// <summary>Imagem do monstro (pivô nos pés).</summary>
            public Sprite Sprite;

            /// <summary>Escala do desenho.</summary>
            public float Scale;

            /// <summary>Altura em que flutua acima do chão (0 = anda no chão).</summary>
            public float HoverHeight;

            /// <summary>Se o desenho olha para a direita (é espelhado para olhar o herói, à esquerda).</summary>
            public bool FacesRight;

            /// <summary>Quadros de andar (em laço). Sem quadros, o monstro usa só <see cref="Sprite"/>.</summary>
            public FrameClip Walk;

            /// <summary>Quadros parado (em laço).</summary>
            public FrameClip Idle;

            /// <summary>Quadros do golpe (uma vez).</summary>
            public FrameClip Attack;

            /// <summary>Quadros ao levar dano (uma vez).</summary>
            public FrameClip Hurt;

            /// <summary>Quadros da morte (uma vez; fica no último e some).</summary>
            public FrameClip Death;

            /// <summary>
            /// Cor multiplicada sobre o desenho, para um tipo reaproveitar a arte de outro com outra cor.
            /// Cor zerada (campo não preenchido) = desenho original.
            /// </summary>
            public Color Tint;
        }

        // Acima deste peso de movimento toca o andar; abaixo, o parado.
        private const float WalkClipThreshold = 0.5f;

        [SerializeField, Tooltip("Uma aparência por tipo de monstro (índice = tipo do Core).")]
        private EnemyLook[] _looks = Array.Empty<EnemyLook>();

        [SerializeField, Min(1f), Tooltip("Quanto o chefe de fase é maior que o monstro comum do mesmo tipo (1,6 = 60% maior).")]
        private float _bossScale = 1.6f;

        [Header("Entrada")]
        [SerializeField, Min(0.01f)]
        private float _spawnSeconds = 0.35f;

        [SerializeField, Min(0f), Tooltip("Altura do pulinho ao aparecer.")]
        private float _spawnHopHeight = 0.25f;

        [Header("Andar")]
        [SerializeField, Tooltip("Gingado de um lado para o outro ao andar (graus).")]
        private float _walkRockDegrees = 6f;

        [SerializeField, Min(0f)]
        private float _walkStepsPerSecond = 2.2f;

        [SerializeField, Min(0f)]
        private float _walkBobHeight = 0.08f;

        [SerializeField, Min(0f), Tooltip("Achatar/esticar a cada passo (0,08 = 8%).")]
        private float _walkSquash = 0.08f;

        [SerializeField, Min(0f), Tooltip("Inclinação rumo ao herói ao andar (desvio por altura).")]
        private float _walkBend = 0.1f;

        [Header("Parado e voo")]
        [SerializeField, Min(0f)]
        private float _breathScale = 0.035f;

        [SerializeField, Min(0f)]
        private float _breathsPerSecond = 0.9f;

        [SerializeField, Min(0f), Tooltip("Giro em Y de um lado para o outro (graus); quem voa gira o dobro.")]
        private float _idleTurnDegrees = 14f;

        [SerializeField, Min(0f), Tooltip("Amplitude da flutuação de quem voa.")]
        private float _hoverAmplitude = 0.15f;

        [SerializeField, Min(0f)]
        private float _hoverCyclesPerSecond = 0.8f;

        [Header("Ataque")]
        [SerializeField, Min(0f), Tooltip("Avanço do bote ao atacar (unidades do mundo).")]
        private float _lungeDistance = 0.35f;

        [SerializeField, Min(0.01f)]
        private float _lungeSeconds = 0.35f;

        [SerializeField, Min(0f), Tooltip("Quanto estica no bote (0,15 = 15%).")]
        private float _lungeSquash = 0.15f;

        [SerializeField, Min(0f), Tooltip("Inclinação do corpo no bote (desvio por altura).")]
        private float _lungeBend = 0.3f;

        [Header("Morte")]
        [SerializeField, Min(0.01f)]
        private float _deathSeconds = 0.55f;

        [SerializeField, Min(0f), Tooltip("Altura do pulo ao morrer.")]
        private float _deathHopHeight = 0.45f;

        [SerializeField, Min(0f), Tooltip("Meias-voltas em Y ao morrer (1 = mostra o verso).")]
        private float _deathHalfTurns = 1.5f;

        [Header("Folha de animação")]
        [SerializeField, Range(0f, 1f), Tooltip("Quanto do movimento por código (passos, respiração, bote) fica nos monstros com quadros desenhados.")]
        private float _animatedMotionWeight = 0.25f;

        [SerializeField, Min(0.01f), Tooltip("Tempo para sumir depois do último quadro da morte.")]
        private float _deathFadeSeconds = 0.35f;

        [Header("Barra de vida")]
        [SerializeField, Tooltip("Raiz da barra de vida (escondida com vida cheia).")]
        private Transform _healthBar;

        [SerializeField, Tooltip("Preenchimento da barra (pivô à esquerda; a escala X é a fração de vida).")]
        private Transform _healthFill;

        [SerializeField, Min(0f), Tooltip("Espaço entre o topo do monstro e a barra.")]
        private float _healthBarGap = 0.15f;

        private float _walkPhase;
        private float _idlePhase;
        private float _hoverPhase;
        private float _spawnAge = float.MaxValue;
        private float _lungeAge = float.MaxValue;
        private float _deathAge = float.MaxValue;
        private float _hoverHeight;
        private float _healthFraction = -1f;
        private Action<EnemyView> _onDeathFinished;

        // Folha de animação do tipo atual (cópia da struct: só lida, sem alocação).
        private EnemyLook _look;
        private bool _animated;
        private bool _flipped;
        private float _deathDuration;
        private float _attackAge = float.MaxValue;
        private float _hurtAge = float.MaxValue;
        private float _loopTime;
        private Sprite _shownFrame;

        /// <summary>Id do inimigo do Core que este boneco representa no momento.</summary>
        public int EnemyId { get; private set; }

        /// <summary>Altura (acima dos pés) onde as flechas acertam: o meio do corpo.</summary>
        public float HitHeight { get; private set; }

        /// <summary>Se está tocando a animação de morte (já não pertence a nenhum inimigo vivo).</summary>
        public bool IsDying => _deathAge < _deathDuration;

        /// <inheritdoc/>
        // Flechas vêm da esquerda: o golpe empurra o topo do corpo para a direita. Com o desenho
        // espelhado (escala X negativa), a inclinação local sai invertida na tela, então troca o sinal.
        protected override float HitPushDirection => _flipped ? -1f : 1f;

        /// <summary>Liga o boneco a um inimigo do Core (ao sair do pool) e aplica a aparência do tipo.</summary>
        /// <param name="isBoss">Chefe de fase: o mesmo desenho, maior.</param>
        public void Bind(int enemyId, int kind, bool isBoss = false)
        {
            EnemyId = enemyId;
            _onDeathFinished = null;
            ApplyLook(kind, isBoss);
            ResetVisuals(); // pode ter voltado ao pool no meio de um efeito
            SetHealth(1f);

            // Cada monstro começa num ponto diferente do ciclo: fase = fração(Id × 0,618) × volta.
            float phase = Mathf.Repeat(enemyId * PhaseSpread, 1f) * FullTurn;
            _walkPhase = phase;
            _idlePhase = phase;
            _hoverPhase = phase;
            _loopTime = Mathf.Repeat(enemyId * PhaseSpread, 1f) * Mathf.Max(_look.Walk.Duration, _look.Idle.Duration);
            _spawnAge = 0f;
            TriggerRespawnAnimation(); // boneco reaproveitado do pool pode estar parado na pose de morte
        }

        /// <summary>Atualiza a barra de vida. Só mexe na cena quando o valor muda.</summary>
        /// <param name="fraction">Vida atual / vida máxima, de 0 a 1.</param>
        public void SetHealth(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (Mathf.Approximately(fraction, _healthFraction) || _healthBar == null)
            {
                return;
            }

            _healthFraction = fraction;
            bool show = fraction < 1f && fraction > 0f;
            if (_healthBar.gameObject.activeSelf != show)
            {
                _healthBar.gameObject.SetActive(show);
            }

            Vector3 scale = _healthFill.localScale;
            scale.x = fraction;
            _healthFill.localScale = scale;
        }

        /// <summary>
        /// Começa a animação de morte. Ao terminar, chama <paramref name="onFinished"/> (que devolve o
        /// boneco ao pool). Passar sempre o mesmo delegate guardado, para não alocar a cada morte.
        /// </summary>
        public void PlayDeath(Action<EnemyView> onFinished)
        {
            _onDeathFinished = onFinished;
            _deathAge = 0f;
            _lungeAge = float.MaxValue;
            SetHealth(0f);
            TriggerDeathAnimation();
        }

        /// <inheritdoc/>
        public override void ResetVisuals()
        {
            _spawnAge = float.MaxValue;
            _lungeAge = float.MaxValue;
            _deathAge = float.MaxValue;
            _attackAge = float.MaxValue;
            _hurtAge = float.MaxValue;
            base.ResetVisuals();
        }

        /// <inheritdoc/>
        protected override void OnAttack()
        {
            _lungeAge = 0f;
            _attackAge = 0f;
        }

        /// <inheritdoc/>
        protected override void OnHit()
        {
            _hurtAge = 0f;
        }

        /// <inheritdoc/>
        protected override void Animate(float deltaTime, ref Pose pose)
        {
            if (IsDying)
            {
                AnimateDeath(deltaTime, ref pose);
                return;
            }

            float walk = MoveWeight;
            float idle = 1f - walk;
            // Um meio ciclo de seno por passo: o |seno| dá um pulinho por passo e o seno ginga
            // para um lado num passo e para o outro no seguinte.
            _walkPhase = Mathf.Repeat(_walkPhase + deltaTime * _walkStepsPerSecond * Mathf.PI, FullTurn);
            _idlePhase = Mathf.Repeat(_idlePhase + deltaTime * _breathsPerSecond * FullTurn, FullTurn);
            _hoverPhase = Mathf.Repeat(_hoverPhase + deltaTime * _hoverCyclesPerSecond * FullTurn, FullTurn);

            // Com quadros desenhados, o corpo já anda e respira no desenho: o código só acrescenta um pouco.
            float motion = _animated ? _animatedMotionWeight : 1f;
            AddWalk(walk * motion, ref pose);
            AddIdle(idle * motion, ref pose);
            AddHover(ref pose);
            AddLunge(deltaTime, motion, ref pose);
            if (_flipped)
            {
                pose.Bend = -pose.Bend; // escala X negativa inverte a inclinação local na tela
            }

            AddSpawn(deltaTime, ref pose);
            if (_animated)
            {
                ShowFrame(ChooseFrame(deltaTime, walk));
            }
        }

        // Prioridade: golpe > dano > andar/parado. O golpe fica na frente porque o dano chega a cada
        // flecha; se o dano mandasse, o golpe quase nunca apareceria.
        private Sprite ChooseFrame(float deltaTime, float walk)
        {
            _loopTime += deltaTime;
            if (_attackAge < _look.Attack.Duration)
            {
                _attackAge += deltaTime;
                return _look.Attack.FrameAt(_attackAge, false);
            }

            if (_hurtAge < _look.Hurt.Duration)
            {
                _hurtAge += deltaTime;
                return _look.Hurt.FrameAt(_hurtAge, false);
            }

            FrameClip loop = walk > WalkClipThreshold && _look.Walk.HasFrames ? _look.Walk : _look.Idle;
            return loop.FrameAt(_loopTime, true);
        }

        // Todos os quadros têm o mesmo tamanho e pés no mesmo ponto: trocar o sprite não muda sombra
        // nem sombreado, então não precisa recalcular a forma (ver CharacterView.SetSprite).
        private void ShowFrame(Sprite frame)
        {
            if (ReferenceEquals(frame, _shownFrame) || SpriteRenderer == null)
            {
                return;
            }

            _shownFrame = frame;
            SpriteRenderer.sprite = frame;
        }

        private void AddWalk(float walk, ref Pose pose)
        {
            float step = Mathf.Abs(Mathf.Sin(_walkPhase));
            float high = step * 2f - 1f; // −1 no apoio, +1 no alto do passo
            pose.Offset.y += step * _walkBobHeight * walk;
            pose.Roll += Mathf.Sin(_walkPhase) * _walkRockDegrees * walk;
            pose.Stretch.x *= 1f - high * _walkSquash * walk;
            pose.Stretch.y *= 1f + high * _walkSquash * walk;
            pose.Bend -= _walkBend * walk; // negativo = topo para a esquerda, rumo ao herói
        }

        private void AddIdle(float idle, ref Pose pose)
        {
            float breath = Mathf.Sin(_idlePhase);
            pose.Stretch.y *= 1f + breath * _breathScale * idle;
            pose.Stretch.x *= 1f - breath * _breathScale * 0.6f * idle;
            pose.Yaw += Mathf.Sin(_idlePhase * 0.5f) * _idleTurnDegrees * Mathf.Deg2Rad * idle;
        }

        private void AddHover(ref Pose pose)
        {
            if (_hoverHeight <= 0f)
            {
                return;
            }

            float wave = Mathf.Sin(_hoverPhase);
            pose.Offset.y += _hoverHeight + wave * _hoverAmplitude;
            // Voando, o corpo balança e gira mais (sem chão para firmar).
            pose.Roll += Mathf.Cos(_hoverPhase) * _walkRockDegrees;
            pose.Yaw += Mathf.Sin(_hoverPhase * 0.5f) * _idleTurnDegrees * Mathf.Deg2Rad;
            pose.Bend += wave * _walkBend * 0.5f;
        }

        // Bote: avança esticado e volta. Começa já no avanço porque o evento chega na hora do dano
        // (um "tomar impulso" antes deixaria o golpe no herói adiantado em relação ao bote).
        private void AddLunge(float deltaTime, float weight, ref Pose pose)
        {
            if (_lungeAge >= _lungeSeconds)
            {
                return;
            }

            _lungeAge += deltaTime;
            float t = Mathf.Clamp01(_lungeAge / _lungeSeconds);

            // Arco de seno com subida rápida (EaseOut): sai num tranco e volta devagar.
            float strike = Mathf.Sin(ProceduralMotion.EaseOut(t) * Mathf.PI) * weight;
            pose.Offset.x -= strike * _lungeDistance;
            pose.Offset.y += strike * _lungeDistance * 0.3f;
            pose.Stretch.x *= 1f + strike * _lungeSquash;
            pose.Stretch.y *= 1f - strike * _lungeSquash * 0.5f;
            pose.Bend -= strike * _lungeBend;
        }

        private void AddSpawn(float deltaTime, ref Pose pose)
        {
            if (_spawnAge >= _spawnSeconds)
            {
                return;
            }

            _spawnAge += deltaTime;
            float t = Mathf.Clamp01(_spawnAge / _spawnSeconds);
            pose.Stretch *= Mathf.Max(0.05f, ProceduralMotion.EaseOutBack(t));
            pose.Offset.y += ProceduralMotion.Hop(t) * _spawnHopHeight;
        }

        private void AnimateDeath(float deltaTime, ref Pose pose)
        {
            if (_animated)
            {
                AnimateDrawnDeath(deltaTime, ref pose);
                return;
            }

            _deathAge += deltaTime;
            float t = Mathf.Clamp01(_deathAge / _deathSeconds); // 0 → 1

            // Pula, gira em Y (passando de 90° mostra o verso), tomba, encolhe e some.
            pose.Offset.y += _hoverHeight + ProceduralMotion.Hop(t) * _deathHopHeight;
            pose.Yaw += ProceduralMotion.EaseOut(t) * _deathHalfTurns * Mathf.PI;
            pose.Roll += t * 30f;
            pose.Stretch *= Mathf.Lerp(1f, 0.45f, ProceduralMotion.EaseIn(t));
            pose.Alpha = 1f - ProceduralMotion.EaseIn(t);
            pose.Flash += (1f - t) * 0.5f;

            if (_deathAge >= _deathSeconds)
            {
                _onDeathFinished?.Invoke(this);
            }
        }

        // Morte desenhada: toca os quadros (o boneco cai), fica no último e some em seguida.
        // Sem giro nem pulo, que brigariam com o desenho; só um flash no começo.
        private void AnimateDrawnDeath(float deltaTime, ref Pose pose)
        {
            _deathAge += deltaTime;
            float clip = _look.Death.Duration;
            float fade = Mathf.Clamp01((_deathAge - clip) / _deathFadeSeconds); // 0 até acabar os quadros
            pose.Offset.y += _hoverHeight;
            pose.Alpha = 1f - ProceduralMotion.EaseIn(fade);
            pose.Flash += Mathf.Clamp01(1f - _deathAge / Mathf.Max(0.01f, clip)) * 0.3f;
            ShowFrame(_look.Death.FrameAt(_deathAge, false));

            if (_deathAge >= _deathDuration)
            {
                _onDeathFinished?.Invoke(this);
            }
        }

        private void ApplyLook(int kind, bool isBoss)
        {
            _deathDuration = _deathSeconds;
            if (_looks.Length == 0)
            {
                HitHeight = 0.5f;
                return;
            }

            // Tipo fora da lista (Core com mais tipos que a arte) usa o resto da divisão.
            EnemyLook look = _looks[Mathf.Abs(kind) % _looks.Length];
            _look = look;
            SetLookTint(look.Tint.a > 0f ? look.Tint : Color.white);
            _animated = look.Idle.HasFrames;
            _flipped = look.FacesRight;
            _deathDuration = _animated && look.Death.HasFrames ? look.Death.Duration + _deathFadeSeconds : _deathSeconds;
            float scale = (look.Scale > 0f ? look.Scale : 1f) * (isBoss ? _bossScale : 1f);
            _hoverHeight = look.HoverHeight;

            float height = 1f;
            Sprite sprite = _animated ? look.Idle.Frames[0] : look.Sprite;
            if (SpriteRenderer != null)
            {
                SpriteRenderer.sprite = sprite;
                _shownFrame = sprite;
                height = sprite != null ? sprite.bounds.max.y * scale : 1f;
            }

            // Escala X negativa espelha o desenho (inclusive sombreado e sombra, que usam o valor absoluto).
            SetVisualBaseScale(new Vector3(_flipped ? -scale : scale, scale, 1f));
            HitHeight = _hoverHeight + height * 0.5f;

            if (_healthBar != null)
            {
                _healthBar.localPosition = new Vector3(0f, _hoverHeight + height + _healthBarGap, 0f);
            }

            _healthFraction = -1f;
        }
    }
}
