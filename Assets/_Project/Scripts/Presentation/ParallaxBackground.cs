using System;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Cenário infinito com paralaxe: duas camadas (fundo distante e chão) feitas de poucas cópias da
    /// mesma imagem, reposicionadas conforme a câmera anda. O fundo anda mais devagar que o chão, o
    /// que dá a sensação de profundidade. Troca de bioma (campo, montanhas, deserto) pela fase.
    /// Regra em <c>docs/regras/cenario.md</c>.
    /// </summary>
    /// <remarks>
    /// As imagens não foram desenhadas para emendar dos lados. Por isso as cópias se alternam normal e
    /// espelhada (A, A invertida, A, ...): a borda direita de uma é igual à borda esquerda da próxima e a
    /// emenda some. O padrão então se repete a cada duas larguras.
    /// Custo por frame: reposicionar poucas cópias (2 camadas × 4), sem alocação.
    /// </remarks>
    public sealed class ParallaxBackground : MonoBehaviour
    {
        /// <summary>Visual de um bioma.</summary>
        [Serializable]
        public struct BiomeLook
        {
            /// <summary>Camada distante (céu, montanhas). Pivô no centro.</summary>
            public Sprite Far;

            /// <summary>Camada do chão, onde os bonecos pisam. Pivô no centro.</summary>
            public Sprite Ground;

            /// <summary>Cor do céu acima da imagem (fundo da câmera).</summary>
            public Color Sky;

            /// <summary>Cor da terra abaixo da imagem.</summary>
            public Color Dirt;

            /// <summary>Linha onde ficam os pés, em fração da altura do chão, de cima para baixo.</summary>
            [Range(0f, 1f)]
            public float FeetLine;
        }

        // Cópias por camada: com a imagem mais larga que a tela, 4 cobrem a tela com folga em qualquer
        // ponto do ciclo (ver PlaceTiles).
        private const int MirroredPeriod = 2;
        private const float DirtExtraMargin = 2f;

        [SerializeField]
        private BiomeLook[] _biomes = Array.Empty<BiomeLook>();

        [SerializeField, Tooltip("Cópias da camada distante (4 recomendadas).")]
        private SpriteRenderer[] _farTiles = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("Cópias da camada do chão (4 recomendadas).")]
        private SpriteRenderer[] _groundTiles = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("Retângulo de cor sólida que preenche a terra abaixo do chão.")]
        private SpriteRenderer _dirtFill;

        [SerializeField, Tooltip("Câmera cujo fundo vira a cor do céu.")]
        private Camera _camera;

        [SerializeField, Range(0f, 1f), Tooltip("Velocidade da camada distante em relação ao chão (1 = junto).")]
        private float _farParallax = 0.35f;

        [SerializeField, Tooltip("Altura dos pés no mundo (o chão do Core é Y = 0).")]
        private float _feetWorldY;

        private BiomeLook _current;
        private float _farWidth;
        private float _groundWidth;
        private float _groundTop;
        private float _groundBottom;
        private float _farScroll;
        private float _groundScroll;
        private float _lastCameraX;
        private bool _hasLastCameraX;
        private int _biomeIndex = -1;

        /// <summary>Quantos biomas existem (o Core gira entre eles pela fase).</summary>
        public int BiomeCount => _biomes.Length;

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

            _biomeIndex = index;
            _current = _biomes[index];
            ApplySprites(_farTiles, _current.Far);
            ApplySprites(_groundTiles, _current.Ground);
            _farWidth = SpriteWidth(_current.Far);
            _groundWidth = SpriteWidth(_current.Ground);

            // O chão fica com a linha dos pés no Y dos pés; o fundo encosta em cima do chão.
            float groundHeight = SpriteHeight(_current.Ground);
            _groundTop = _feetWorldY + _current.FeetLine * groundHeight;
            _groundBottom = _groundTop - groundHeight;
            float farHeight = SpriteHeight(_current.Far);
            SetTilesY(_groundTiles, _groundTop - groundHeight * 0.5f);
            SetTilesY(_farTiles, _groundTop + farHeight * 0.5f);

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

            // Rolagem acumulada pelo quanto a câmera andou, mantida dentro de um ciclo (duas larguras):
            // fica sempre pequena, então não perde precisão mesmo com horas de corrida.
            float delta = _hasLastCameraX ? cameraX - _lastCameraX : 0f;
            _lastCameraX = cameraX;
            _hasLastCameraX = true;
            _farScroll = Mathf.Repeat(_farScroll + delta * _farParallax, _farWidth * MirroredPeriod);
            _groundScroll = Mathf.Repeat(_groundScroll + delta, _groundWidth * MirroredPeriod);

            PlaceTiles(_farTiles, cameraX, _farScroll, _farWidth);
            PlaceTiles(_groundTiles, cameraX, _groundScroll, _groundWidth);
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

        // As cópias ficam em base + k × largura, com base = câmera − rolagem (entre câmera − 2L e câmera).
        // k vai de −1 a n − 2: cobre de base − 1,5L até base + (n − 1,5)L, ou seja, a tela inteira
        // desde que a imagem seja mais larga que metade da tela. Cópias de k ímpar ficam espelhadas;
        // como a base só pula de 2 em 2 larguras, cada posição mantém o mesmo espelhamento.
        private static void PlaceTiles(SpriteRenderer[] tiles, float cameraX, float scroll, float width)
        {
            float baseX = cameraX - scroll;
            for (int i = 0; i < tiles.Length; i++)
            {
                int k = i - 1;
                Transform tile = tiles[i].transform;
                Vector3 position = tile.position;
                position.x = baseX + k * width;
                tile.position = position;
                tiles[i].flipX = (k & 1) != 0;
            }
        }

        private void PlaceDirt(float cameraX, float viewWidth, float viewBottom)
        {
            if (_dirtFill == null)
            {
                return;
            }

            // Retângulo de 1×1 unidade esticado do pé do chão até abaixo da tela.
            float height = Mathf.Max(0f, _groundBottom - viewBottom) + DirtExtraMargin;
            Transform dirt = _dirtFill.transform;
            dirt.position = new Vector3(cameraX, _groundBottom - height * 0.5f + DirtExtraMargin * 0.5f, dirt.position.z);
            dirt.localScale = new Vector3(viewWidth + DirtExtraMargin, height, 1f);
        }

        private static void ApplySprites(SpriteRenderer[] tiles, Sprite sprite)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].sprite = sprite;
            }
        }

        private static void SetTilesY(SpriteRenderer[] tiles, float y)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                Transform tile = tiles[i].transform;
                Vector3 position = tile.position;
                position.y = y;
                tile.position = position;
            }
        }

        private static float SpriteWidth(Sprite sprite)
        {
            return sprite != null ? sprite.bounds.size.x : 1f;
        }

        private static float SpriteHeight(Sprite sprite)
        {
            return sprite != null ? sprite.bounds.size.y : 1f;
        }
    }
}
