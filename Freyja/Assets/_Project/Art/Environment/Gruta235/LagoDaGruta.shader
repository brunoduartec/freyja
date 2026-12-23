// Spec 235: superfície do lago. Profundidade pelo mapa da margem, ondas em duas direções, círculos da cascata
// e reflexo planar (configuração alta) ou faixas de luz calculadas (configuração leve).
Shader "Freyja/Lago da Gruta"
{
    Properties
    {
        _Raso ("Raso", Color) = (.13, .62, .57, .30)
        _Meio ("Transição", Color) = (.05, .34, .42, .62)
        _Fundo ("Fundo", Color) = (.012, .085, .17, .93)
        _Onda ("Ondulação", Range(0, .06)) = .0045
        _Reflexo ("Força do reflexo", Range(0, 3)) = 1.5
    }
    SubShader
    {
        // Fila e tipo de opaco: assim a superfície entra na textura de normais e o contorno não risca o leito sobre o reflexo.
        Tags { "Queue"="Geometry-5" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Gruta.cginc"
            float4 _Raso, _Meio, _Fundo;
            float _Onda, _Reflexo, _GrutaReflexoLigado;
            sampler2D _GrutaReflexo;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                clip(_GrutaNivel.y - GrutaBayer(i.pos.xy));
                float2 p = floor(i.world.xz * 14) / 14;
                float t = _Time.y;
                float shore = max(0, GrutaMargem(i.world.xz)) * 5;
                float2 wave = float2(sin(p.y * 5.1 + t * .9 + sin(p.x * 1.7)), sin(p.x * 4.3 - t * .7 + sin(p.y * 2.1)));
                float2 fall = p - _GrutaQueda.xz;
                float r = length(fall);
                float ring = sin(r * 7.5 - t * 5.2) * exp(-r * .42);
                wave += fall / max(.2, r) * ring * 2.6;

                float4 c = lerp(_Raso, _Meio, smoothstep(.7, 2.2, shore + wave.x * .08));
                c = lerp(c, _Fundo, smoothstep(1.9, 4.0, shore + wave.y * .10));

                float3 local = 0, streaks = 0;
                float2 ahead = normalize(UNITY_MATRIX_V[2].xz + .00001) * -1;
                float slope = length(UNITY_MATRIX_V[2].xz) / max(.05, UNITY_MATRIX_V[2].y);
                for (int k = 0; k < (int)_GrutaQuantas; k++)
                {
                    float3 d = _GrutaPos[k].xyz - i.world;
                    float q = saturate(1 - length(d) / _GrutaPos[k].w);
                    local += _GrutaCor[k].rgb * q * q;
                    // Onde a câmera vê esta luz espelhada: deslocada na direção do observador pela altura dela.
                    float high = _GrutaPos[k].y - _GrutaAgua.x;
                    if (high < .25) continue;
                    float2 s = p - (_GrutaPos[k].xz - ahead * high * slope);
                    float along = dot(s, ahead), across = dot(s, float2(ahead.y, -ahead.x)) + wave.x * .07;
                    float dash = step(.12, sin(along * 11 + wave.y * 1.4 + t * 1.6) + .35);
                    streaks += _GrutaCor[k].rgb * dash * exp(-across * across * 26) * exp(-along * along / (.35 + high * .30));
                }
                c.rgb *= .42 + local * 1.25 + _GrutaAmbiente2.rgb;

                float2 uv = i.screen.xy / i.screen.w + wave * float2(1, .55) * _Onda;
                float deep = smoothstep(.15, 2.2, shore);
                float3 mirror = _GrutaReflexoLigado > .5 ? tex2D(_GrutaReflexo, uv).rgb : 0;
                mirror += mirror * mirror * 1.4;      // os cristais refletidos continuam acesos
                float share = _GrutaReflexoLigado > .5 ? .45 : 1;
                c.rgb += (mirror * lerp(.30, .95, deep) + streaks * share * lerp(.35, 1, deep)) * _Reflexo;
                c.rgb += _GrutaCaustica.rgb * GrutaCaustica(p * .8 + 3) * lerp(.20, .010, deep);
                // Linha clara na margem e crista dos círculos da queda.
                float edge = step(shore, .11 + .05 * wave.x);
                float crest = step(.55, ring) * step(r, 3.6);
                c.rgb = lerp(c.rgb, float3(.32, .66, .66) * (.35 + local), saturate(edge * .55 + crest * .30));
                c.a = saturate(c.a + dot(mirror + streaks, .33) * .8 + edge * .25 + crest * .2);
                return c;
            }
            ENDCG
        }
    }
}
