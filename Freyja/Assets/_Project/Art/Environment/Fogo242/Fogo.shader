// Chamas, brasas e lenha das casas (spec 242). Formas opacas com brilho próprio; o movimento é todo daqui.
Shader "Freyja/Fogo"
{
    Properties
    {
        _Core ("Miolo da chama", Color) = (1, 0.87, 0.47, 1)
        _Flame ("Chama", Color) = (1, 0.58, 0.16, 1)
        _Edge ("Borda da chama", Color) = (0.88, 0.27, 0.10, 1)
        _Hot ("Brasa acesa", Color) = (1, 0.52, 0.17, 1)
        _Ash ("Brasa apagada", Color) = (0.33, 0.14, 0.13, 1)
        _Wood ("Lenha", Color) = (0.30, 0.20, 0.17, 1)
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0
    #pragma multi_compile_instancing

    fixed4 _Core, _Flame, _Edge, _Hot, _Ash, _Wood;

    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Fogo) // altura das chamas, brilho das brasas, semente
    UNITY_INSTANCING_BUFFER_END(Props)

    struct appdata
    {
        float3 vertex : POSITION; // na chama, y vai de 0 no pé a 1 na ponta
        float3 normal : NORMAL;
        float4 part : TEXCOORD0;  // tipo (0 chama, 1 brasa, 2 lenha), fase, altura da chama ou cinza da brasa
        float2 foot : TEXCOORD1;  // centro do pé da chama
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float3 Place(appdata v)
    {
        float3 place = v.vertex;
        if (v.part.x < .5)
        {
            float4 fire = UNITY_ACCESS_INSTANCED_PROP(Props, _Fogo);
            float phase = (v.part.y + fire.z) * 6.2832, tip = v.vertex.y, time = _Time.y;
            float reach = 1 + .20 * sin(time * 8.3 + phase) + .12 * sin(time * 13.7 + phase * 2.3);
            place.y = tip * v.part.z * fire.x * reach;
            place.xz = v.foot + (v.vertex.xz - v.foot) * smoothstep(0, .3, fire.x) * (1.3 - .3 * reach);
            // A onda sobe pela chama: o pé fica, a ponta dança.
            float2 sway = float2(sin(time * 6.1 + phase - tip * 2.6), cos(time * 4.9 + phase * 1.7 - tip * 2.2));
            place.xz += sway * tip * tip * .20 * v.part.z * fire.x;
        }
        return mul(unity_ObjectToWorld, float4(place, 1)).xyz;
    }
    ENDCG

    SubShader
    {
        // Fora da substituição de normais, que desenharia a chama parada. Quem a desenha é HearthFire.
        Tags { "RenderType" = "Fogo" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                float4 part : TEXCOORD2; // tipo, brilho, ponta ou cinza, altura das chamas
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 fire = UNITY_ACCESS_INSTANCED_PROP(Props, _Fogo);
                float3 world = Place(v);
                o.pos = UnityWorldToClipPos(world);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = unity_OrthoParams.w > .5 ? UNITY_MATRIX_V[2].xyz : _WorldSpaceCameraPos - world;
                float breath = .72 + .28 * sin(_Time.y * 1.9 + (v.part.y + fire.z) * 6.2832);
                o.part = float4(v.part.x, fire.y * breath, v.part.x < .5 ? v.vertex.y : v.part.z, fire.x);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.normal);
                if (i.part.x < .5)
                {
                    // Três tons em degraus, como as nuvens: claro no meio e no pé, laranja na borda e na ponta.
                    float heat = saturate(dot(normal, normalize(i.view))) * .8 + .45 - i.part.z * .75;
                    float3 color = lerp(_Edge.rgb, _Flame.rgb, smoothstep(.52, .58, heat));
                    return fixed4(lerp(color, _Core.rgb, smoothstep(.86, .92, heat)), 1);
                }
                if (i.part.x < 1.5)
                {
                    float ash = i.part.z * smoothstep(.35, .75, normal.y);
                    return fixed4(lerp(_Ash.rgb, _Hot.rgb, saturate(i.part.y * (1 - ash))), 1);
                }
                float lit = .65 + .35 * normal.y;
                return fixed4(_Wood.rgb * lit + _Edge.rgb * saturate(.5 - normal.y) * .35 * i.part.y, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(appdata v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return UnityWorldToClipPos(Place(v));
            }

            fixed4 frag() : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            // Só pelo CommandBuffer: a iluminação comum não conhece este LightMode.
            Name "Contorno"
            Tags { "LightMode" = "Contorno" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world = Place(v);
                o.pos = UnityWorldToClipPos(world);
                o.depth = -mul(UNITY_MATRIX_V, float4(world, 1)).z * _ProjectionParams.w;
                return o;
            }

            float4 frag(v2f i) : SV_Target { return EncodeDepthNormal(i.depth, float3(0, 0, 1)); }
            ENDCG
        }
    }
}
