// Marcas no chão: pegada, pata, arrasto e mancha, desenhadas pela conta, sem textura.
// Multiplicam o que já está pintado (2x: 0,5 não muda nada), então a luz, a sombra e a hora continuam sendo as do chão.
// Na areia a sola tem relevo: fundo, borda empurrada e sombra conforme o sol.
// uv = (de lado, ao longo, forma + semente, hora em que nasceu). Cor do vértice = metade do tom; alfa = força.
// Na areia, a cor guarda a fundura, o rumo do passo (x, z) e o lado do pé.
Shader "Hidden/Freyja/GroundMarks"
{
    SubShader
    {
        // Depois de todo o chão e antes do mar e do resto transparente.
        Tags { "Queue" = "AlphaTest+100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend DstColor SrcColor
            ZWrite Off
            Cull Off
            Offset -1, -1

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            float _Now, _Life, _SandLife;
            float4 _Wash;  // de que altura a que altura o mar alcança, e quanto dura ali
            float4 _Light; // direção do sol e força do relevo

            struct Input { float4 vertex : POSITION; float4 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_FOG_COORDS(1)
                float fresh : TEXCOORD2;
            };

            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                // Some devagar nos últimos 40% da vida. Mesma conta de GroundMarks.Fade.
                float life = _Life;
                if (v.uv.z >= 4)
                {
                    float y = mul(unity_ObjectToWorld, v.vertex).y;
                    life = lerp(_Wash.z, _SandLife, smoothstep(_Wash.x, _Wash.y, y));
                }
                o.fresh = 1 - smoothstep(life * .6, life, _Now - v.uv.w);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // Distâncias negativas dentro da forma.
            float Oval(float2 p, float2 center, float2 radius)
            {
                return (length((p - center) / radius) - 1) * min(radius.x, radius.y);
            }

            float Bar(float2 p, float2 a, float2 b, float width)
            {
                float2 pa = p - a, ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba))) - width;
            }

            float Cover(float d) { return saturate(.5 - d / max(fwidth(d), .0001)); }

            // Sola: planta larga, salto e a borda de fora ligando os dois.
            float Sole(float2 p)
            {
                float sole = min(Oval(p, float2(.03, .38), float2(.74, .52)), Oval(p, float2(-.02, -.58), float2(.57, .34)));
                return min(sole, Oval(p, float2(.26, -.12), float2(.21, .48)));
            }

            float Grit(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031, .1030, .0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            // Altura da areia em metros, com o chão em 0. m = metros a partir do meio do pé.
            float Sunk(float2 m, float depth, float seed)
            {
                float2 foot = m / float2(.085, .165);
                // A areia cede também sob o arco do pé: a marca fica inteira, e não em duas partes.
                float d = min(Sole(foot), Oval(foot, float2(.06, -.12), float2(.56, .6))) * .1;
                d += .005 * sin(m.y * 47 + seed * 3) * sin(m.x * 61 + seed * 5); // beira que esfarela
                float press = .85 + .3 * saturate(foot.y) + .25 * saturate(-foot.y - .3); // ponta e salto
                float hollow = smoothstep(.006, -.02, d) * press;
                // O passo empurra a areia para trás e para os lados.
                float rim = smoothstep(-.004, .014, d) * (1 - smoothstep(.014, .05, d)) * (.42 - 1.1 * m.y);
                return depth * .032 * (rim - hollow);
            }

            fixed3 Sand(float2 m, fixed4 data, float seed, float fresh)
            {
                m = (floor(m * 96) + .5) / 96; // pontos do tamanho dos da textura da areia
                const float e = .0104;
                float depth = data.r * fresh;
                float here = Sunk(m, depth, seed);
                float2 slope = float2(Sunk(m + float2(e, 0), depth, seed) - Sunk(m - float2(e, 0), depth, seed),
                                      Sunk(m + float2(0, e), depth, seed) - Sunk(m - float2(0, e), depth, seed)) / (2 * e);
                // Do pé para o mundo. No pé esquerdo o lado vem espelhado.
                float2 heading = normalize(data.gb * 2 - 1);
                float2 side = float2(heading.y, -heading.x) * (data.a < .5 ? -1 : 1);
                float2 tilt = side * slope.x + heading * slope.y;
                float3 normal = normalize(float3(-tilt.x, 1, -tilt.y)), light = normalize(_Light.xyz);
                float lit = lerp(1, max(dot(normal, light), 0) / light.y, _Light.w);
                float buried = saturate(-here / .03);
                // No fundo chega menos céu e a areia é mais úmida.
                fixed3 damp = lerp(1, fixed3(.58, .51, .44), buried);
                float grit = 1 + (Grit(floor(m * 96) + seed * 31) - .5) * .16 * saturate(abs(here) * 60);
                return clamp(lit, .3, 1.7) * damp * grit;
            }

            fixed4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy;
                float kind = floor(i.uv.z), seed = frac(i.uv.z) * 20;

                float sole = Sole(p);

                // Pata: almofada e quatro dedos abertos.
                float paw = Oval(p, float2(0, -.36), float2(.36, .34));
                paw = min(paw, min(Bar(p, float2(-.1, -.3), float2(-.7, .14), .12), Bar(p, float2(.1, -.3), float2(.7, .14), .12)));
                paw = min(paw, min(Bar(p, float2(-.07, -.25), float2(-.28, .66), .12), Bar(p, float2(.07, -.25), float2(.28, .66), .12)));
                paw = min(paw, min(length(p - float2(-.7, .14)) - .18, length(p - float2(.7, .14)) - .18));
                paw = min(paw, min(length(p - float2(-.28, .66)) - .18, length(p - float2(.28, .66)) - .18));

                // Arrasto: dois sulcos dos calcanhares, falhados, com um esfregado entre eles.
                float sway = .09 * sin(p.y * 4 + seed) + .05 * sin(p.y * 11 + seed * 2);
                float width = .19 + .07 * sin(p.y * 9 + seed * 3);
                float furrows = abs(abs(p.x - sway) - .46) - width;
                float ends = smoothstep(1, .7, abs(p.y));
                float smear = (abs(p.x - sway) < .46 ? .3 + .15 * sin(p.y * 17 + p.x * 5 + seed) : 0);

                // Mancha: contorno em lobos, mais escura na beira, como líquido seco.
                float r = length(p), a = atan2(p.y, p.x + .0001);
                float edge = .72 + .14 * sin(a * 3 + seed) + .09 * sin(a * 5 - seed * 2);
                float blot = r - edge;
                float dried = .72 + .28 * smoothstep(edge - .3, edge - .08, r);

                float cSole = Cover(sole), cPaw = Cover(paw), cDrag = max(Cover(furrows), smear) * ends, cBlot = Cover(blot) * dried;
                float cover = kind < .5 ? cSole : kind < 1.5 ? cPaw : kind < 2.5 ? cDrag : cBlot;

                fixed4 color = fixed4(lerp(fixed3(.5, .5, .5), i.color.rgb, cover * i.color.a * i.fresh), 1);
                if (kind > 3.5)
                    color.rgb = .5 * lerp(1, Sand(p * float2(.15, .23), i.color, frac(i.uv.z) * 20, i.fresh),
                        1 - smoothstep(.85, 1, max(abs(p.x), abs(p.y))));
                // Na névoa a marca tende ao neutro, e não à cor da névoa.
                UNITY_APPLY_FOG_COLOR(i.fogCoord, color, fixed4(.5, .5, .5, 1));
                return color;
            }
            ENDCG
        }
    }
}
