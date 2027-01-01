// Chão molhado: escurece o terreno, enche poças nas pedras e na terra e desenha os pingos.
// Cobre a tela inteira e usa a profundidade para achar o chão, então não briga com a malha do terreno.
// Só molha o que está rente ao relevo e fora das casas. Quem muda a água é WetGround.
Shader "Hidden/Freyja/WetGround"
{
    Properties
    {
        _Zenith ("Alto do céu", Color) = (.3, .45, .6, 1)
        _Horizon ("Horizonte", Color) = (.6, .7, .75, 1)
    }
    SubShader
    {
        // Depois de todo o chão e antes das marcas, do mar e do resto transparente.
        Tags { "Queue" = "AlphaTest+90" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One SrcAlpha // reflexo somado ao chão escurecido
            ZWrite Off
            ZTest Always
            Cull Off

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            // Pontos por metro: a mesma densidade das pedras do largo (128 em 3 m).
            #define GRAIN 42.667

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D_float _Heights;
            sampler2D _Splat0, _Splat1, _Roofs;
            float4 _Area;                 // canto do terreno (x, z) e 1/tamanho
            float4 _Relief;               // base, escala da altura, pontos por lado, nível do mar
            float4 _Dark0, _Dark1;        // quanto cada camada do terreno escurece
            float4 _Hold0, _Hold1;        // quanto cada camada segura poça
            float _Damp, _Puddles, _Drops;
            fixed4 _Zenith, _Horizon;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.pos = float4(vertex.xy, UNITY_NEAR_CLIP_VALUE, 1);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            // Ponto opaco mais próximo neste pixel, na câmera de perspectiva e na ortográfica.
            float3 Seen(float2 uv, out float depth)
            {
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv);
                depth = LinearEyeDepth(raw);
                #if defined(UNITY_REVERSED_Z)
                    raw = 1 - raw;
                #endif
                depth = lerp(depth, lerp(_ProjectionParams.y, _ProjectionParams.z, raw), unity_OrthoParams.w);
                float2 ndc = uv * 2 - 1;
                float2 scale = float2(unity_CameraProjection[0][0], unity_CameraProjection[1][1]);
                float2 wide = (ndc + float2(unity_CameraProjection[0][2], unity_CameraProjection[1][2])) / scale * depth;
                float2 straight = (ndc - float2(unity_CameraProjection[0][3], unity_CameraProjection[1][3])) / scale;
                return mul(UNITY_MATRIX_I_V, float4(lerp(wide, straight, unity_OrthoParams.w), -depth, 1)).xyz;
            }

            float Ground(float2 uv)
            {
                // O primeiro e o último ponto do relevo ficam no centro do texel da borda.
                uv = (uv * (_Relief.z - 1) + .5) / _Relief.z;
                return _Relief.x + _Relief.y * UnpackHeightmap(tex2Dlod(_Heights, float4(uv, 0, 0)));
            }

            float Hash(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031, .1030, .0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = p - cell;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            // Anel de um pingo por célula, cada um no seu tempo.
            float Ring(float2 p)
            {
                float2 cell = floor(p);
                float seed = Hash(cell);
                float t = frac(_Time.y * 1.7 + seed * 17);
                float d = length(p - cell - .5 - (float2(seed, Hash(cell + 7)) - .5) * .4);
                return saturate(1 - abs(d - t * .32) * 16) * (1 - t) * step(.35, seed);
            }

            fixed4 Frag(Varyings i) : SV_Target
            {
                float depth;
                float3 p = Seen(i.screen.xy / i.screen.w, depth);
                float2 uv = (p.xz - _Area.xy) * _Area.zw;
                clip(float4(uv, 1 - uv));
                clip(p.y - _Relief.w);

                // Rente ao relevo. De longe a malha do terreno é mais simples, e a folga cresce junto.
                float gap = abs(p.y - Ground(uv));
                float ground = 1 - smoothstep(.07, .12, gap - depth * .0015);
                ground *= 1 - tex2Dlod(_Roofs, float4(uv, 0, 0)).r;
                clip(ground - .01);

                float2 step1 = float2(.5, 0);
                float2 slope = float2(Ground(uv + step1.xy * _Area.zw) - Ground(uv - step1.xy * _Area.zw),
                                      Ground(uv + step1.yx * _Area.zw) - Ground(uv - step1.yx * _Area.zw));
                float level = 1 - smoothstep(.06, .2, length(slope)); // metros de subida por metro

                float4 splat0 = tex2Dlod(_Splat0, float4(uv, 0, 0)), splat1 = tex2Dlod(_Splat1, float4(uv, 0, 0));
                float dark = dot(splat0, _Dark0) + dot(splat1, _Dark1);
                float hold = (dot(splat0, _Hold0) + dot(splat1, _Hold1)) * level;

                // Água em degraus do tamanho dos pontos da textura do chão.
                float2 q = (floor(p.xz * GRAIN) + .5) / GRAIN;
                float bowl = Noise(q * .62 + 3.7) * .68 + Noise(q * 1.9) * .24 + Noise(q * 7.3) * .08;
                // A beira da poça recua conforme _Puddles desce: seca de fora para dentro.
                float fill = bowl - (1 - (.14 + .29 * _Puddles) * hold);
                float left = smoothstep(0, .06, _Puddles); // a última gota some sem degrau
                float puddle = smoothstep(0, .03, fill) * left;
                float halo = smoothstep(-.13, -.02, fill) * left;

                // Ao secar, o escuro se desfaz em manchas. Em volta da poça demora mais.
                float stain = Noise(q * .45 + 11.3) * .7 + Noise(q * 2.3) * .3;
                float damp = max(smoothstep(0, .35, _Damp * 1.5 - stain), halo);

                float3 eye = lerp(normalize(_WorldSpaceCameraPos - p), UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w);
                float grazing = pow(1 - saturate(eye.y), 2);
                float ring = max(Ring(p.xz * 3.1), Ring(p.xz * 4.3 + 5.1)) * _Drops;
                // Céu na poça: claro na beira de longe, com o vento quebrando o reflexo.
                float wind = Noise(float2(q.x * 2.3 + _Time.y * .35, q.y * 6.1 - _Time.y * .2));
                float3 sky = lerp(_Zenith.rgb, _Horizon.rgb, saturate(.3 + grazing + smoothstep(.35, .8, wind) * .8 - .2));
                // Raso na beira, o fundo ainda aparece; no meio, mais céu.
                float deep = smoothstep(0, .12, fill);
                float mirror = puddle * (.1 + .16 * deep + .6 * grazing) * ground;

                float keep = lerp(1, 1 - dark, damp);
                keep = lerp(keep, lerp(.36, .2, deep), puddle);
                keep = lerp(1, keep, ground);
                float3 shine = sky * (mirror + damp * ground * grazing * .05);
                shine += _Horizon.rgb * ring * ground * (.1 * damp + .4 * puddle);
                return fixed4(shine, keep);
            }
            ENDCG
        }
    }
}
