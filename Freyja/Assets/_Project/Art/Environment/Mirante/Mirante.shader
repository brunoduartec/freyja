// Mirante: cor por vértice (sRGB) vezes textura neutra em pixels, com 0,5 = mantém a cor.
Shader "Freyja/Mirante"
{
    Properties
    {
        _MainTex ("Pixels", 2D) = "gray" {}
        _Escala ("Repetições por metro", Vector) = (.25, .25, 0, 0)
        _Metallic ("Metal", Range(0,1)) = 0
        _Glossiness ("Brilho", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        float4 _Escala;
        half _Metallic, _Glossiness;
        struct Input { float2 metros; fixed4 color : COLOR; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.metros = v.texcoord.xy;
        }

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            half3 pixels = tex2D(_MainTex, i.metros * _Escala.xy).rgb * 2;
            o.Albedo = GammaToLinearSpace(saturate(i.color.rgb * pixels));
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
