using System;
using System.Collections.Generic;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;
using IdleIdle.Core.Skills;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Desenha o mundo da simulação na cena: posiciona herói, monstros e flechas, cria e recicla
    /// bonecos, dispara animações a partir dos eventos do Core e troca o cenário pela fase.
    /// Só lê o Core; nunca altera regra.
    /// </summary>
    public sealed class WorldPresenter : MonoBehaviour
    {
        // Capacidades iniciais das coleções, para não crescerem (e alocarem) durante o jogo.
        private const int InitialEnemyCapacity = 32;
        private const int InitialArrowCapacity = 64;
        private const int InitialShotCapacity = 32;

        // Arco da flecha: altura máxima = distância × fator. Desenho apenas; o Core voa em linha reta.
        private const float ParabolaPeak = 4f;

        // Chuva de flechas: quantas faíscas caem, o intervalo entre elas e a altura acima do chão.
        // Desenho apenas; quem decide quem leva dano é o Core (raio em SkillConfig).
        private const int RainDrops = 7;
        private const float RainDropInterval = 0.06f;
        private const float RainSparkHeight = 0.6f;
        private const float GoldenRatioFraction = 0.618034f;

        [SerializeField]
        private HeroView _heroView;

        [SerializeField]
        private EnemyViewPool _enemyPool;

        [SerializeField]
        private ArrowViewPool _arrowPool;

        [SerializeField]
        private SideScrollCamera _camera;

        [SerializeField]
        private ParallaxBackground _background;

        [SerializeField, Tooltip("Opcional. Faíscas, clarões e tremida da câmera do combate.")]
        private CombatEffects _effects;

        [SerializeField, Min(0f), Tooltip("Altura do arco da flecha em fração da distância (0 = reta).")]
        private float _arrowArcFactor = 0.06f;

        [SerializeField, Tooltip("Opcional. Explosões e brilhos das habilidades.")]
        private SkillEffectPlayer _skillEffects;

        [SerializeField, Tooltip("Opcional. Partículas de clima por bioma (vaga-lumes, neve, areia).")]
        private AmbientParticles _ambient;

        [SerializeField, Tooltip("Cor do monstro queimando (Flecha de fogo).")]
        private Color _burningTint = new Color(1f, 0.5f, 0.3f);

        [SerializeField, Tooltip("Cor do monstro lento (Flecha de gelo).")]
        private Color _slowedTint = new Color(0.45f, 0.7f, 1f);

        [SerializeField, Tooltip("Cor do herói durante o Foco do caçador.")]
        private Color _focusTint = new Color(1f, 0.92f, 0.6f);

        private readonly Dictionary<int, EnemyView> _activeEnemies = new Dictionary<int, EnemyView>(InitialEnemyCapacity);
        private readonly Dictionary<int, ArrowView> _activeArrows = new Dictionary<int, ArrowView>(InitialArrowCapacity);
        private readonly Dictionary<int, ShotView> _activeShots = new Dictionary<int, ShotView>(InitialShotCapacity);
        private readonly List<EnemyView> _dyingEnemies = new List<EnemyView>(InitialEnemyCapacity);
        private Action<EnemyView> _onEnemyDeathFinished;
        private GameSimulation _simulation;
        private int _shownLevel;

        /// <summary>Liga o presenter a uma simulação e passa a escutar os eventos dela.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;

            GameEvents events = simulation.Events;
            events.EnemySpawned += OnEnemySpawned;
            events.EnemyDied += OnEnemyDied;
            events.EnemyDespawned += OnEnemyDespawned;
            events.EnemyHit += OnEnemyHit;
            events.HeroHit += OnHeroHit;
            events.HeroAttacked += OnHeroAttacked;
            events.ProjectileFired += OnProjectileFired;
            events.ProjectileEnded += OnProjectileEnded;
            events.ProjectileRedirected += OnProjectileRedirected;
            events.StageChanged += OnStageChanged;
            events.WorldRecentered += OnWorldRecentered;
            events.HeroDefeated += OnHeroDefeated;
            events.SkillCast += OnSkillCast;
            events.EnemyShotFired += OnEnemyShotFired;
            events.EnemyShotEnded += OnEnemyShotEnded;
            events.HeroLevelChanged += OnHeroLevelChanged;
            _shownLevel = simulation.World.Hero.Level;

            // Inimigos que já existiam antes do Bind também ganham boneco.
            EnemyBuffer enemies = simulation.World.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ShowEnemy(enemies[i].Id, enemies[i].Kind, enemies[i].IsBoss);
            }

            OnStageChanged(simulation.World.Stage.Number);
        }

        /// <summary>Para de escutar a simulação e devolve todos os bonecos aos pools.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            GameEvents events = _simulation.Events;
            events.EnemySpawned -= OnEnemySpawned;
            events.EnemyDied -= OnEnemyDied;
            events.EnemyDespawned -= OnEnemyDespawned;
            events.EnemyHit -= OnEnemyHit;
            events.HeroHit -= OnHeroHit;
            events.HeroAttacked -= OnHeroAttacked;
            events.ProjectileFired -= OnProjectileFired;
            events.ProjectileEnded -= OnProjectileEnded;
            events.ProjectileRedirected -= OnProjectileRedirected;
            events.StageChanged -= OnStageChanged;
            events.WorldRecentered -= OnWorldRecentered;
            events.SkillCast -= OnSkillCast;
            events.HeroDefeated -= OnHeroDefeated;
            events.EnemyShotFired -= OnEnemyShotFired;
            events.EnemyShotEnded -= OnEnemyShotEnded;
            events.HeroLevelChanged -= OnHeroLevelChanged;

            foreach (EnemyView view in _activeEnemies.Values)
            {
                _enemyPool.Release(view);
            }

            foreach (ArrowView arrow in _activeArrows.Values)
            {
                _arrowPool.Release(arrow);
            }

            foreach (ShotView shot in _activeShots.Values)
            {
                _arrowPool.Release(shot.Arrow);
            }

            for (int i = 0; i < _dyingEnemies.Count; i++)
            {
                _enemyPool.Release(_dyingEnemies[i]);
            }

            _activeEnemies.Clear();
            _activeArrows.Clear();
            _activeShots.Clear();
            _dyingEnemies.Clear();
            _simulation = null;
        }

        /// <summary>
        /// Posiciona todos os bonecos e flechas. Chamado uma vez por frame, depois dos ticks.
        /// </summary>
        /// <param name="alpha">Fração até o próximo tick (ver <see cref="FixedTickRunner.Alpha"/>).</param>
        public void Render(float alpha)
        {
            if (_simulation == null)
            {
                return;
            }

            GameWorld world = _simulation.World;
            HeroState hero = world.Hero;
            _heroView.SetPosition(VectorConversions.Interpolate(hero.PreviousPosition, hero.Position, alpha));

            EnemyBuffer enemies = world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (_activeEnemies.TryGetValue(enemy.Id, out EnemyView view))
                {
                    view.SetPosition(VectorConversions.Interpolate(enemy.PreviousPosition, enemy.Position, alpha));
                    view.SetHealth(enemy.Stats.MaxHealth > 0f ? enemy.Health / enemy.Stats.MaxHealth : 0f);
                    view.SetStatusTint(StatusTint(enemy.IsBurning, enemy.IsSlowed));
                }
            }

            _heroView.SetStatusTint(world.Skills.IsFocusActive ? _focusTint : Color.white);

            RenderArrows(world.Projectiles, alpha);
            RenderEnemyShots(world.EnemyShots, alpha);
        }

        private void Awake()
        {
            // Delegate criado uma vez: passar um método direto a cada morte criaria um objeto novo.
            _onEnemyDeathFinished = OnEnemyDeathFinished;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        // A flecha do Core voa reto, dos pés do herói até o monstro. Na tela ela sai da ponta do arco,
        // chega no meio do corpo do monstro e faz um arco leve:
        // posição = lerp(saída, chegada, t) + cima × altura × 4t(1 − t), com t = progresso do Core.
        private void RenderArrows(ProjectileBuffer projectiles, float alpha)
        {
            Vector2 launchOffset = _heroView.ArrowLaunchOffset;
            for (int i = 0; i < projectiles.Count; i++)
            {
                ref ProjectileState projectile = ref projectiles[i];
                if (!_activeArrows.TryGetValue(projectile.Id, out ArrowView arrow))
                {
                    continue;
                }

                float hitHeight = _activeEnemies.TryGetValue(projectile.TargetEnemyId, out EnemyView target) ? target.HitHeight : launchOffset.y;
                // Flecha que atravessou ou quicou sai do corpo do monstro, não da mão do herói.
                Vector3 startOffset = projectile.IsRedirected ? new Vector3(0f, hitHeight, 0f) : new Vector3(launchOffset.x, launchOffset.y, 0f);
                Vector3 start = VectorConversions.ToWorld(projectile.StartPosition) + startOffset;
                Vector3 end = VectorConversions.ToWorld(projectile.TargetPosition) + new Vector3(0f, hitHeight, 0f);
                Vector3 current = VectorConversions.Interpolate(projectile.PreviousPosition, projectile.Position, alpha);

                float t = FlightProgress(projectile.StartPosition, projectile.TargetPosition, current);
                ArcPose(start, end, t, out Vector3 position, out float angle);
                arrow.SetPose(position, angle);
            }
        }

        // Projéteis dos monstros atiradores: mesmo arco das flechas, da altura do corpo do monstro (guardada
        // no arremesso) até o peito do herói.
        private void RenderEnemyShots(FixedBuffer<EnemyShotState> shots, float alpha)
        {
            Vector2 chest = _heroView.ArrowLaunchOffset;
            for (int i = 0; i < shots.Count; i++)
            {
                ref EnemyShotState shot = ref shots[i];
                if (!_activeShots.TryGetValue(shot.Id, out ShotView view))
                {
                    continue;
                }

                Vector3 start = VectorConversions.ToWorld(shot.StartPosition) + new Vector3(0f, view.StartHeight, 0f);
                Vector3 end = VectorConversions.ToWorld(shot.TargetPosition) + new Vector3(0f, chest.y, 0f);
                Vector3 current = VectorConversions.Interpolate(shot.PreviousPosition, shot.Position, alpha);
                float t = FlightProgress(shot.StartPosition, shot.TargetPosition, current);
                ArcPose(start, end, t, out Vector3 position, out float angle);
                view.Arrow.SetPose(position, angle);
            }
        }

        // Progresso do voo (0 a 1) pela distância já percorrida no Core, que voa em linha reta.
        private static float FlightProgress(System.Numerics.Vector2 startPosition, System.Numerics.Vector2 targetPosition, Vector3 current)
        {
            float total = Vector2.Distance(ToVector2(startPosition), ToVector2(targetPosition));
            float travelled = Vector2.Distance(ToVector2(startPosition), new Vector2(current.x, current.y));
            return total > 0f ? Mathf.Clamp01(travelled / total) : 1f;
        }

        // Ponto e inclinação do arco leve entre a saída e a chegada:
        // posição = lerp(saída, chegada, t) + cima × altura × 4t(1 − t).
        private void ArcPose(Vector3 start, Vector3 end, float t, out Vector3 position, out float angleDegrees)
        {
            Vector3 chord = end - start;
            float arcHeight = chord.magnitude * _arrowArcFactor;
            position = start + chord * t + Vector3.up * (arcHeight * ParabolaPeak * t * (1f - t));

            // Inclinação = derivada da trajetória: corda + cima × altura × 4 × (1 − 2t).
            float slopeY = chord.y + arcHeight * ParabolaPeak * (1f - 2f * t);
            angleDegrees = Mathf.Atan2(slopeY, chord.x) * Mathf.Rad2Deg;
        }

        private void OnEnemyShotFired(EnemyShotFiredEvent data)
        {
            float startHeight = _heroView.ArrowLaunchOffset.y;
            if (_activeEnemies.TryGetValue(data.EnemyId, out EnemyView enemy))
            {
                enemy.PlayAttack();
                startHeight = enemy.HitHeight;
            }

            ArrowView arrow = _arrowPool.Get();
            arrow.BindHostile(data.ShotId);
            _activeShots[data.ShotId] = new ShotView(arrow, startHeight);
        }

        private void OnEnemyShotEnded(EnemyShotEndedEvent data)
        {
            if (_activeShots.Remove(data.ShotId, out ShotView view))
            {
                _arrowPool.Release(view.Arrow);
            }
        }

        // Desenho de um projétil de monstro e a altura de onde ele saiu (o monstro pode morrer no meio do voo).
        private readonly struct ShotView
        {
            public ShotView(ArrowView arrow, float startHeight)
            {
                Arrow = arrow;
                StartHeight = startHeight;
            }

            public ArrowView Arrow { get; }

            public float StartHeight { get; }
        }

        private static Vector2 ToVector2(System.Numerics.Vector2 value)
        {
            return new Vector2(value.X, value.Y);
        }

        private void OnEnemySpawned(EnemySpawnedEvent data) => ShowEnemy(data.EnemyId, data.Kind, data.IsBoss);

        private void OnEnemyDied(EnemyDiedEvent data)
        {
            if (_activeEnemies.Remove(data.EnemyId, out EnemyView view))
            {
                _dyingEnemies.Add(view);
                if (_effects != null)
                {
                    _effects.PlayEnemyDeath(BodyCenter(view));
                }

                view.PlayDeath(_onEnemyDeathFinished);
            }
        }

        private void OnEnemyDeathFinished(EnemyView view)
        {
            _dyingEnemies.Remove(view);
            _enemyPool.Release(view);
        }

        private void OnEnemyDespawned(EnemyDespawnedEvent data)
        {
            if (_activeEnemies.Remove(data.EnemyId, out EnemyView view))
            {
                _enemyPool.Release(view);
            }
        }

        private void OnEnemyHit(EnemyHitEvent data)
        {
            if (_activeEnemies.TryGetValue(data.EnemyId, out EnemyView view))
            {
                // Pulso da queimadura: só uma faísca de fogo, sem o tranco e o clarão de um golpe.
                if (data.IsBurn)
                {
                    PlaySkillEffect(SkillEffectPlayer.Kind.BurnSpark, BodyCenter(view));
                    return;
                }

                view.PlayHit();
                if (_effects != null)
                {
                    _effects.PlayEnemyHit(BodyCenter(view), data.IsCritical);
                }
            }
        }

        private void OnHeroAttacked(HeroAttackedEvent data) => _heroView.PlayAttack();

        private void OnHeroDefeated() => _heroView.PlayRespawn();

        // Subiu de nível: brilhos dourados no herói. Só níveis acima do último visto (Renascer volta ao 1
        // e carregar o save não contam).
        private void OnHeroLevelChanged(int level)
        {
            bool levelUp = level > _shownLevel;
            _shownLevel = level;
            if (levelUp && _effects != null)
            {
                Vector2 chest = _heroView.ArrowLaunchOffset;
                _effects.PlayLevelUp(_heroView.Position, _heroView.Position + new Vector3(0f, chest.y, 0f));
            }
        }

        private void OnHeroHit(HeroHitEvent data)
        {
            _heroView.PlayHit();
            if (_effects != null)
            {
                Vector2 chest = _heroView.ArrowLaunchOffset;
                _effects.PlayHeroHit(_heroView.Position + new Vector3(0f, chest.y, 0f));
            }

            // Projétil que chegou: o golpe do atirador já tocou no arremesso.
            if (!data.IsRanged && _activeEnemies.TryGetValue(data.AttackerId, out EnemyView view))
            {
                view.PlayAttack();
            }
        }

        private void OnProjectileFired(ProjectileFiredEvent data)
        {
            ArrowView arrow = _arrowPool.Get();
            arrow.Bind(data.ProjectileId, data.Effect);
            _activeArrows[data.ProjectileId] = arrow;
        }

        private void OnProjectileEnded(ProjectileEndedEvent data)
        {
            if (_activeArrows.Remove(data.ProjectileId, out ArrowView arrow))
            {
                // Flecha de fogo ou gelo que acertou: explosão onde ela chegou.
                if (data.HitTarget && arrow.Effect != ArrowEffect.None)
                {
                    var kind = arrow.Effect == ArrowEffect.Fire
                        ? SkillEffectPlayer.Kind.FireExplosion
                        : SkillEffectPlayer.Kind.FrostExplosion;
                    PlaySkillEffect(kind, arrow.transform.position);
                }

                _arrowPool.Release(arrow);
            }
        }

        // Atravessou ou quicou: a flecha de fogo ou gelo explode aqui (o efeito ficou neste acerto) e segue comum.
        private void OnProjectileRedirected(ProjectileRedirectedEvent data)
        {
            if (!_activeArrows.TryGetValue(data.ProjectileId, out ArrowView arrow) || arrow.Effect == ArrowEffect.None)
            {
                return;
            }

            var kind = arrow.Effect == ArrowEffect.Fire
                ? SkillEffectPlayer.Kind.FireExplosion
                : SkillEffectPlayer.Kind.FrostExplosion;
            PlaySkillEffect(kind, arrow.transform.position);
            arrow.ClearEffect();
        }

        private void OnSkillCast(SkillCastEvent data)
        {
            switch (data.Skill)
            {
                case SkillId.ArrowRain:
                    PlayArrowRain(data.X, data.Y);
                    break;
                case SkillId.HunterFocus:
                    Vector2 chest = _heroView.ArrowLaunchOffset;
                    PlaySkillEffect(SkillEffectPlayer.Kind.HolyBurst, _heroView.Position + new Vector3(0f, chest.y, 0f));
                    break;
            }

            // Fogo e gelo explodem na chegada da flecha (OnProjectileEnded).
        }

        // Faíscas caindo uma após a outra, espalhadas pelo raio da chuva com a sequência da razão
        // áurea (bem distribuídas e sem sorteio).
        private void PlayArrowRain(float x, float y)
        {
            float radius = _simulation.Config.Skills.ArrowRainRadius;
            for (int i = 0; i < RainDrops; i++)
            {
                float spread = Mathf.Repeat(i * GoldenRatioFraction, 1f) * 2f - 1f;
                var position = new Vector3(x + spread * radius, y + RainSparkHeight, 0f);
                PlaySkillEffect(SkillEffectPlayer.Kind.HitSpark, position, i * RainDropInterval);
            }
        }

        private void PlaySkillEffect(SkillEffectPlayer.Kind kind, Vector3 position, float delay = 0f)
        {
            if (_skillEffects != null)
            {
                _skillEffects.Play(kind, position, delay);
            }
        }

        // Queimando e lento ao mesmo tempo: as duas cores multiplicadas.
        private Color StatusTint(bool burning, bool slowed)
        {
            Color tint = Color.white;
            if (burning)
            {
                tint *= _burningTint;
            }

            if (slowed)
            {
                tint *= _slowedTint;
            }

            return tint;
        }

        private void OnStageChanged(int stage)
        {
            if (_background == null)
            {
                return;
            }

            int biome = BiomeFormula.BiomeForStage(stage, _simulation.Config.Stage.StagesPerBiome, _background.BiomeCount);
            _background.SetBiome(biome);
            if (_ambient != null)
            {
                _ambient.SetBiome(biome);
            }
        }

        // Os bonecos vivos e as flechas são reposicionados pelo Render a partir do Core; só a câmera,
        // o cenário e os monstros morrendo (que o Core já esqueceu) precisam acompanhar o deslocamento.
        private void OnWorldRecentered(float shiftX)
        {
            var offset = new Vector3(shiftX, 0f, 0f);
            for (int i = 0; i < _dyingEnemies.Count; i++)
            {
                _dyingEnemies[i].Translate(offset);
            }

            _heroView.Translate(offset);
            foreach (ArrowView arrow in _activeArrows.Values)
            {
                arrow.RestartTrail();
            }

            foreach (ShotView shot in _activeShots.Values)
            {
                shot.Arrow.RestartTrail();
            }

            if (_effects != null)
            {
                _effects.ShiftWorld(offset);
            }

            if (_skillEffects != null)
            {
                _skillEffects.ShiftWorld(offset);
            }

            if (_ambient != null)
            {
                _ambient.ShiftWorld(offset);
            }

            if (_camera != null)
            {
                _camera.ShiftWorld(shiftX);
            }
        }

        // Meio do corpo do monstro (onde a flecha chega), para as faíscas saírem dali.
        private static Vector3 BodyCenter(EnemyView view)
        {
            return view.Position + new Vector3(0f, view.HitHeight, 0f);
        }

        private void ShowEnemy(int enemyId, int kind, bool isBoss)
        {
            EnemyView view = _enemyPool.Get();
            view.Bind(enemyId, kind, isBoss);
            _activeEnemies[enemyId] = view;
        }
    }
}
