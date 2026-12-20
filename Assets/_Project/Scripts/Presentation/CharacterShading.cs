using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Passa para o shader <c>IdleIdle/Character3D</c> os valores de um boneco: inclinação do corpo,
    /// sombreado de giro, flash de golpe e o tamanho do desenho (para a inclinação partir dos pés).
    /// </summary>
    /// <remarks>
    /// Usa um <see cref="MaterialPropertyBlock"/> por boneco: todos dividem o mesmo material (sem
    /// criar cópias) e cada um tem os seus valores. Só envia ao renderer quando algo mudou.
    /// Se o material não for o shader dos bonecos, não faz nada (<see cref="IsSupported"/> falso),
    /// e o boneco continua funcionando com o sprite comum.
    /// </remarks>
    public sealed class CharacterShading
    {
        // IDs calculados uma vez: SetFloat com string faz busca por nome a cada chamada.
        private static readonly int BendId = Shader.PropertyToID("_Bend");
        private static readonly int TurnId = Shader.PropertyToID("_Turn");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int EdgeUvId = Shader.PropertyToID("_EdgeUV");
        private static readonly int ShapeRectId = Shader.PropertyToID("_ShapeRect");

        // Diferença mínima que vale reenviar ao renderer.
        private const float ChangeThreshold = 0.0005f;
        private const float MinSize = 0.0001f;

        private readonly SpriteRenderer _renderer;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Vector4 _shapeRect;
        private Vector4 _edgeUv;
        private float _bend;
        private float _turn;
        private float _flash;
        private bool _dirty = true;

        /// <summary>Cria o sombreado para o renderer informado (pode ser nulo).</summary>
        public CharacterShading(SpriteRenderer renderer)
        {
            _renderer = renderer;
            Material material = renderer != null ? renderer.sharedMaterial : null;
            IsSupported = material != null && material.HasProperty(BendId);
        }

        /// <summary>Se o material do boneco é o shader dos bonecos.</summary>
        public bool IsSupported { get; }

        /// <summary>Lê o tamanho do desenho atual. Chamar ao trocar de sprite ou de escala.</summary>
        /// <param name="edgeWorldWidth">Largura da luz de borda, em unidades do mundo.</param>
        /// <param name="worldScale">Escala do desenho no mundo (para converter a borda em UV).</param>
        public void RefreshShape(float edgeWorldWidth, float worldScale)
        {
            if (!IsSupported || _renderer.sprite == null)
            {
                return;
            }

            Bounds bounds = _renderer.sprite.bounds;
            _shapeRect = new Vector4(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);

            // Borda em UV = largura no mundo ÷ escala ÷ tamanho do desenho (em unidades locais) × parte da
            // textura que o desenho ocupa (1 numa imagem própria; menos numa folha com vários quadros).
            Sprite sprite = _renderer.sprite;
            Texture texture = sprite.texture;
            float uvSpanX = texture != null ? sprite.rect.width / texture.width : 1f;
            float uvSpanY = texture != null ? sprite.rect.height / texture.height : 1f;
            float localWidth = edgeWorldWidth / Mathf.Max(MinSize, worldScale);
            _edgeUv = new Vector4(
                localWidth / Mathf.Max(MinSize, bounds.size.x) * uvSpanX,
                localWidth / Mathf.Max(MinSize, bounds.size.y) * uvSpanY,
                0f,
                0f);
            _dirty = true;
            Apply(_bend, _turn, _flash);
        }

        /// <summary>Envia os valores do frame ao shader (só se mudaram).</summary>
        /// <param name="bend">Inclinação: desvio em X por unidade de altura (positivo = topo para a direita).</param>
        /// <param name="turn">Seno do giro em Y (−1 a 1).</param>
        /// <param name="flash">Força do flash de golpe (0 a 1).</param>
        public void Apply(float bend, float turn, float flash)
        {
            if (!IsSupported)
            {
                return;
            }

            bool changed = _dirty
                || Mathf.Abs(bend - _bend) > ChangeThreshold
                || Mathf.Abs(turn - _turn) > ChangeThreshold
                || Mathf.Abs(flash - _flash) > ChangeThreshold;
            if (!changed)
            {
                return;
            }

            _bend = bend;
            _turn = turn;
            _flash = flash;
            _dirty = false;

            // Lê o bloco atual antes de mexer: o SpriteRenderer guarda nele a textura do sprite.
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(ShapeRectId, _shapeRect);
            _block.SetVector(EdgeUvId, _edgeUv);
            _block.SetFloat(BendId, bend);
            _block.SetFloat(TurnId, turn);
            _block.SetFloat(FlashId, flash);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
