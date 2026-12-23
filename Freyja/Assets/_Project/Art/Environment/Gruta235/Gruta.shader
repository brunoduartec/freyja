// Spec 235: rocha, madeira, metal e cristais da gruta. Uma passada com luzes próprias da mina (sem limite de 4 por objeto),
// textura em pixels por projeção no eixo dominante e cor por vértice. O alfa do vértice apaga a rocha longe do vão.
Shader "Freyja/Gruta"
{
    Properties
    {
        _Tex ("Textura em pixels", 2D) = "gray" {}
        _Escala ("Repetições por metro", Float) = .5
        _Media ("Luminância média da textura", Float) = .1
        _Forca ("Força da textura", Range(0,1)) = .6
        [Enum(Sempre,0,Escoras,1,Lago,2)] _Nivel ("Nível", Float) = 0
        _Brilho ("Emissão pelo alfa", Range(0,4)) = 0
        _Molhado ("Reflexo da rocha úmida", Range(0,2)) = 0
        [Toggle] _SegueDia ("Emissão segue o relógio da ilha", Float) = 0
        [HideInInspector] _SemRecorte ("Sem recorte (jogador)", Float) = 0
        _Proprio ("Luz própria (teto visto no reflexo)", Range(0,4)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Gruta.cginc"

            sampler2D _Tex;
            float _Escala, _Media, _Forca, _Nivel, _Brilho, _Molhado, _Proprio, _SegueDia;
            float _GrutaDia;             // 1 de dia, ~0,12 à noite

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : COLOR;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i, float face : VFACE) : SV_Target
            {
                float3 p = i.world, n = normalize(i.normal) * (face > 0 ? 1 : -1);
                GrutaRecorte(p, i.pos.xy, _Nivel);
                float3 a = abs(n);
                float2 uv = a.y > a.x && a.y > a.z ? p.xz : a.x > a.z ? p.zy : p.xy;
                float grain = dot(tex2D(_Tex, uv * _Escala).rgb, float3(.3, .59, .11)) / _Media;
                float3 albedo = GammaToLinearSpace(i.color.rgb) * lerp(1, grain, _Forca);

                float3 light = GrutaLuz(p, n, _Nivel, _Molhado) + _Proprio;
                float3 c = albedo * light;

                // Água: cáusticas no leito e na base das paredes, só perto do lago.
                float depth = _GrutaAgua.x - p.y;
                float shore = GrutaMargem(p.xz);
                if (_Nivel > 1.5 && shore >= 0)
                {
                    float wet = depth > 0 ? exp(-depth * .55) : saturate(1 + depth / 1.1) * .16 * saturate(1 - n.y * .6);
                    c += _GrutaCaustica.rgb * GrutaCaustica(p.xz + p.y * .4) * wet * albedo * 1.7;
                    if (depth > 0) c = lerp(c, c * float3(.42, .95, .98), saturate(depth * .9));
                }

                if (_Brilho > 0)
                {
                    float wave = .5 + .5 * sin(_Time.y * 1.1 - dot(p, float3(.55, .9, .4)));
                    float pulse = _SegueDia > .5 ? _GrutaDia : lerp(1, .55 + .9 * wave, _GrutaPulso.x);
                    // Faces viradas para a câmera acendem mais, e pontos de luz piscam nas arestas dos cristais.
                    float facing = pow(saturate(dot(n, UNITY_MATRIX_V[2].xyz)), 3);
                    float3 cell = floor(p * 11);
                    float seed = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                    float glint = (1 - _SegueDia) * step(.86, seed) * pow(saturate(sin(_Time.y * (1.2 + seed * 1.7) + seed * 97)), 18);
                    c = albedo * (light * .8 + i.color.a * _Brilho * pulse * (.75 + facing * .7)) + (albedo + .25) * glint * _Brilho * .9;
                }
                else c *= i.color.a;
                // O teto da caverna some no escuro.
                if (_Nivel > 1.5 && _Proprio <= 0) c *= saturate((_GrutaAgua.y - p.y) / 1.15);
                return fixed4(c, 1);
            }
            ENDCG
        }

        // Normais e profundidade para o contorno do pós-processo. Desenhado por GrutaDaMina: com o jogador em cena,
        // a textura que o Unity gera sozinho traz a gruta zerada.
        Pass
        {
            Name "NORMAIS"
            Tags { "LightMode"="GrutaNormais" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Gruta.cginc"
            float _Nivel, _SemRecorte;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 view : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.view.xyz = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                o.view.w = -mul(UNITY_MATRIX_V, float4(o.world, 1)).z * _ProjectionParams.w;
                return o;
            }

            float4 frag(v2f i, float face : VFACE) : SV_Target
            {
                if (_SemRecorte < .5) GrutaRecorte(i.world, i.pos.xy, _Nivel);
                float3 n = normalize(i.view.xyz);
                return EncodeDepthNormal(i.view.w, n.z < 0 ? -n : n);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
