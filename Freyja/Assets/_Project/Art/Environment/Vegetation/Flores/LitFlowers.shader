Shader "Freyja/Lit Flowers"
{
    Properties
    {
        _WindBend ("Wind Bend (m)", Range(0, 0.12)) = 0.07
        _NormalUp ("Normal Softness", Range(0, 0.8)) = 0.35
        _Translucency ("Translucency", Range(0, 1)) = 0.55
        _Brightness ("Brightness", Range(0.5, 1.6)) = 1
        [HideInInspector] _FlowerLod ("LOD Fade In and Out", Vector) = (-2, -1, 100000, 100002)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "../Grass029/WindCore.hlsl"

        float _WindBend;
        float4 _FlowerLod;

        struct Attributes
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            half4 color : COLOR;   // sRGB; alfa = quanto o vento move o vértice
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        void Deform(Attributes input, out float3 world, out float3 normal, out float variation)
        {
            float3 root = unity_ObjectToWorld._m03_m13_m23;
            variation = frac(sin(dot(root.xz, float2(47.21, 13.57))) * 43758.5453);
            float range = distance(root, _WorldSpaceCameraPos) + variation * 1.5;
            float size = smoothstep(_FlowerLod.x, _FlowerLod.y, range) * (1 - smoothstep(_FlowerLod.z, _FlowerLod.w, range));
            float2 wind = FreyjaWindOffset(root.xz, variation, _WindBend);
            // Cada haste balança um pouco fora do tempo das outras.
            float2 sway = wind * (1 + 0.35 * sin(_Time.y * 2.6 + input.vertex.x * 21 + input.vertex.z * 17 + variation * 6.28));
            world = root + size * (mul((float3x3)unity_ObjectToWorld, input.vertex.xyz)
                + float3(sway.x, 0, sway.y) * input.color.a * input.color.a);
            normal = normalize(mul((float3x3)unity_ObjectToWorld, input.normal));
        }
        ENDCG

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "../Grass029/FoliageLighting.hlsl"

            half _Translucency;
            half _NormalUp;
            half _Brightness;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 albedo : COLOR0;
                UNITY_FOG_COORDS(2)
                SHADOW_COORDS(3)
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 normal;
                float variation;
                Deform(input, output.world, normal, variation);
                output.normal = normal;
                output.pos = UnityWorldToClipPos(output.world);
                half3 color = input.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                output.albedo = color * lerp(0.90, 1.10, variation) * _Brightness;
                UNITY_TRANSFER_FOG(output, output.pos);
                TRANSFER_SHADOW_WPOS(output, output.world);
                return output;
            }

            half4 Frag(Varyings input, fixed facing : VFACE) : SV_Target
            {
                half3 normal = normalize(input.normal) * (facing > 0 ? 1 : -1);
                normal = normalize(lerp(normal, half3(0, 1, 0), _NormalUp));
                #if defined(SHADOWS_SCREEN)
                    half shadow = UnityComputeForwardShadows(0, input.world, input._ShadowCoord);
                #else
                    half shadow = 1;
                #endif
                half4 color = half4(input.albedo * FoliageLighting(input.world, normal, shadow, _Translucency), FOLIAGE_ALPHA);
                UNITY_APPLY_FOG(input.fogCoord, color);
                return color;
            }
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster

            struct ShadowVaryings
            {
                V2F_SHADOW_CASTER;
            };

            ShadowVaryings VertShadow(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world;
                float3 normal;
                float variation;
                Deform(v, world, normal, variation);
                v.vertex = mul(unity_WorldToObject, float4(world, 1));
                ShadowVaryings output;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(output);
                return output;
            }

            half4 FragShadow(ShadowVaryings input) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(input)
            }
            ENDCG
        }
    }
}
