Shader "Freyja/Fountain Water"
{
    Properties
    {
        _Water ("Water", Color) = (.15, .62, .66, .72)
        _Foam ("Foam", Color) = (.88, 1, .97, 1)
        _BowlSeconds ("Bowl fill (s)", Float) = 1.8
        _BasinSeconds ("Basin fill (s)", Float) = 9
        [HideInInspector] _FlowStart ("First sight (s)", Float) = -60
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Water, _Foam, _FreyjaWaterSun;
            float _FlowStart, _BowlSeconds, _BasinSeconds;

            struct WaterVertex
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float progress : TEXCOORD1;
                float aboveWater : TEXCOORD2;
            };

            // UV do FBX em metros nas bacias (centros U=0 e 3).
            // Nos tubos U=6..7 é a boca, 9..10 são as quedas. V segue a corrente.
            WaterVertex vert(appdata_base v)
            {
                WaterVertex o;
                float elapsed = max(0, _Time.y - _FlowStart);
                float overflow = elapsed - .18 - _BowlSeconds;
                float bowl = saturate((elapsed - .18) / max(.1, _BowlSeconds));
                float basin = saturate((overflow - .38) / max(.1, _BasinSeconds));
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                o.uv = v.texcoord.xy;
                o.aboveWater = 1;
                if (o.uv.x < 1.5)
                {
                    o.progress = basin;
                    world.y -= .292 * (1 - o.progress);
                }
                else if (o.uv.x < 5)
                {
                    o.progress = bowl;
                    world.y -= .092 * (1 - o.progress);
                }
                else
                {
                    bool jet = o.uv.x < 8;
                    o.progress = jet ? elapsed / .18 : overflow / .38;
                    float level = jet ? lerp(.802,.894,bowl) : lerp(.153,.445,basin);
                    o.aboveWater = world.y - unity_ObjectToWorld._m13 - level;
                    float sway = sin(15*o.uv.y - 10*_Time.y) * o.uv.y;
                    world.xz += (jet ? .004 : .009) * sway;
                }
                o.position = mul(UNITY_MATRIX_VP, world);
                return o;
            }

            fixed4 frag(WaterVertex i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.uv;
                float foam, alpha;
                if (p.x > 5)
                {
                    clip(min(i.progress - p.y, i.aboveWater));
                    // Filetes claros em movimento da bica até a superfície da água.
                    float angle = 6.283185 * p.x;
                    float phase = p.y * (p.x < 8 ? 7 : 16) - 13 * t;
                    float streak = sin(angle * 3 + .65 * sin(phase));
                    float sparkle = smoothstep(.52, .96, sin(phase + angle * 2));
                    foam = (p.x < 8 ? .5 : .33) + .22 * streak + .42 * sparkle;
                    alpha = .86 + .12 * sparkle;
                }
                else
                {
                    clip(i.progress - .001);
                    bool upper = p.x > 1.5;
                    p.x -= upper ? 3 : 0;
                    float2 q = abs(p);
                    float2 impact = upper ? p + float2(.146, .27)
                        : float2(max(q.x,q.y) - lerp(.615,.57,i.progress), min(q.x,q.y));
                    float d = length(impact);
                    float wave = sin(21*p.x + 2*t) * sin(25*p.y - 1.6*t);
                    float rings = sin(58*d - 9*t + 1.1*wave);
                    float ripple = smoothstep(.66, .99, rings) * (1 - smoothstep(.05,.46,d));
                    float bubbles = 1 - smoothstep(.024,.094,d + .017*wave);
                    foam = .095 + .08*wave + .31*ripple + .72*bubbles;
                    alpha = saturate(_Water.a + .32*foam);
                }
                float3 color = lerp(_Water.rgb, _Foam.rgb, saturate(foam));
                color *= lerp(float3(1,1,1), float3(.16,.24,.35), saturate(_FreyjaWaterSun.w));
                return float4(color, alpha);
            }
            ENDCG
        }
    }
}
