// Contorno do objeto ao alcance (spec 245).
// Passes: 0 marcar o objeto no estêncil, 1 repetir deslocado em volta da marca. A câmera limpa o estêncil a cada quadro.
Shader "Hidden/Freyja/InteractionHighlight"
{
    Properties
    {
        _Color ("Cor", Color) = (0.98, 0.93, 0.85, 1)
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    fixed4 _Color;
    float4 _HighlightOffset; // xy = deslocamento em coordenadas de recorte

    float4 Body(appdata_base v) : SV_POSITION { return UnityObjectToClipPos(v.vertex); }

    float4 Edge(appdata_base v) : SV_POSITION
    {
        float4 position = UnityObjectToClipPos(v.vertex);
        position.xy += _HighlightOffset.xy * position.w;
        // Só a profundidade avança: sem isso, o chão cobriria o contorno de uma folha caída.
        float4 closer = mul(UNITY_MATRIX_P, float4(UnityObjectToViewPos(v.vertex) + float3(0, 0, .12), 1));
        position.z = closer.z / closer.w * position.w;
        return position;
    }

    fixed4 Paint() : SV_Target { return _Color; }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off

        Pass
        {
            ColorMask 0
            ZTest LEqual
            Offset -1, -1
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp Always Pass Replace }
            CGPROGRAM
            #pragma vertex Body
            #pragma fragment Paint
            ENDCG
        }

        Pass
        {
            // Cada ponto é pintado uma vez, para a transparência da entrada não somar.
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex Edge
            #pragma fragment Paint
            ENDCG
        }
    }
}
