// Contorno de personagem por casco invertido, com espessura constante na tela (spec 221, galo possuído).
Shader "Freyja/Character Outline"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (1, 0.04, 0.03, 1)
        _Width ("Espessura (linhas de 270)", Range(0, 8)) = 1.6
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+10" }
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half4 _Color;
            float _Width;

            float4 vert(appdata_base v) : SV_POSITION
            {
                float4 position = UnityObjectToClipPos(v.vertex);
                float2 normal = mul((float3x3)UNITY_MATRIX_VP, UnityObjectToWorldNormal(v.normal)).xy;
                normal *= float2(_ScreenParams.x / _ScreenParams.y, 1);
                normal /= max(length(normal), 1e-4);
                position.xy += normal * float2(_ScreenParams.y / _ScreenParams.x, 1) * (_Width / 135) * position.w;
                // Só a profundidade recua: o casco fica atrás do corpo inteiro e não vaza vermelho entre as penas.
                float4 behind = mul(UNITY_MATRIX_P, float4(UnityObjectToViewPos(v.vertex) - float3(0, 0, .45), 1));
                position.z = behind.z / behind.w * position.w;
                return position;
            }

            half4 frag() : SV_Target { return _Color; }
            ENDCG
        }
    }
}
