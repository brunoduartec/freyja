// Standard com uma janela recortada ao redor de personagens encobertos (spec 216).
// Só a câmera da janela é recortada. As sombras continuam inteiras.
Shader "Hidden/Freyja/OccluderWindow"
{
    Properties
    {
        [HideInInspector] _PlantBend ("Plant bend", Vector) = (0,0,0,0)
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _GlossMapScale ("Smoothness Scale", Range(0,1)) = 1
        _SmoothnessTextureChannel ("Smoothness texture channel", Float) = 0
        [Gamma] _Metallic ("Metallic", Range(0,1)) = 0
        _MetallicGlossMap ("Metallic", 2D) = "white" {}
        _BumpScale ("Scale", Float) = 1
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _Parallax ("Height Scale", Range(0.005,0.08)) = 0.02
        _ParallaxMap ("Height Map", 2D) = "black" {}
        _OcclusionStrength ("Occlusion", Range(0,1)) = 1
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _EmissionColor ("Emission", Color) = (0,0,0)
        _EmissionMap ("Emission", 2D) = "white" {}
        _DetailMask ("Detail Mask", 2D) = "white" {}
        _DetailAlbedoMap ("Detail Albedo", 2D) = "grey" {}
        _DetailNormalMapScale ("Scale", Float) = 1
        [Normal] _DetailNormalMap ("Detail Normal", 2D) = "bump" {}
        _UVSec ("UV Set", Float) = 0
        _Mode ("Mode", Float) = 0
        _SrcBlend ("Src", Float) = 1
        _DstBlend ("Dst", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
    }

    CGINCLUDE
    #define UNITY_SETUP_BRDF_INPUT MetallicSetup
    #include "UnityCG.cginc"

    #include "../Art/Environment/Vegetation/Grass029/WindCore.hlsl"
    float4 _PlantBend;
    float _FreyjaLivingCoast;

    void BendPlant(inout float4 vertex)
    {
        if (_PlantBend.y <= 0 || _FreyjaLivingCoast <= 0) return;
        float3 root = unity_ObjectToWorld._m03_m13_m23;
        float3 delta = mul((float3x3)unity_ObjectToWorld, vertex.xyz);
        float top = _PlantBend.x * length(unity_ObjectToWorld._m01_m11_m21);
        float height = smoothstep(_PlantBend.z, 1, delta.y / max(top, .001));
        float2 bend = FreyjaWindOffset(root.xz, dot(delta.xz, float2(.16,.23)), _PlantBend.y);
        vertex.xyz += mul((float3x3)unity_WorldToObject, float3(bend.x, 0, bend.y)) * height * height;
    }

    float4x4 _WindowViewProjection;
    float4 _WindowEye;
    float4 _WindowScreen;      // xy = células da trama na tela
    float4 _WindowEllipses[2]; // xy = centro, zw = 1 / raio, em coordenadas de tela
    float4 _WindowOpen;        // abertura para cada personagem, por construção
    float4 _WindowFloor;       // altura preservada quando o personagem pisa na construção

    float3 WindowWorld(float4 vertex) { return mul(unity_ObjectToWorld, vertex).xyz; }

    void CutWindow(float3 world)
    {
        if (max(_WindowOpen.x, _WindowOpen.y) <= .001) return;
        float4 clipPos = mul(_WindowViewProjection, float4(world, 1));
        float2 screen = clipPos.xy / clipPos.w;
        float cover = 0;
        for (int k = 0; k < 2; k++)
        {
            float open = k == 0 ? _WindowOpen.x : _WindowOpen.y;
            float keep = k == 0 ? _WindowFloor.x : _WindowFloor.y;
            if (open <= 0.001 || world.y <= keep) continue;
            float d = length((screen - _WindowEllipses[k].xy) * _WindowEllipses[k].zw) / open;
            cover = max(cover, (1.12 - d) / 0.3);
        }
        const float4x4 bayer = float4x4(0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5);
        uint2 cell = (uint2)max(0, floor((screen * 0.5 + 0.5) * _WindowScreen.xy)) % 4;
        clip((bayer[cell.y][cell.x] + 0.5) / 16 - cover);
    }
    ENDCG

    SubShader
    {
        // Tag própria: o passe de normais nativo ignora a tag e o CommandBuffer redesenha já recortado.
        Tags { "RenderType"="OccluderWindow" "PerformanceChecks"="False" }

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile_local _ _EMISSION
            #pragma multi_compile_local _ _METALLICGLOSSMAP
            #pragma multi_compile_local _ _ALPHAPREMULTIPLY_ON
            #pragma multi_compile_local _ _ALPHATEST_ON
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityStandardCore.cginc"
            struct Varyings { VertexOutputForwardBase lit; float3 window : TEXCOORD9; };
            Varyings vert(VertexInput v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                BendPlant(v.vertex);
                o.lit = vertForwardBase(v);
                o.window = WindowWorld(v.vertex);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { CutWindow(i.window); return fragForwardBaseInternal(i.lit); }
            ENDCG
        }

        Pass
        {
            Name "FORWARD_DELTA"
            Tags { "LightMode"="ForwardAdd" }
            Blend [_SrcBlend] One
            Fog { Color (0,0,0,0) }
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile_local _ _METALLICGLOSSMAP
            #pragma multi_compile_local _ _ALPHAPREMULTIPLY_ON
            #pragma multi_compile_local _ _ALPHATEST_ON
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog
            #include "UnityStandardCore.cginc"
            struct Varyings { VertexOutputForwardAdd lit; float3 window : TEXCOORD9; };
            Varyings vert(VertexInput v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                BendPlant(v.vertex);
                o.lit = vertForwardAdd(v);
                o.window = WindowWorld(v.vertex);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { CutWindow(i.window); return fragForwardAddInternal(i.lit); }
            ENDCG
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _ALPHATEST_ON
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            struct Varyings { V2F_SHADOW_CASTER; float3 window : TEXCOORD1; float2 uv : TEXCOORD2; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _Cutoff;
            void ClipCutout(float2 uv)
            {
                #if defined(_ALPHATEST_ON)
                clip(tex2D(_MainTex, uv).a * _Color.a - _Cutoff);
                #endif
            }
            Varyings vert(appdata_base v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                BendPlant(v.vertex);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.window = WindowWorld(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            float4 frag(Varyings i) : SV_Target
            {
                ClipCutout(i.uv);
                // A profundidade da câmera usa este mesmo passe: recortar ali, nunca no mapa de sombras.
                float3 eye = mul(UNITY_MATRIX_V, float4(_WindowEye.xyz, 1)).xyz;
                if (dot(eye, eye) < 0.0025) CutWindow(i.window);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }

        Pass
        {
            Name "DEPTHNORMALS"
            // Marca própria: só o CommandBuffer usa este passe.
            Tags { "LightMode"="OccluderNormals" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _ALPHATEST_ON
            struct Varyings { float4 pos : SV_POSITION; float4 nz : TEXCOORD0; float3 window : TEXCOORD1; float2 uv : TEXCOORD2; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _Cutoff;
            void ClipCutout(float2 uv)
            {
                #if defined(_ALPHATEST_ON)
                clip(tex2D(_MainTex, uv).a * _Color.a - _Cutoff);
                #endif
            }
            Varyings vert(appdata_base v)
            {
                Varyings o;
                BendPlant(v.vertex);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.nz.xyz = COMPUTE_VIEW_NORMAL;
                o.nz.w = COMPUTE_DEPTH_01;
                o.window = WindowWorld(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            float4 frag(Varyings i) : SV_Target { ClipCutout(i.uv); CutWindow(i.window); return EncodeDepthNormal(i.nz.w, i.nz.xyz); }
            ENDCG
        }
    }
}
