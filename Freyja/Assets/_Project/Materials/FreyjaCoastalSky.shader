// Céu desenhado do Freyja: degradê em três cores, nuvens em camadas, sol, lua e estrelas. Sem texturas.
// As cores e a direção do sol vêm de CoastalDayNight.cs.
Shader "Freyja/Coastal Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.17, 0.46, 0.72, 1)
        _Middle ("Middle", Color) = (0.50, 0.76, 0.84, 1)
        _Horizon ("Horizon", Color) = (1, 0.78, 0.58, 1)
        _CloudLight ("Cloud Light", Color) = (1, 0.94, 0.82, 1)
        _CloudShade ("Cloud Shade", Color) = (0.62, 0.58, 0.76, 1)
        _SolarTint ("Solar Tint", Color) = (1, 0.84, 0.60, 1)
        _SolarDirection ("Solar Direction", Vector) = (0.8, 0.58, -0.1, 0)
        _CloudDrift ("Cloud Drift (turns)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define PUFFS 9
            #define DEG 0.0174533

            float4 _Zenith, _Middle, _Horizon, _CloudLight, _CloudShade, _SolarTint;
            float4 _SolarDirection;
            float _CloudDrift;

            struct SkyVertex
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            SkyVertex vert(float4 vertex : POSITION)
            {
                SkyVertex output;
                output.position = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }

            float Hash(float n) { return frac(sin(n * 91.345 + 3.17) * 4375.85); }

            float Hash2(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x * 7.13);
            }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(c), Hash2(c + float2(1, 0)), f.x),
                    lerp(Hash2(c + float2(0, 1)), Hash2(c + 1), f.x), f.y);
            }

            // Uma nuvem por célula, feita de círculos sobre uma base quase reta. Ângulos em graus.
            // Devolve (cobertura, luz 0..1). O círculo mais à frente dá o volume.
            float2 CloudLayer(float turns, float elevation, float count, float seed, float spin,
                float2 baseRange, float2 heightRange, float2 halfWidthRange, float presence, float2 light)
            {
                if (elevation < baseRange.x - 3 || elevation > baseRange.y + heightRange.y * 1.5) return 0;
                float track = (turns + _CloudDrift * spin) * count;
                float cell = floor(track);
                float degreesPerCell = 360.0 / count;
                float wobble = (Noise(float2(track * degreesPerCell * 0.9, elevation * 0.9) + seed * 7) - 0.5) * 0.22;
                float cover = 0, lit = 0, weight = 1e-5;

                for (int n = -1; n <= 1; n++)
                {
                    float id = fmod(cell + n + count, count) + seed * 37;
                    if (Hash(id + 0.31) > presence) continue;
                    float halfWidth = lerp(halfWidthRange.x, halfWidthRange.y, Hash(id + 0.47));
                    float height = lerp(heightRange.x, heightRange.y, Hash(id + 0.83));
                    float bottom = lerp(baseRange.x, baseRange.y, Hash(id + 0.19));
                    float center = 0.5 + (Hash(id + 0.71) - 0.5) * 0.5;
                    float2 p = float2((track - cell - n - center) * degreesPerCell, elevation - bottom);
                    if (abs(p.x) > halfWidth * 1.35) continue;

                    float peak = lerp(-0.4, 0.4, Hash(id + 0.57));
                    float best = -1;
                    for (int k = 0; k < PUFFS; k++)
                    {
                        float a = Hash(id * 3.1 + k * 1.37), b = Hash(id * 5.3 + k * 2.11);
                        // Seis círculos formam o corpo; três menores fazem as cristas.
                        bool crest = k >= 6;
                        float x = crest ? peak + lerp(-0.34, 0.34, (k - 6 + a) / 3.0) : lerp(-0.84, 0.84, (k + 0.15 + a * 0.7) / 6.0);
                        float swell = saturate(1 - pow(abs(x - peak) / (1 + abs(peak)), 1.6));
                        float radius = height * (crest ? lerp(0.20, 0.34, b) : lerp(0.20, 0.46, swell) * lerp(0.75, 1.2, b));
                        float2 c = float2(x * halfWidth, crest ? height * lerp(0.60, 0.86, a) * (0.5 + 0.5 * swell)
                            : height * swell * lerp(0.18, 0.42, a) + radius * 0.35);
                        float2 q = (p - c) / radius;
                        q.x *= 0.8;
                        float inside = 1 - length(q) + wobble;
                        best = max(best, inside);
                        // Mistura os volumes vizinhos para o limite entre eles não virar um corte.
                        float w = exp(7 * clamp(inside, -1.5, 1));
                        lit += w * (dot(q, light) * 0.30 + p.y / height * 0.55 + 0.20);
                        weight += w;
                    }
                    // Base achatada, com leve ondulação.
                    float flatBase = (p.y - wobble * 1.6) / (height * 0.10);
                    cover = max(cover, smoothstep(0, 0.07, best) * smoothstep(0, 0.6, flatBase));
                }
                return float2(cover, lit / weight + wobble * 0.8);
            }

            // Três tons com borda curta, na linguagem da água desenhada.
            float Tones(float lit)
            {
                return 0.5 * smoothstep(0.24, 0.31, lit) + 0.5 * smoothstep(0.54, 0.61, lit);
            }

            // Fiapos altos, esticados pelo vento.
            float Wisps(float3 direction)
            {
                if (direction.y < 0.2) return 0;
                float2 p = direction.xz / (direction.y + 0.12) * 1.6;
                float angle = _CloudDrift * 6.2831853;
                p = float2(p.x * cos(angle) - p.y * sin(angle), p.x * sin(angle) + p.y * cos(angle));
                p += (Noise(p * 1.7) - 0.5) * 0.7;
                float streak = Noise(float2(p.x * 1.3 + p.y * 0.6, p.y * 7.5 - p.x * 2.4)) * 0.62
                    + Noise(float2(p.x * 3.1, p.y * 17 - p.x * 5)) * 0.38;
                float patches = smoothstep(0.42, 0.72, Noise(p * 1.15 + 11.3));
                return smoothstep(0.52, 0.59, streak) * patches * smoothstep(0.2, 0.42, direction.y);
            }

            float Stars(float3 direction)
            {
                const float density = 46;
                float3 p = direction * density;
                float3 cell = floor(p);
                float seed = Hash2(cell.xy + cell.z * 17.3 + 80);
                if (seed < 0.86) return 0;
                float3 spot = cell + 0.3 + 0.4 * float3(Hash(seed * 31), Hash(seed * 57), Hash(seed * 83));
                float size = lerp(0.0011, 0.0026, pow(Hash(seed * 101), 4));
                float gap = length(direction - normalize(spot));
                float twinkle = 0.72 + 0.28 * sin(_Time.y * lerp(0.7, 2.1, Hash(seed * 13)) + seed * 400);
                return (1 - smoothstep(size * 0.6, size * 1.4, gap)) * twinkle * lerp(0.45, 1, Hash(seed * 71));
            }

            fixed4 frag(SkyVertex input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float elevation = asin(clamp(direction.y, -1.0, 1.0)) / DEG;
                float turns = atan2(direction.x, direction.z) / (2.0 * UNITY_PI) + 0.5;
                float3 sun = normalize(_SolarDirection.xyz);
                float solarVisibility = smoothstep(-0.06, 0.035, sun.y);
                float night = 1 - smoothstep(-0.22, 0.02, sun.y);
                float lowSun = solarVisibility * (1 - smoothstep(0.2, 0.65, sun.y));

                // Lado do sol mais quente; lado oposto puxado para a cor das sombras das nuvens.
                float2 flatDirection = direction.xz / max(length(direction.xz), 1e-4);
                float2 flatSun = sun.xz / max(length(sun.xz), 1e-4);
                float facing = dot(flatDirection, flatSun) * 0.5 + 0.5;
                float3 horizon = lerp(_Horizon.rgb, _CloudShade.rgb, (1 - facing) * lowSun * 0.22);
                horizon = lerp(horizon, _SolarTint.rgb, facing * facing * lowSun * 0.45);

                float up = max(elevation, 0);
                float3 color = lerp(horizon, _Middle.rgb, smoothstep(0.5, 17, up));
                color = lerp(color, _Zenith.rgb, smoothstep(13, 62, up));
                color *= lerp(0.57, 1.0, smoothstep(-0.37, 0.0, direction.y));

                color += Stars(direction) * night * smoothstep(3, 16, elevation) * float3(0.80, 0.88, 1);

                float alignment = dot(direction, sun);
                color = lerp(color, _SolarTint.rgb, (pow(saturate(alignment), 14) * 0.32
                    + pow(saturate(alignment), 160) * 0.45) * solarVisibility);
                float disk = smoothstep(0.99905, 0.99925, alignment) * solarVisibility * smoothstep(-0.012, 0.005, direction.y);
                color = lerp(color, lerp(_SolarTint.rgb, float3(1, 1, 0.87), 0.6) * 1.15, disk);

                // Lua no lado oposto ao sol: a mesma direção que a água usa à noite.
                float moonAlignment = dot(direction, -sun);
                if (night > 0 && moonAlignment > 0.9)
                {
                    color += _CloudLight.rgb * (pow(moonAlignment, 220) * 0.35 + pow(moonAlignment, 30) * 0.10) * night;
                    float3 side = normalize(cross(float3(0, 1, 0), -sun));
                    float2 face = float2(dot(direction, side), dot(direction, cross(-sun, side))) / 0.034;
                    float moon = 1 - smoothstep(0.95, 1.02, length(face));
                    float maria = smoothstep(0.50, 0.58, Noise(face * 1.9 + 4.7));
                    color = lerp(color, lerp(float3(0.93, 0.93, 0.84), float3(0.70, 0.75, 0.80), maria), moon * night);
                }

                // Luz das nuvens no plano do céu: vem do lado do sol (ou da lua) e de cima.
                float3 lamp = sun * (night > 0.5 ? -1 : 1);
                float2 flatLamp = lamp.xz / max(length(lamp.xz), 1e-4);
                float sideways = flatDirection.y * flatLamp.x - flatDirection.x * flatLamp.y;
                float2 light = normalize(float2(sideways * 0.6, 0.7 + saturate(lamp.y) * 0.8));

                color = lerp(color, lerp(_CloudShade.rgb, _CloudLight.rgb, 0.8), Wisps(direction) * lerp(0.45, 0.25, night));

                float2 cloud = CloudLayer(turns, elevation, 8, 1, 2, float2(23, 34), float2(4, 8),
                    float2(9, 17), 0.75, light);
                color = lerp(color, lerp(_CloudShade.rgb, _CloudLight.rgb, Tones(cloud.y)), cloud.x * 0.9);

                // Nuvens grandes: o pé se desfaz na cor do horizonte.
                cloud = CloudLayer(turns, elevation, 11, 2, 1, float2(3, 8), float2(6, 11),
                    float2(9, 16), 0.85, light);
                float3 body = lerp(_CloudShade.rgb, _CloudLight.rgb, Tones(cloud.y));
                color = lerp(color, lerp(horizon, body, smoothstep(1, 10, elevation) * 0.6 + 0.4), cloud.x);

                // Banco distante, claro e baixo, encostado no mar.
                cloud = CloudLayer(turns, elevation, 26, 3, 1, float2(-0.5, 0.8), float2(2.5, 5),
                    float2(6, 10), 0.8, light);
                body = lerp(_CloudShade.rgb, _CloudLight.rgb, Tones(cloud.y));
                color = lerp(color, lerp(horizon, body, 0.5), cloud.x);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
