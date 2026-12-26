Shader "Freyja/Pier Cord"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varying vert(appdata_base v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float light = saturate(1 - pow(abs(i.uv.y*2-1),2));
                float twist = .84 + .16*sin(i.uv.x * 112 - 6*i.uv.y);
                return float4(float3(.75,.46,.19)*(.08+light*twist),1);
            }
            ENDCG
        }
    }
}
