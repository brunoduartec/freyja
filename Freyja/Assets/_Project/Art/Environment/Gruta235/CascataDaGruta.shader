// Spec 235: lâmina, espuma e ondulação da cascata, movidas pela posição no objeto.
Shader "Freyja/Cascata da Gruta"
{
    Properties { [Enum(Queda,0,Espuma,1,Ondas,2)] _Tipo ("Peça", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Gruta.cginc"
            float _Tipo;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 local : TEXCOORD1; };

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            v2f vert(appdata_base v)
            {
                v2f o;
                float t = _Time.y;
                if (_Tipo > 1.5) v.vertex.xz *= .55 + .75 * frac(t * .28 + step(1.25, length(v.vertex.xz)) * .5);
                else if (_Tipo > .5) v.vertex.xz *= 1 + .10 * sin(t * 5 + v.vertex.x * 9 + v.vertex.z * 7);
                else v.vertex.x += sin(v.vertex.y * 2.3 - t * 6) * .012;
                o.local = v.vertex.xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                clip(_GrutaNivel.y - GrutaBayer(i.pos.xy));
                float t = _Time.y;
                float3 light = GrutaLuz(i.world, float3(-.5, .4, -.5), 2, 0) + .10;
                // No espelho a queda chega mais apagada, para não virar uma mancha branca no lago.
                if (_GrutaEspelho > .5) light *= .45;
                if (_Tipo > 1.5)
                {
                    float grow = frac(t * .28 + step(1.25, length(i.local.xz)) * .5);
                    return fixed4(float3(.50, .84, .90) * light, .5 * (1 - grow));
                }
                if (_Tipo > .5) return fixed4(float3(.80, .95, .97) * (light + .08), .62 + .25 * sin(t * 6 + i.local.x * 11));
                // Fios em pixels de ~6 cm; cada coluna cai no próprio ritmo.
                float col = floor(i.local.x * 17);
                float speed = 3.2 + 1.6 * hash(float2(col, 3));
                float y = floor((i.local.y + t * speed) * 3.4 + hash(float2(col, 7)) * 9);
                float a = hash(float2(col, y)), wide = hash(float2(floor(col / 3), floor(y / 2)));
                float bright = smoothstep(.45, .95, a * .6 + wide * .5);
                float mist = saturate(1 - i.local.y / .8);
                float3 c = lerp(float3(.16, .42, .58), float3(.80, .95, 1), saturate(bright + mist * .6)) * (light * 1.15 + .05);
                c *= saturate((_GrutaAgua.y - i.world.y) / 1.15);
                return fixed4(c, lerp(.50, .92, saturate(bright + mist)) * saturate((_GrutaAgua.y - i.world.y) / 1.5));
            }
            ENDCG
        }
    }
}
