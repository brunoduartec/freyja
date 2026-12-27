// Cenário do hotel. A malha de Source/Blender/Hotel248/hotel.py traz UV em metros, a posição dentro de cada
// face (para gastar as quinas) e, na cor de vértice, tom da peça (R), oclusão (G) e sorteio da peça (B).
Shader "Freyja/Hotel Cenario"
{
    Properties
    {
        _Color ("Cor", Color) = (1,1,1,1)
        _MainTex ("Acabamento (alfa = altura)", 2D) = "gray" {}
        _Metres ("Metros por repetição", Float) = 2.667
        _Under ("Cor de baixo", Color) = (.5,.3,.2,1)
        _UnderTex ("Camada de baixo", 2D) = "gray" {}
        _UnderMetres ("Metros por repetição de baixo", Float) = 2.667
        _Wear ("Desgaste", Range(0,1)) = .05
        _Rim ("Desgaste das quinas", Range(0,1)) = .2
        _Shine ("Brilho", Range(0,1)) = .1
        _Metallic ("Metal", Range(0,1)) = 0
        _Wax ("Reflexo do piso seco", Range(0,1)) = 0
        _Wet ("Molha na chuva", Range(0,1)) = 1
        [HDR] _Glow ("Luz própria", Color) = (0,0,0,1)
        _Pane ("Vidro de janela", Range(0,1)) = 0
        // Lidos pelo passe interno de _CameraDepthNormalsTexture. Sem eles, o cenário sai zerado e perde contorno e
        // sombra de contato.
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.5
        #define PX 48.0
        #define LAMPS 20

        sampler2D _MainTex, _UnderTex;
        fixed4 _Color, _Under;
        half4 _Glow;
        half _Metres, _UnderMetres, _Wear, _Rim, _Shine, _Metallic, _Wax, _Wet, _Pane;
        float4 _HotelOrigin;
        half _HotelAwake;
        // xyz no mundo e w = 1 ao ar livre. A cor já vem com a intensidade.
        float4 _HotelLamps[LAMPS];
        half4 _HotelTints[LAMPS];

        struct Input
        {
            float2 metres;
            float4 face;
            float3 worldPos;
            float3 worldNormal;
            fixed4 color : COLOR;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.metres = v.texcoord.xy;
            o.face = float4(v.texcoord1.xy, v.texcoord2.xy);
        }

        float hash(float2 p)
        {
            float3 v = frac(p.xyx * float3(.1031, .1030, .0973));
            v += dot(v, v.yzx + 33.33);
            return frac((v.x + v.y) * v.z);
        }

        float noise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f*f*(3 - 2*f);
            return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
        }

        // Anéis dos pingos: cada quadrado do chão recebe um, em hora própria.
        float ripples(float2 p)
        {
            float2 cell = floor(p);
            float seed = hash(cell);
            float beat = _Time.y * 1.7 + seed * 7;
            float age = frac(beat);
            float2 centre = .3 + .4*float2(hash(cell + floor(beat)), hash(cell + floor(beat) + 9.1));
            float d = length(p - cell - centre);
            return step(abs(d - age*.42), .045) * (1 - age) * step(.45, seed);
        }

        // Rastro de cada lampião no piso, esticado na direção de quem olha.
        half3 streaks(float3 at, float jitter, half open)
        {
            float3 view = at - _WorldSpaceCameraPos;
            float flat_ = max(length(view.xz), .01);
            float2 dir = view.xz / flat_;
            float rise = -view.y / flat_;
            half3 sum = 0;
            for (int i = 0; i < LAMPS; i++)
            {
                float3 d = _HotelLamps[i].xyz - at;
                float along = dot(d.xz, dir);
                float across = dot(d.xz, float2(-dir.y, dir.x)) + jitter * (.1 + .05*along);
                float climb = d.y / max(along, .05);
                float miss = (climb - rise) / (.24 + .5*rise);
                float width = .1 + .05*max(along, 0);
                float glow = exp(-across*across/(width*width) - miss*miss) * step(.05, along) * step(0, d.y) * step(d.y, 4.3);
                sum += _HotelTints[i].rgb * (glow * (1 - abs(open - _HotelLamps[i].w)) / (1 + .035*dot(d, d)));
            }
            return sum;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 metres = IN.metres;
            fixed4 coat = tex2D(_MainTex, metres / _Metres);
            fixed4 below = tex2D(_UnderTex, metres / _UnderMetres);
            // As texturas foram pintadas a olho, em gama. Ao quadrado voltam ao contraste do desenho em espaço linear.
            coat.rgb *= coat.rgb * 4;
            below.rgb *= below.rgb * 4;
            half ao = IN.color.g;
            float3 p = IN.worldPos - _HotelOrigin.xyz;
            float3 n = IN.worldNormal;

            // Distância até a quina mais próxima, em pixels da textura. Só as caixas têm essa medida.
            float2 s = (floor(IN.face.xy * PX) + .5) / PX;
            float2 border = min(s, IN.face.zw - s);
            float edge = IN.face.z > 0 ? min(border.x, border.y) : 1;
            float near = saturate(1 - edge/.05);
            half open = saturate(max(smoothstep(6.85, 7.5, p.z), smoothstep(4.13, 4.26, p.x)));
            half foot = saturate(1 - p.y/.9) * (1 - abs(n.y)) * (.35 + open);

            half worn = _Wear * (1 + .8*open + 1.6*foot) + _Rim * near * near;
            half chip = step(coat.a, worn);
            half lip = (1 - chip) * step(coat.a, worn + .035) * step(.001, worn);
            half pit = chip * step(worn - .05, coat.a);
            half3 top = coat.rgb * _Color.rgb * IN.color.r;
            half3 raw = below.rgb * _Under.rgb * (1 - .34*pit);
            half3 albedo = lerp(top * (1 + .2*lip + .16*near), raw, chip);
            // Sujeira onde a oclusão fecha, em degraus para acompanhar os pixels.
            half grime = saturate(1 - ao) * (.75 + .5*coat.a);
            albedo *= lerp(1, half3(.46, .42, .46), saturate(grime*1.1));

            half up = saturate(n.y*5 - 4);
            half soak = open * _Wet;
            half wet = up * soak;
            float2 q = floor(p.xz * 40) / 40;
            half pool = smoothstep(.47, .6, noise(q*1.25) * .7 + noise(q*4.1) * .3);
            // O reboco e a madeira escorrem nas faces de fora.
            half run = soak * (1 - up) * step(.6, noise(float2(dot(q, float2(9.3, 9.3)), p.y*.8 + .3)));
            albedo *= 1 - .2*soak - .1*run - .16*wet*pool;

            half3 glow = _Glow.rgb;
            half flicker = 1 + .07*sin(_Time.y*(7 + 5*IN.color.b) + IN.color.b*60) + .05*sin(_Time.y*17.3 + p.x*3 + p.z);
            if (_Pane > 0)
            {
                float2 c = IN.face.z > 0 ? IN.face.xy / IN.face.zw : .5;
                c = (c - float2(.5, .36)) * float2(1.5, 1.35);
                half lit = step(1 - _HotelAwake, IN.color.b);
                half room = .3 + 1.15*exp(-dot(c, c)*2.4);
                glow *= lerp(.09, room * (.6 + .75*frac(IN.color.b*7.3)), lit) * (.7 + .3*coat.r);
                // Gotas que descem pela vidraça.
                float lane = floor(metres.x * 26);
                float fall = frac(metres.y*.6 + _Time.y*(.16 + .3*hash(float2(lane, 3))) + hash(float2(lane, 7)));
                half drop = step(.72, hash(float2(lane, 11))) * step(.9, fall) * _Pane;
                glow += drop * half3(.02, .03, .04);
                albedo += drop * .03;
            }
            half3 shine = 0;
            half gloss = max(up * _Wax, wet * lerp(.42, 1, pool));
            if (gloss > .01)
            {
                float3 at = float3(q.x + _HotelOrigin.x, IN.worldPos.y, q.y + _HotelOrigin.z);
                float ring = wet * ripples(q*4.6);
                float jitter = (hash(floor(p.xz*float2(13, 34))) - .5) * lerp(.8, lerp(2.2, 1.1, pool), wet) + ring*3;
                shine = streaks(at, jitter, step(.5, open)) * gloss * (.6 + .4*coat.r) * (.45 + .55*ao);
                shine += ring * half3(.035, .055, .075) * (.5 + pool);
                // O céu encoberto na poça.
                float graze = 1 - saturate(normalize(_WorldSpaceCameraPos - IN.worldPos).y);
                shine += wet * pool * half3(.012, .022, .038) * (.5 + .8*graze*graze);
            }

            o.Albedo = saturate(albedo);
            o.Metallic = _Metallic * (1 - chip);
            o.Smoothness = lerp(_Shine * (1 - .6*chip), lerp(.28, .4, pool), wet);
            o.Occlusion = ao;
            o.Emission = glow * flicker + shine;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
