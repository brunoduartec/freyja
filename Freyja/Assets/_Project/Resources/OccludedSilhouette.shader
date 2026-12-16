// Silhueta de personagens atrás de relevo e muros (spec 218).
// Passes: 0 profundidade do personagem, 1 limpar as normais sob a silhueta, 2 compor.
Shader "Hidden/Freyja/OccludedSilhouette"
{
    Properties
    {
        _Fill ("Preenchimento", Color) = (0.97, 0.89, 0.70, 1)
        _Line ("Contorno", Color) = (0.10, 0.12, 0.20, 1)
        _Weight ("Opacidade", Range(0, 1)) = 1
    }

    CGINCLUDE
    #pragma target 4.5
    #include "UnityCG.cginc"

    Texture2D<float2> _SilhouetteBody; // x = distância até o corpo, y = opacidade
    Texture2D<float> _CameraDepthTexture;
    float4 _SilhouetteSize;            // xy = tamanho em pixels, z = espessura do contorno
    fixed4 _Fill;
    fixed4 _Line;
    float _Weight;

    float SceneEye(int2 pixel)
    {
        float raw = _CameraDepthTexture.Load(int3(pixel, 0));
        #if defined(UNITY_REVERSED_Z)
        float flat = 1 - raw;
        #else
        float flat = raw;
        #endif
        return lerp(LinearEyeDepth(raw), lerp(_ProjectionParams.y, _ProjectionParams.z, flat), unity_OrthoParams.w);
    }

    // x = opacidade da silhueta neste pixel, y = 1 quando o corpo está à vista
    float2 Body(int2 pixel)
    {
        if (any(pixel < 0) || any(pixel >= int2(_SilhouetteSize.xy))) return 0;
        float2 body = _SilhouetteBody.Load(int3(pixel, 0));
        if (body.y <= 0) return 0;
        bool covered = SceneEye(pixel) < body.x - 0.06;
        return covered ? float2(body.y, 0) : float2(0, 1);
    }

    float4 FullScreen(uint id : SV_VertexID) : SV_POSITION
    {
        return float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, 0.5, 1);
    }
    ENDCG

    SubShader
    {
        Pass
        {
            ZTest LEqual ZWrite On Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 pos : SV_POSITION; float eye : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.eye = -UnityObjectToViewPos(v.vertex).z;
                return o;
            }
            float2 frag(Varyings i) : SV_Target { return float2(i.eye, _Weight); }
            ENDCG
        }

        Pass
        {
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex FullScreen
            #pragma fragment frag
            float4 frag(float4 pos : SV_POSITION) : SV_Target
            {
                clip(Body(int2(pos.xy)).x - 0.001);
                return float4(0.5, 0.5, 1, 1); // fundo vazio, como a Unity limpa esta textura
            }
            ENDCG
        }

        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex FullScreen
            #pragma fragment frag
            fixed4 frag(float4 pos : SV_POSITION) : SV_Target
            {
                int2 pixel = int2(pos.xy);
                float2 here = Body(pixel);
                if (here.x > 0) return fixed4(_Fill.rgb, here.x);
                if (here.y > 0) discard;
                int size = (int)_SilhouetteSize.z;
                float edge = 0;
                for (int y = -size; y <= size; y++)
                    for (int x = -size; x <= size; x++)
                        if (x * x + y * y <= size * size + 1) edge = max(edge, Body(pixel + int2(x, y)).x);
                clip(edge - 0.001);
                return fixed4(_Line.rgb, edge);
            }
            ENDCG
        }
    }
}
