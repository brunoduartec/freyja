// Água desenhada (spec 210): faixas de cor por profundidade, cristas em linha, espuma na areia e nos objetos,
// brilho de sol/lua e reflexo dos lampiões. Vale para câmera ortográfica e em perspectiva.
// O deslocamento dos vértices é o mesmo de SeaSwell.cs; mude os dois juntos.
Shader "Freyja/Island Water 079"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.30, 0.74, 0.70, 1)
        _Mid ("Mid", Color) = (0.10, 0.47, 0.56, 1)
        _Deep ("Deep", Color) = (0.04, 0.25, 0.38, 1)
        _CrestColor ("Crest line", Color) = (0.62, 0.88, 0.86, 1)
        _FoamColor ("Foam", Color) = (0.95, 0.98, 0.93, 1)
        _DepthRange ("Vertical depth to deep colour (m)", Range(0.1, 15)) = 3
        _ShallowAlpha ("Shallow opacity", Range(0, 1)) = 0.45
        _WaveHeight ("Wave height (m)", Range(0, 0.2)) = 0.08
        _CrestScale ("Crest spacing (m)", Range(0.5, 8)) = 2.6
        _CrestWidth ("Crest line width (m)", Range(0.01, 0.3)) = 0.07
        _CrestStrength ("Crest strength", Range(0, 1)) = 0.75
        _SwellContrast ("Swell contrast", Range(0, 0.5)) = 0.16
        _FoamWidth ("Contact foam width (m)", Range(0.05, 1)) = 0.35
        _CausticStrength ("Submerged caustics", Range(0,1)) = .18
        _GlintStrength ("Sun and moon glints", Range(0, 2)) = 0.8
        _LampStrength ("Lamp reflections", Range(0, 4)) = 1.2
        [HideInInspector] _PreviewTime ("Preview time", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        CGINCLUDE
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            #define WATER_LIGHTS 8

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _CameraDepthNormalsTexture;
            float4 _CameraDepthTexture_TexelSize;
            fixed4 _Shallow, _Mid, _Deep, _CrestColor, _FoamColor;
            float _DepthRange, _ShallowAlpha, _WaveHeight, _CrestScale, _CrestWidth, _CrestStrength, _SwellContrast;
            float _FoamWidth, _CausticStrength, _GlintStrength, _LampStrength, _PreviewTime;
            float4 _FreyjaWind, _FreyjaWindGust;
            float _FreyjaLivingCoast;
            float4 _FreyjaWaterSun; // xyz: direção do sol; w: noite 0..1
            float4 _FreyjaWaterLightPos[WATER_LIGHTS];
            float4 _FreyjaWaterLightColor[WATER_LIGHTS];
            float _FreyjaWaterLightCount;
            // Relevo do terreno, publicado por IslandEnvironment.
            sampler2D _FreyjaHeights;
            float4 _FreyjaTerrain, _FreyjaRelief;

            // Sentido em que as cristas avançam (o mesmo da onda principal do deslocamento).
            static const float2 Travel = float2(.9067, .4217);

            float WaterTime() { return _PreviewTime >= 0 ? _PreviewTime : _Time.y; }

            float WindAmplitudeScale()
            {
                float gust = saturate(_FreyjaWindGust.y);
                return 1 + saturate(_FreyjaWind.z) * (.12 + .04 * sin(_FreyjaWind.w) * gust);
            }

            float2 Gradient(float2 cell)
            {
                float angle = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453) * 6.2831853;
                return float2(cos(angle), sin(angle));
            }

            // Ruído de gradiente, cerca de -0,7..0,7.
            float Noise(float2 p)
            {
                float2 c = floor(p), f = p - c;
                float2 u = f * f * f * (f * (f * 6 - 15) + 10);
                return lerp(lerp(dot(Gradient(c), f), dot(Gradient(c + float2(1,0)), f - float2(1,0)), u.x),
                            lerp(dot(Gradient(c + float2(0,1)), f - float2(0,1)), dot(Gradient(c + 1), f - 1), u.x), u.y);
            }

            // Relevo das cristas em metros do mundo: alongado na transversal do avanço e deformado para não repetir.
            float Ripple(float2 p, float t)
            {
                float2 q = float2(dot(p, Travel), dot(p, float2(-Travel.y, Travel.x)) * .55) / _CrestScale;
                q += .55 * Noise(q * .6 + float2(t * .05, 7.3)) + float2(0, .35 * Noise(q * .8 - float2(3.1, t * .06)));
                q.x -= t * .16;
                return Noise(q) + .45 * Noise(q * 2.1 + float2(t * .11, 4.7));
            }

            // Distância da câmera ao que está atrás da água, nos dois tipos de projeção.
            float SceneEye(float raw)
            {
                #if defined(UNITY_REVERSED_Z)
                float flat = 1 - raw;
                #else
                float flat = raw;
                #endif
                return lerp(LinearEyeDepth(raw), lerp(_ProjectionParams.y, _ProjectionParams.z, flat), unity_OrthoParams.w);
            }

            // Raio de visão por metro de profundidade.
            float3 RayPerDepth(float3 world, float eye)
            {
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                return lerp((world - _WorldSpaceCameraPos) / max(eye, .001), forward, unity_OrthoParams.w);
            }

            // Metros de água logo abaixo da superfície.
            float ColumnAt(float2 p)
            {
                float2 uv = (p - _FreyjaTerrain.xy) * _FreyjaTerrain.zw;
                if (any(uv < 0) || any(uv > 1)) return 16;
                return max(0, -_FreyjaRelief.x - _FreyjaRelief.y * UnpackHeightmap(tex2Dlod(_FreyjaHeights, float4(uv, 0, 0))));
            }

            // Média em volta do ponto, para o raso ter largura também ao pé do costão. A escala devolve a faixa
            // clara que uma câmera baixa enxerga. Sem o relevo em cena, vale o fundo visto.
            float WaterColumn(float2 p, float seen)
            {
                if (_FreyjaTerrain.z <= 0) return seen;
                const float2 r = float2(2, 0);
                return (ColumnAt(p) + ColumnAt(p + r.xy) + ColumnAt(p - r.xy) + ColumnAt(p + r.yx) + ColumnAt(p - r.yx)) * .2 * .35;
            }

            // Mesma rajada da grama. Os detalhes do contato somem à noite.
            float CoastStrength(float2 p)
            {
                float phase = dot(p, _FreyjaWind.xy) * _FreyjaWindGust.x - _FreyjaWind.w;
                float gust = 1 + .35 * sin(phase) * _FreyjaWindGust.y;
                return _FreyjaLivingCoast * (1 - saturate(_FreyjaWaterSun.w)) * saturate(_FreyjaWind.z * gust);
            }

            // A onda principal atinge a crista em pi/2. Pulso de cerca de um segundo.
            float ImpactAge(float2 p)
            {
                float wave = dot(p, float2(.43, .20)) - WaterTime() * 1.04;
                return frac((1.95 - wave) / 6.2831853) * 6.2831853;
            }

            // Normal horizontal e peso da parede que sai da água no pixel vizinho.
            float3 NeighborContact(float2 uv, float eye, float drop)
            {
                float separation = SceneEye(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))) - eye;
                float3 viewNormal = DecodeViewNormalStereo(tex2Dlod(_CameraDepthNormalsTexture, float4(uv, 0, 0)));
                float3 normal = normalize(mul((float3x3)UNITY_MATRIX_I_V, viewNormal));
                float vertical = 1 - smoothstep(.45, .8, abs(normal.y));
                float height = -separation * drop;
                float weight = smoothstep(-1.2, -.7, separation) * (1 - smoothstep(-.08, .03, separation)) * vertical
                     * (1 - smoothstep(.1, .45, height));
                return float3(normal.xz * weight, weight);
            }

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
                float eye : TEXCOORD2;
                float3 normal : TEXCOORD3;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float amplitude = _WaveHeight * WindAmplitudeScale();
                float a = dot(world.xz, float2(.43,.20)) - WaterTime()*1.04;
                float b = dot(world.xz, float2(-.19,.36)) - WaterTime()*.76;
                world.y += amplitude * (.72*sin(a)+.28*sin(b));
                float2 slope = amplitude * (.72*cos(a)*float2(.43,.20)+.28*cos(b)*float2(-.19,.36));
                o.normal = normalize(float3(-slope.x,1,-slope.y));
                o.world = world;
                o.pos = UnityWorldToClipPos(world);
                o.screen = ComputeScreenPos(o.pos);
                o.eye = -mul(UNITY_MATRIX_V, float4(world,1)).z;
                return o;
            }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            fixed4 frag(v2f i) : SV_Target
            {
                float t = WaterTime();
                float2 p = i.world.xz;
                float2 uv = i.screen.xy / i.screen.w;
                float pixel = max(max(length(ddx(p)), length(ddy(p))), .001);
                float detail = 1 - smoothstep(.06, .30, pixel); // some ao longe, antes de cintilar

                // Profundidade.
                float sceneEye = SceneEye(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                float thickness = max(0, sceneEye - i.eye);
                float3 ray = RayPerDepth(i.world, i.eye);
                float drop = max(-ray.y, .05);
                float openSea = step(_ProjectionParams.z * .98, sceneEye);
                float below = lerp(thickness * drop, 20, openSea); // sem fundo: no horizonte a espessura tende a zero
                float3 bottom = i.world + ray * thickness;

                // Relevo das cristas e inclinação.
                float h = Ripple(p, t);
                const float e = .06;
                float2 grad = float2(Ripple(p + float2(e, 0), t) - h, Ripple(p + float2(0, e), t) - h) / e;
                float slope = max(length(grad), .12 / _CrestScale);
                float drift = Noise(p * .23 + float2(t * .03, -t * .02));
                float wind = WindAmplitudeScale();

                // Luz.
                float night = saturate(_FreyjaWaterSun.w);
                // 1 com o sol no horizonte; sem o componente em cena, dir = 0 e fica desligado.
                float dusk = step(.01, dot(_FreyjaWaterSun.xyz, _FreyjaWaterSun.xyz)) * (1 - smoothstep(.05, .34, abs(_FreyjaWaterSun.y)));
                float3 light = UNITY_LIGHTMODEL_AMBIENT.rgb
                    + _LightColor0.rgb * saturate(dot(normalize(i.normal), _WorldSpaceLightPos0.xyz));

                // Cor em faixas; a borda de cada faixa é recortada pelo ruído.
                // Em perspectiva, o fundo visto salta no contorno submerso da ilha e corta a cor em linha dura;
                // a coluna d'água sob a superfície é contínua. A câmera do jogo é ortográfica e usa o fundo visto.
                float column = below;
                UNITY_BRANCH
                if (unity_OrthoParams.w < .5) column = WaterColumn(p, below);
                float veil = drift * .16 + h * .05;
                float depth = saturate(column / _DepthRange + veil);
                float cover = saturate(max(column, below) / _DepthRange + veil); // sem fundo à vista, a água é opaca
                float toMid = smoothstep(.16, .24, depth) * .6 + smoothstep(.02, .30, depth) * .4;
                float toDeep = smoothstep(.56, .64, depth) * .5 + smoothstep(.35, .95, depth) * .5;
                float3 color = lerp(lerp(_Shallow.rgb, _Mid.rgb, toMid), _Deep.rgb, toDeep);

                // Ondulação larga: claro na frente da crista, escuro atrás.
                float swell = sin(dot(p, Travel) * 1.15 - t * .95 + drift * 5 + h * .8);
                color *= 1 + _SwellContrast * wind * (smoothstep(-.1, .25, swell) - smoothstep(-.25, -.6, swell) * .9) * lerp(.4, 1, detail);

                // Cristas desenhadas: isolinhas com espessura constante em metros e falhas no traço.
                float pen = saturate(.75 + 1.5 * Noise(p * .42 + float2(-t * .05, 11.7)));
                float halfWidth = max(_CrestWidth * .5 * lerp(.35, 1.25, pen), pixel * .7);
                float main = 1 - smoothstep(halfWidth, halfWidth + pixel, abs(h - .06) / slope);
                float thin = 1 - smoothstep(halfWidth * .55, halfWidth * .55 + pixel, abs(h + .24) / slope);
                float crest = saturate(main * smoothstep(.12, .3, pen) + thin * .5 * smoothstep(.5, .75, pen)) * detail;
                crest *= lerp(.55, 1, smoothstep(-.3, .6, swell)) * smoothstep(.04, .22, below);
                color = lerp(color, _CrestColor.rgb, crest * _CrestStrength);

                // Cáusticas no raso.
                float caustics = 0;
                if (_CausticStrength > 0)
                {
                    float ca = Noise(bottom.xz * 1.5 + float2(t * .12, t * .08));
                    float cb = Noise(bottom.xz * 1.5 + float2(3.7 - t * .10, 1.9 + t * .11));
                    caustics = (1 - smoothstep(.015, .09, abs(ca - cb))) * smoothstep(.03, .15, below)
                             * (1 - smoothstep(.5, 1.6, below)) * (1 - night) * (1 - openSea);
                }
                color += _Shallow.rgb * caustics * _CausticStrength * 2;

                // Espuma na areia: duas linhas que avançam e morrem na borda.
                float edgeNoise = Noise(p * 1.7 + float2(t * .09, -t * .07));
                float wobble = below + edgeNoise * .05 + drift * .05;
                float bank = clamp(max(abs(ddx(below)), abs(ddy(below))) / pixel, .06, .7);
                float shore = 1 - smoothstep(.02, .02 + bank * pixel * 1.5, wobble);
                for (int k = 0; k < 2; k++)
                {
                    float age = frac(t * .11 + k * .5 + drift * .35);
                    float line01 = lerp(.62, .02, smoothstep(0, .85, age));
                    float width = lerp(.05, .16, smoothstep(0, .7, age)) * (1 + edgeNoise);
                    float band = 1 - smoothstep(width, width + pixel * 1.5, abs(wobble - line01) / bank);
                    shore = max(shore, band * smoothstep(.0, .2, age) * (1 - smoothstep(.8, 1, age)) * .9);
                }

                // Espuma de contato em pilares, pedras e barcos.
                // A inclinação vem da profundidade, que vale para qualquer fundo (o terreno só está em
                // _CameraDepthNormalsTexture com Draw Instanced desligado, como na ilha v3 desde a spec 238).
                float3 sceneNormal = normalize(cross(ddx(bottom), ddy(bottom)) + float3(0, 1e-7, 0));
                float upright = 1 - smoothstep(.5, .8, abs(sceneNormal.y));
                shore *= (1 - openSea) * (1 - upright); // em parede a faixa viraria listra
                float contactWidth = _FoamWidth * .5 * (1 + .9 * edgeNoise + .25 * sin(t * 1.3 + drift * 6));
                float contact = (1 - smoothstep(contactWidth, contactWidth + pixel * 2, thickness)) * upright * (1 - openSea);
                float2 d = _CameraDepthTexture_TexelSize.xy * (3.5 + 2.5 * edgeNoise);
                float3 east = NeighborContact(uv + float2(d.x, 0), i.eye, drop);
                float3 west = NeighborContact(uv - float2(d.x, 0), i.eye, drop);
                float3 north = NeighborContact(uv + float2(0, d.y), i.eye, drop);
                float3 south = NeighborContact(uv - float2(0, d.y), i.eye, drop);
                float edge = max(max(east.z, west.z), max(north.z, south.z));
                float rim = max(contact, edge);
                float reach = upright * (1 - smoothstep(.05, _FoamWidth * 1.8, thickness));
                UNITY_BRANCH
                if (_FreyjaLivingCoast > 0 && max(edge, reach) > 0)
                {
                    // Projeta a brisa na tangente da pedra, pilar ou casco. Duas fases
                    // sobrepostas limitam a distorção do ruído nas curvas.
                    float2 wall = reach > edge ? sceneNormal.xz : (east + west + north + south).xy;
                    wall *= rsqrt(max(dot(wall, wall), 1e-6));
                    float2 flow = _FreyjaWind.xy - wall * dot(_FreyjaWind.xy, wall);
                    float phase = frac(_FreyjaWind.w * .26);
                    float a = Noise((p - flow * phase) * 2.8);
                    float b = Noise((p - flow * frac(phase + .5)) * 2.8);
                    float streak = smoothstep(-.24, .23, lerp(a, b, abs(2 * phase - 1)));
                    float age = ImpactAge(p);
                    float burst = smoothstep(0, .2, age) * (1 - smoothstep(.35, 1, age));
                    float current = max(rim * (.25 + .75 * streak), reach * (streak + burst));
                    rim = lerp(rim, saturate(current), CoastStrength(p) * detail);
                }
                float foam = saturate(max(shore, rim));
                color = lerp(color, _FoamColor.rgb, foam * .92);

                // Luz do ambiente; à noite a água fecha num azul-petróleo.
                color *= light * .85 + .12 * (1 - night);
                color *= lerp(1, float3(.62, .86, .70), night);
                // Linhas e espuma perdem menos luz que a massa de água, para as ondas continuarem legíveis.
                color *= 1 + night * max(crest * .9, foam * .8);
                color += float3(.50, .20, .08) * dusk * smoothstep(-1, 1, swell) * smoothstep(.3, 1.6, below) * (1 - foam) * .07;

                // Brilhos curtos, deitados na tela, do sol ou da lua.
                float2 right = normalize(UNITY_MATRIX_V[0].xz + 1e-5);
                float2 s = float2(dot(p, right) * .9, dot(p, float2(-right.y, right.x)) * 4.2);
                float twinkle = Noise(s + float2(t * .22, -t * .35)) + .5 * Noise(s * 1.9 - float2(t * .31, t * .2)) + grad.x * .06;
                float patch01 = smoothstep(-.05, .35, Noise(p * .16 + float2(9.2, t * .02)));
                float glint = smoothstep(.50, .56, twinkle + patch01 * .12) * patch01 * detail * smoothstep(.1, .4, below) * (1 - foam);
                float3 glintColor = lerp(lerp(_LightColor0.rgb * .75, float3(.34, .46, .56), night), float3(1.0, .50, .22), dusk);
                color += glintColor * glint * _GlintStrength;

                // Reflexo dos lampiões, quebrado pelas cristas.
                float3 toCamera = normalize(-ray);
                float3 waterNormal = normalize(float3(-grad.x * .13, 1, -grad.y * .13) + float3(i.normal.x, 0, i.normal.z));
                float3 mirror = reflect(-toCamera, waterNormal);
                float3 lamps = 0;
                int lightCount = min((int)_FreyjaWaterLightCount, WATER_LIGHTS);
                for (int n = 0; n < lightCount; n++)
                {
                    float3 toLight = _FreyjaWaterLightPos[n].xyz - i.world;
                    float distance01 = length(toLight) / (_FreyjaWaterLightPos[n].w * 1.4);
                    float reach = saturate(1 - distance01 * distance01);
                    float facing = saturate(dot(mirror, normalize(toLight)));
                    lamps += _FreyjaWaterLightColor[n].rgb * reach * smoothstep(.92, .998, facing);
                }
                // Vira pinceladas deitadas, mais cheias no centro do reflexo.
                float core = max(lamps.r, max(lamps.g, lamps.b));
                float strokes = smoothstep(.42, .50, twinkle * .55 + .22 + saturate(core) * .34);
                lamps *= strokes * .75 + .07;
                color += lamps * _LampStrength * (1 - foam * .5);

                float alpha = lerp(_ShallowAlpha, 1, smoothstep(.02, .30, cover) * .75 + smoothstep(.2, .55, cover) * .25);
                alpha *= smoothstep(0, .05, below);
                alpha = max(alpha, max(foam * .95, max(crest * _CrestStrength, glint * .8)));
                alpha = max(alpha, saturate(dot(lamps, .5)));
                return fixed4(color, saturate(alpha));
            }
            ENDCG
        }

        // A parte da onda encoberta pelo costão ou pilar permite desenhar
        // as gotas acima da linha d'água sem mudar a altura do mar.
        Pass
        {
            Name "CoastalSpray"
            ZTest Greater
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex sprayVert
            #pragma fragment sprayFrag

            v2f sprayVert(appdata_base v)
            {
                v2f o = vert(v);
                if (_FreyjaLivingCoast <= 0 || _FreyjaWind.z <= 0 || _FreyjaWaterSun.w >= 1)
                    o.pos = float4(0, 0, 0, 1);
                return o;
            }

            // Barcos na água (SeaSwell): posição em xy e proa em zw.
            float4 _FreyjaHulls[8];
            float _FreyjaHullCount;

            fixed4 sprayFrag(v2f i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float gap = i.eye - SceneEye(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                float3 surface = i.world - RayPerDepth(i.world, i.eye) * gap;
                float height = surface.y - i.world.y;
                float3 dx = ddx(surface), dy = ddy(surface);
                float pixel = max(length(dx), length(dy));
                float3 normal = normalize(cross(dx, dy) + float3(0, 1e-7, 0));
                float wall = (1 - smoothstep(.45, .8, abs(normal.y))) * (1 - smoothstep(.06, .20, pixel));
                clip(min(min(height, .6 - height), wall - .01));

                float2 p = surface.xz;
                for (int k = 0; k < (int)_FreyjaHullCount; k++)
                {
                    float2 off = p - _FreyjaHulls[k].xy, bow = _FreyjaHulls[k].zw;
                    // Retângulo, para a popa reta também ficar dentro.
                    float2 hull = abs(float2(dot(off, bow), dot(off, float2(-bow.y, bow.x)))) - float2(2.9, 1.15);
                    clip(max(hull.x, hull.y));
                }
                float strength = CoastStrength(p);
                float age = ImpactAge(p);
                clip(1 - age);
                // Cada gota percorre uma parábola curta com altura e atraso próprios.
                float2 right = normalize(UNITY_MATRIX_V[0].xz + 1e-5);
                float u = dot(p - _FreyjaWind.xy * age * .12, right) * 6;
                float seed = frac(sin(floor(u) * 127.1) * 43758.5453);
                float life = saturate((age - seed * .2) * 1.3);
                float arc = 4 * life * (1 - life);
                float rise = arc * (.18 + .34 * strength) * (.4 + .6 * seed);
                float radius = lerp(.025, .055, seed);
                float2 offset = float2((frac(u) - .5) / 6, height - rise);
                float drop = 1 - smoothstep(radius * .35, radius + pixel, length(offset));
                float spray = 1 - smoothstep(0, rise * .65 + pixel, height);
                float opacity = max(drop, spray * .8) * wall * strength * smoothstep(0, .5, arc);
                float3 light = UNITY_LIGHTMODEL_AMBIENT.rgb + .7 * saturate(_FreyjaWaterSun.y);
                return fixed4(_FoamColor.rgb * saturate(light), opacity);
            }
            ENDCG
        }
    }
}
