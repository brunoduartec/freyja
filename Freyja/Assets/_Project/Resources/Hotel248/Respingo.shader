// Água solta da abertura (248): pingos quadrados e anéis de espuma, em pixels como o resto do jogo.
Shader "Freyja/Respingo"
{
    Properties
    {
        _Light ("Luz da cena", Color) = (1, 1, 1, 1)
        _Ring ("Anel (1) ou pingo (0)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Light;
            float _Ring;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 tint : COLOR;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                o.tint = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // O azul da cor do anel guarda a semente; o verde, a idade.
                if (_Ring < .5) return fixed4(i.tint.rgb * _Light.rgb, i.tint.a);
                float2 p = (floor(i.uv * 14) + .5) / 14;
                float away = length(p), angle = atan2(p.y, p.x);
                float rough = .10 * sin(angle * 3 + i.tint.b * 40) + .07 * sin(angle * 7 - i.tint.b * 90);
                float width = lerp(.34, .10, i.tint.g);
                float ring = step(abs(away - .78 + rough), width) * step(away, 1);
                ring *= step(.25 + .5 * i.tint.g, frac(sin(dot(p, float2(12.9898, 78.233)) + i.tint.b * 17) * 43758.5) + .35);
                clip(ring - .5);
                return fixed4(_Light.rgb * float3(.80, .91, .97), i.tint.a);
            }
            ENDCG
        }
    }
}
