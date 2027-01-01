// Marcas no chão: pegada, pata, arrasto e mancha, desenhadas pela conta, sem textura.
// Multiplicam o que já está pintado (2x: 0,5 não muda nada), então a luz, a sombra e a hora continuam sendo as do chão.
// uv = (de lado, ao longo, forma + semente, hora em que nasceu). Cor do vértice = metade do tom; alfa = força.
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

            float _Now, _Life;

            struct Input { float4 vertex : POSITION; float4 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_FOG_COORDS(1)
            };

            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                // Some devagar nos últimos 40% da vida. Mesma conta de GroundMarks.Fade.
                o.color.a *= 1 - smoothstep(_Life * .6, _Life, _Now - v.uv.w);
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

            fixed4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy;
                float kind = floor(i.uv.z), seed = frac(i.uv.z) * 20;

                // Sola: planta larga, salto e a borda de fora ligando os dois.
                float sole = min(Oval(p, float2(.03, .38), float2(.74, .52)), Oval(p, float2(-.02, -.58), float2(.57, .34)));
                sole = min(sole, Oval(p, float2(.26, -.12), float2(.21, .48)));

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

                fixed4 color = fixed4(lerp(fixed3(.5, .5, .5), i.color.rgb, cover * i.color.a), 1);
                // Na névoa a marca tende ao neutro, e não à cor da névoa.
                UNITY_APPLY_FOG_COLOR(i.fogCoord, color, fixed4(.5, .5, .5, 1));
                return color;
            }
            ENDCG
        }
    }
}
