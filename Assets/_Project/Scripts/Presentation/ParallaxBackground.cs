using System;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Cenário infinito com paralaxe em várias camadas (céu, montanhas, árvores, chão...). Cada camada
    /// é feita de poucas cópias da mesma imagem, reposicionadas conforme a câmera anda; as do fundo andam
    /// mais devagar que o chão, o que dá a sensação de profundidade. Troca de bioma pela fase.
    /// Regra em <c>docs/regras/cenario.md</c>.
    /// </summary>
    /// <remarks>
    /// Imagens que não emendam dos lados usam <see cref="BiomeLook.Mirror"/>: as cópias se alternam
    /// normal e espelhada (A, A invertida, A, ...), a borda direita de uma fica igual à esquerda da
    /// próxima e a emenda some; o padrão então se repete a cada duas larguras.
    /// Custo por frame: reposicionar poucas cópias (até 7 camadas × 4), sem alocação.
    /// </remarks>
    public sealed class ParallaxBackground : MonoBehaviour
    {
        /// <summary>Uma camada do cenário.</summary>
        [Serializable]
        public struct BackgroundLayer
        {
            /// <summary>Imagem da camada. Pivô no meio da borda de cima.</summary>
            public Sprite Sprite;

            /// <summary>Velocidade em relação ao chão: 0 = parada com a câmera (céu), 1 = junto com o chão.</summary>
            [Range(0f, 1f)]
            public float Parallax;

            /// <summary>Onde fica a borda de cima da camada, em fração da altura da imagem inteira (de cima).</summary>
            [Range(0f, 1f)]
            public float Top;
        }

        /// <summary>Visual de um bioma.</summary>
        [Serializable]
        public struct BiomeLook
        {
            /// <summary>Camadas do fundo para a frente. A última costuma ser o chão.</summary>
            public BackgroundLayer[] Layers;

            /// <summary>Altura da imagem inteira (todas as camadas juntas), em unidades do mundo.</summary>
            public float Height;

            /// <summary>Linha onde ficam os pés, em fração da altura da imagem inteira, de cima para baixo.</summary>
            [Range(0f, 1f)]
            public float FeetLine;

            /// <summary>Se as cópias se alternam espelhadas (imagem que não emenda sozinha dos lados).</summary>
            public bool Mirror;

            /// <summary>Cor do céu acima da imagem (fundo da câmera).</summary>
            public Color Sky;

            /// <summary>Cor da terra abaixo da imagem.</summary>
            public Color Dirt;
        }

        private const float DirtExtraMargin = 2f;

        [SerializeField]
        private BiomeLook[] _biomes = Array.Empty<BiomeLook>();

        [SerializeField, Tooltip("Cópias de todas as camadas, em sequência: camada 0 (cópias 0..n−1), camada 1, ...")]
        private SpriteRenderer[] _tiles = Array.Empty<SpriteRenderer>();

        [SerializeField, Min(1), Tooltip("Cópias por camada (4 recomendadas).")]
        private int _tilesPerLayer = 4;

        [SerializeField, Tooltip("Retângulo de cor sólida que preenche a terra abaixo do chão.")]
        private SpriteRenderer _dirtFill;

        [SerializeField, Tooltip("Câmera cujo fundo vira a cor do céu.")]
        private Camera _camera;

        [SerializeField, Tooltip("Altura dos pés no mundo (o chão do Core é Y = 0).")]
        private float _feetWorldY;

        private BiomeLook _current;
        private float[] _scroll = Array.Empty<float>();
        private float[] _width = Array.Empty<float>();
        private int _activeLayers;
        private int _period = 1;
        private float _imageBottom;
        private float _lastCameraX;
        private bool _hasLastCameraX;
        private int _biomeIndex = -1;

        /// <summary>Quantos biomas existem (o Core gira entre eles pela fase).</summary>
        public int BiomeCount => _biomes.Length;

        /// <summary>Quantas camadas cabem (número de cópias ÷ cópias por camada).</summary>
        private int SlotCount => _tiles.Length / Mathf.Max(1, _tilesPerLayer);

        private void Awake()
        {
            _scroll = new float[SlotCount];
            _width = new float[SlotCount];
        }

        /// <summary>Troca o bioma. Índices fora da faixa usam o resto da divisão.</summary>
        public void SetBiome(int index)
        {
            if (_biomes.Length == 0)
            {
                return;
            }

            index = Mathf.Abs(index) % _biomes.Length;
            if (index == _biomeIndex)
            {
                return;
            }

            if (_scroll.Length != SlotCount)
            {
                Awake(); // chamado antes do Awake (ordem de inicialização)
            }

            _biomeIndex = index;
            _current = _biomes[index];
            _period = _current.Mirror ? 2 : 1;
            BackgroundLayer[] layers = _current.Layers ?? Array.Empty<BackgroundLayer>();
            _activeLayers = Mathf.Min(layers.Length, SlotCount);

            // Os pés ficam no Y dos pés; o resto da imagem se ajusta em volta.
            float imageTop = _feetWorldY + _current.FeetLine * _current.Height;
            _imageBottom = imageTop - _current.Height;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                bool used = slot < _activeLayers;
                Sprite sprite = used ? layers[slot].Sprite : null;
                float y = used ? imageTop - layers[slot].Top * _current.Height : 0f;
                _width[slot] = sprite != null ? sprite.bounds.size.x : 1f;
                _scroll[slot] = 0f;
                SetupSlot(slot, sprite, y);
            }

            if (_camera != null)
            {
                _camera.backgroundColor = _current.Sky;
            }

            if (_dirtFill != null)
            {
                _dirtFill.color = _current.Dirt;
            }
        }

        /// <summary>
        /// Reposiciona as camadas para a câmera atual. Chamado pela câmera depois de se mover.
        /// </summary>
        /// <param name="cameraX">X da câmera no mundo.</param>
        /// <param name="viewWidth">Largura visível, em unidades do mundo.</param>
        /// <param name="viewBottom">Y da borda de baixo da tela, no mundo.</param>
        public void Scroll(float cameraX, float viewWidth, float viewBottom)
        {
            if (_biomeIndex < 0)
            {
                return;
            }

            // Rolagem acumulada pelo quanto a câmera andou, mantida dentro de um ciclo (uma ou duas
            // larguras): fica sempre pequena, então não perde precisão mesmo com horas de corrida.
            float delta = _hasLastCameraX ? cameraX - _lastCameraX : 0f;
            _lastCameraX = cameraX;
            _hasLastCameraX = true;
            BackgroundLayer[] layers = _current.Layers;
            for (int slot = 0; slot < _activeLayers; slot++)
            {
                float cycle = _width[slot] * _period;
                _scroll[slot] = Mathf.Repeat(_scroll[slot] + delta * layers[slot].Parallax, cycle);
                PlaceTiles(slot, cameraX, _scroll[slot], _width[slot]);
            }

            PlaceDirt(cameraX, viewWidth, viewBottom);
        }

        /// <summary>
        /// O mundo foi deslocado em X (recentralização do Core): a câmera vai pular junto, e esse pulo
        /// não pode contar como rolagem.
        /// </summary>
        public void ShiftWorld(float shiftX)
        {
            _lastCameraX += shiftX;
        }

        private void SetupSlot(int slot, Sprite sprite, float y)
        {
            int first = slot * _tilesPerLayer;
            for (int i = 0; i < _tilesPerLayer; i++)
            {
                SpriteRenderer tile = _tiles[first + i];
                tile.sprite = sprite;
                tile.enabled = sprite != null;
                tile.flipX = false;
                Transform t = tile.transform;
                Vector3 position = t.position;
                position.y = y;
                t.position = position;
            }
        }

        // As cópias ficam em base + k × largura, com base = câmera − rolagem (entre câmera − ciclo e
        // câmera). k vai de −1 a n − 2: cobre de base − 1,5L até base + (n − 1,5)L, ou seja, a tela
        // inteira desde que a imagem seja mais larga que a tela. Espelhado: cópias de k ímpar invertidas;
        // como a base só pula de 2 em 2 larguras, cada posição mantém o mesmo espelhamento.
        private void PlaceTiles(int slot, float cameraX, float scroll, float width)
        {
            float baseX = cameraX - scroll;
            int first = slot * _tilesPerLayer;
            bool mirror = _period > 1;
            for (int i = 0; i < _tilesPerLayer; i++)
            {
                int k = i - 1;
                SpriteRenderer tile = _tiles[first + i];
                Transform t = tile.transform;
                Vector3 position = t.position;
                position.x = baseX + k * width;
                t.position = position;
                tile.flipX = mirror && (k & 1) != 0;
            }
        }

        private void PlaceDirt(float cameraX, float viewWidth, float viewBottom)
        {
            if (_dirtFill == null)
            {
                return;
            }

            // Retângulo de 1×1 unidade esticado da base da imagem até abaixo da tela.
            float height = Mathf.Max(0f, _imageBottom - viewBottom) + DirtExtraMargin;
            Transform dirt = _dirtFill.transform;
            dirt.position = new Vector3(cameraX, _imageBottom - height * 0.5f + DirtExtraMargin * 0.5f, dirt.position.z);
            dirt.localScale = new Vector3(viewWidth + DirtExtraMargin, height, 1f);
        }
    }
}
