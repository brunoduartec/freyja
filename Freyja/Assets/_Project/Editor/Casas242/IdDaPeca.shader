// Pinta cada peça com um número, para descobrir quais aparecem de fora (spec 242).
Shader "Hidden/Freyja/IdDaPeca"
{
    SubShader
    {
        Pass
        {
            Cull Back ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _PecaId;
            float4 vert(float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            float4 frag() : SV_Target { return _PecaId; }
            ENDCG
        }
    }
}
