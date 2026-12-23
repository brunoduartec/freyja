// Facho do farol: só soma luz. De dia o VillageNightLights deixa a emissão em preto e ele some.
Shader "Freyja/Farol/Facho"
{
    Properties
    {
        _MainTex ("Queda ao longo do facho", 2D) = "white" {}
        [HDR] _EmissionColor ("Luz", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Back   // a malha já tem as duas faces
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _EmissionColor;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.normal = UnityObjectToWorldNormal(v.normal); return o; }
            half4 frag(v2f i) : SV_Target
            {
                half borda = abs(dot(normalize(i.normal), UNITY_MATRIX_V[2].xyz));      // some de leve nas bordas do cone (câmera ortográfica)
                return half4(tex2D(_MainTex, i.uv).rgb * _EmissionColor.rgb * borda * borda, 0);
            }
            ENDCG
        }
    }
}
