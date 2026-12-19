// Shader dos bonecos (herói e monstros): dá volume de "3D" a uma imagem plana, sem modelo 3D.
// - Luz de borda no lado da luz e sombra na borda oposta (compara o alfa com o vizinho na direção da luz).
// - Escurece perto dos pés (contato com o chão) e clareia o alto.
// - Inclina o corpo com os pés parados (_Bend): cada vértice anda em X conforme a altura (cisalhamento).
// - Sombreado de giro (_Turn): ao girar em Y, o lado que se afasta escurece, vendendo a rotação.
// - Flash de golpe (_Flash): mistura com uma cor sólida.
// Pipeline embutido (Built-in), alfa pré-multiplicado como o shader padrão de sprite.
// Valores por boneco chegam por MaterialPropertyBlock (CharacterShading.cs). Ver docs/regras/arte.md.
Shader "IdleIdle/Character3D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _LightDir ("Light direction (xy, toward the light)", Vector) = (-0.55, 0.85, 0, 0)
        _RimColor ("Rim light color", Color) = (1, 0.93, 0.78, 1)
        _RimStrength ("Rim light strength", Range(0, 2)) = 0.55
        _EdgeShade ("Far edge shade", Range(0, 1)) = 0.35
        _GroundShade ("Shade near the feet", Range(0, 1)) = 0.28
        _TopLight ("Light on top", Range(0, 1)) = 0.08
        _TurnShade ("Turn shading", Range(0, 1)) = 0.45
        _FlashColor ("Flash color", Color) = (1, 1, 1, 1)
        [PerRendererData] _Bend ("Bend (x shift per unit of height)", Float) = 0
        [PerRendererData] _Turn ("Turn (sin of yaw)", Float) = 0
        [PerRendererData] _Flash ("Flash amount", Range(0, 1)) = 0
        [PerRendererData] _EdgeUV ("Edge width in UV (xy)", Vector) = (0.01, 0.01, 0, 0)
        [PerRendererData] _ShapeRect ("Shape rect in object space (minX, minY, width, height)", Vector) = (-0.5, 0, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        // Cull Off: girando em Y o boneco mostra o verso (espelhado) em vez de sumir.
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float height : TEXCOORD1; // 0 nos pés, 1 no topo
                float side : TEXCOORD2;   // -1 na borda esquerda, +1 na direita
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _LightDir;
            fixed4 _RimColor;
            float _RimStrength;
            float _EdgeShade;
            float _GroundShade;
            float _TopLight;
            float _TurnShade;
            fixed4 _FlashColor;
            float _Bend;
            float _Turn;
            float _Flash;
            float4 _EdgeUV;
            float4 _ShapeRect;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float width = max(_ShapeRect.z, 0.0001);
                float height = max(_ShapeRect.w, 0.0001);
                float heightAboveFeet = input.vertex.y - _ShapeRect.y;
                float side = ((input.vertex.x - _ShapeRect.x) / width) * 2.0 - 1.0;

                // Inclinação: desvio em X = _Bend × altura acima dos pés. Os pés não saem do lugar.
                input.vertex.x += _Bend * heightAboveFeet;

                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color * _Color;
                output.height = saturate(heightAboveFeet / height);
                output.side = side;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv) * input.color;

                // Borda: onde há desenho aqui mas não no vizinho na direção da luz, a borda encara a luz.
                float2 lightDir = normalize(_LightDir.xy + float2(0.0001, 0.0));
                float2 offset = lightDir * _EdgeUV.xy;
                float alphaTowardLight = tex2D(_MainTex, input.uv + offset).a;
                float alphaAwayFromLight = tex2D(_MainTex, input.uv - offset).a;
                float rim = saturate(color.a - alphaTowardLight);
                float farEdge = saturate(color.a - alphaAwayFromLight);

                float lowness = 1.0 - input.height;
                float3 rgb = color.rgb;
                rgb *= 1.0 - _GroundShade * lowness * lowness;
                rgb *= 1.0 + _TopLight * input.height;
                rgb *= 1.0 - _EdgeShade * farEdge;
                // Giro: com _Turn > 0 o lado direito se afasta e escurece (e o esquerdo com _Turn < 0).
                rgb *= 1.0 - _TurnShade * saturate(_Turn * input.side);
                rgb += _RimColor.rgb * _RimStrength * rim;
                rgb = lerp(rgb, _FlashColor.rgb, saturate(_Flash));

                return fixed4(rgb * color.a, color.a);
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
