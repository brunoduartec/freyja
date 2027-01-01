// Cores dos vitrais sobre o que houver dentro da nave: piso, bancos, altar e gente. Desenhado como um volume:
// para cada pixel, volta do ponto visto até o plano de cada vidro e soma a cor encontrada ali.
// Quem preenche os vidros e o sol é StainedGlass.
Shader "Freyja/Igreja/Luz dos vitrais"
{
    Properties
    {
        _MainTex ("Cores desfocadas dos vitrais", 2D) = "black" {}
        _SunStrength ("Força do sol pelo vidro", Range(0, 2)) = .85
        _SkyStrength ("Força da claridade do céu", Range(0, 2)) = .16
        _Low ("Canto menor da nave", Vector) = (.2, -.2, .2, 0)
        _High ("Canto maior da nave", Vector) = (7, 3.8, 12.4, 0)
    }
    SubShader
    {
        // Sem junção de malhas: o espaço do objeto é o da igreja.
        Tags { "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Front // a câmera pode estar dentro do volume

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define PANES 8

            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _PaneCenter[PANES]; // centro
            float4 _PaneAxis[PANES];   // direita (x, z), 1/largura, 1/altura
            float4 _PaneAtlas[PANES];  // canto e tamanho na textura
            float _PaneCount, _SunStrength, _SkyStrength;
            float4 _SunDirection, _SunColor, _Low, _High;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.screen = ComputeScreenPos(o.pos);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                return o;
            }

            // Ponto opaco mais próximo neste pixel, no espaço da igreja.
            float3 Seen(v2f i)
            {
                float raw = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen));
                float depth = LinearEyeDepth(raw);
                #if defined(UNITY_REVERSED_Z)
                    raw = 1 - raw;
                #endif
                depth = lerp(depth, lerp(_ProjectionParams.y, _ProjectionParams.z, raw), unity_OrthoParams.w);
                float here = -mul(UNITY_MATRIX_V, float4(i.world, 1)).z;
                float3 along = i.world + UNITY_MATRIX_V[2].xyz * (here - depth); // ortográfica
                float3 through = _WorldSpaceCameraPos + (i.world - _WorldSpaceCameraPos) * (depth / max(here, .001));
                return mul(unity_WorldToObject, float4(lerp(through, along, unity_OrthoParams.w), 1)).xyz;
            }

            // Cor do vidro atravessado por quem sai de p na direção light.
            float3 Through(float3 p, float3 light, int pane, float blur)
            {
                float2 right = _PaneAxis[pane].xy;
                float3 outward = float3(right.y, 0, -right.x);
                float3 offset = _PaneCenter[pane].xyz - p;
                float facing = dot(light, outward);
                float3 hit = light * (dot(offset, outward) / max(facing, .001)) - offset;
                float2 uv = float2(dot(hit.xz, right), hit.y) * _PaneAxis[pane].zw + .5;
                float inside = step(.02, facing) * step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                float4 atlas = _PaneAtlas[pane];
                return tex2Dlod(_MainTex, float4(atlas.xy + saturate(uv) * atlas.zw, 0, blur)).rgb * inside;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 p = Seen(i);
                // A derivada vem antes do corte, para valer também nas bordas.
                float3 normal = normalize(cross(ddy(p), ddx(p)) + float3(0, 1e-7, 0));
                clip(min(min(p.x - _Low.x, _High.x - p.x), min(min(p.y - _Low.y, _High.y - p.y), min(p.z - _Low.z, _High.z - p.z))));
                float3 eye = mul((float3x3)unity_WorldToObject, UNITY_MATRIX_V[2].xyz);
                normal *= dot(normal, eye) < 0 ? -1 : 1;

                float3 sun = normalize(_SunDirection.xyz), direct = 0, sky = 0;
                for (int n = 0; n < PANES; n++)
                {
                    if (n >= _PaneCount) break;
                    direct += Through(p, sun, n, 0);
                    float3 slant = normalize(float3(_PaneAxis[n].y, 1.15, -_PaneAxis[n].x));
                    sky += Through(p, slant, n, 3) * saturate(dot(normal, slant) + .15);
                }
                direct *= _SunColor.rgb * saturate(dot(normal, sun) * 1.4 + .1);
                sky *= dot(_SunColor.rgb, .333);
                return float4(direct * _SunStrength + sky * _SkyStrength, 0);
            }
            ENDCG
        }
    }
}
