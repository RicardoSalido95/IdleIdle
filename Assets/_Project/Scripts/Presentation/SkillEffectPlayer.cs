using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Toca os efeitos das habilidades no mundo: explosões de fogo e gelo, brilho do Foco do caçador,
    /// faíscas da Chuva de flechas e da queimadura. Cada efeito é uma animação quadro a quadro
    /// (<see cref="FrameClip"/>) num sprite de um pool fixo. Só desenha; quem decide quando é o
    /// <see cref="WorldPresenter"/>, a partir dos eventos do Core.
    /// </summary>
    /// <remarks>
    /// Pool fixo criado no Awake e reaproveitado: nenhum objeto é criado durante o jogo. Se todos os
    /// sprites estiverem ocupados, o efeito mais antigo é cortado (melhor do que alocar em luta cheia).
    /// Os efeitos podem nascer com atraso (as flechas da chuva caem uma após a outra).
    /// </remarks>
    public sealed class SkillEffectPlayer : MonoBehaviour
    {
        /// <summary>Efeitos que este tocador sabe tocar.</summary>
        public enum Kind
        {
            /// <summary>Explosão laranja (chegada da Flecha de fogo).</summary>
            FireExplosion = 0,

            /// <summary>Explosão azul (chegada da Flecha de gelo).</summary>
            FrostExplosion = 1,

            /// <summary>Círculo dourado no herói (Foco do caçador).</summary>
            HolyBurst = 2,

            /// <summary>Faísca branca (cada flecha da Chuva de flechas).</summary>
            HitSpark = 3,

            /// <summary>Faísca pequena de fogo (cada pulso da queimadura).</summary>
            BurnSpark = 4,
        }

        private const int KindCount = 5;

        private struct Item
        {
            public SpriteRenderer Renderer;
            public Transform Transform;
            public int Clip;
            public float Age;
            public bool Active;
        }

        [SerializeField, Tooltip("Animações na ordem do enum Kind: fogo, gelo, dourado, faísca, faísca de fogo.")]
        private FrameClip[] _clips = new FrameClip[KindCount];

        [SerializeField, Tooltip("Tamanho de cada efeito no mundo, em unidades (na ordem do enum Kind).")]
        private float[] _sizes = { 3f, 3f, 2.6f, 0.9f, 0.7f };

        [SerializeField, Min(1), Tooltip("Quantos efeitos podem estar na tela ao mesmo tempo.")]
        private int _poolSize = 24;

        [SerializeField, Tooltip("Ordem de desenho: acima dos bonecos.")]
        private int _sortingOrder = 50;

        [SerializeField, Range(0f, 1f), Tooltip("Parte final da animação em que o efeito vai ficando transparente.")]
        private float _fadeOutFraction = 0.35f;

        private Item[] _items;
        private int _nextSlot;

        /// <summary>Se há animação configurada para o efeito.</summary>
        public bool CanPlay(Kind kind)
        {
            int index = (int)kind;
            return _clips != null && index < _clips.Length && _clips[index].HasFrames;
        }

        /// <summary>
        /// Toca o efeito com o centro em <paramref name="position"/>.
        /// </summary>
        /// <param name="kind">Qual efeito.</param>
        /// <param name="position">Centro do efeito no mundo.</param>
        /// <param name="delay">Segundos até aparecer (0 = já).</param>
        public void Play(Kind kind, Vector3 position, float delay = 0f)
        {
            if (!CanPlay(kind) || _items == null)
            {
                return;
            }

            int clip = (int)kind;
            ref Item item = ref _items[TakeSlot()];
            item.Clip = clip;
            item.Age = -Mathf.Max(0f, delay); // idade negativa = esperando para aparecer
            item.Active = true;
            item.Transform.position = position;
            float size = clip < _sizes.Length ? _sizes[clip] : 1f;
            Sprite first = _clips[clip].Frames[0];
            float scale = first.bounds.size.x > 0f ? size / first.bounds.size.x : 1f;
            item.Transform.localScale = new Vector3(scale, scale, 1f);
            item.Renderer.sprite = first;
            item.Renderer.color = Color.white; // o efeito anterior deste sprite pode ter terminado transparente
            item.Renderer.enabled = delay <= 0f;
        }

        /// <summary>Move todos os efeitos no ar quando o mundo é recentralizado.</summary>
        public void ShiftWorld(Vector3 offset)
        {
            if (_items == null)
            {
                return;
            }

            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i].Active)
                {
                    _items[i].Transform.position += offset;
                }
            }
        }

        private void Awake()
        {
            _items = new Item[_poolSize];
            for (int i = 0; i < _poolSize; i++)
            {
                var go = new GameObject("Effect " + i);
                go.transform.SetParent(transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = _sortingOrder;
                renderer.enabled = false;
                _items[i] = new Item { Renderer = renderer, Transform = go.transform };
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _items.Length; i++)
            {
                ref Item item = ref _items[i];
                if (!item.Active)
                {
                    continue;
                }

                item.Age += deltaTime;
                if (item.Age < 0f)
                {
                    continue;
                }

                FrameClip clip = _clips[item.Clip];
                if (item.Age >= clip.Duration)
                {
                    item.Active = false;
                    item.Renderer.enabled = false;
                    continue;
                }

                item.Renderer.enabled = true;
                item.Renderer.sprite = clip.FrameAt(item.Age, false);
                // Só escreve a cor no trecho final: trocar a cor do SpriteRenderer refaz a malha.
                float alpha = FadeAlpha(item.Age / clip.Duration);
                if (alpha < 1f)
                {
                    item.Renderer.color = new Color(1f, 1f, 1f, alpha);
                }
            }
        }

        // Opaco até o começo do trecho final; ali cai em linha reta até zero:
        // alfa = 1 − (progresso − início) / fração, com início = 1 − fração.
        private float FadeAlpha(float progress)
        {
            if (_fadeOutFraction <= 0f)
            {
                return 1f;
            }

            float start = 1f - _fadeOutFraction;
            return progress <= start ? 1f : Mathf.Clamp01(1f - (progress - start) / _fadeOutFraction);
        }

        // Próximo espaço livre; com o pool cheio, reaproveita em rodízio (corta o mais antigo).
        private int TakeSlot()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                int index = (_nextSlot + i) % _items.Length;
                if (!_items[index].Active)
                {
                    _nextSlot = (index + 1) % _items.Length;
                    return index;
                }
            }

            int oldest = _nextSlot;
            _nextSlot = (_nextSlot + 1) % _items.Length;
            return oldest;
        }
    }
}
