// Poça escura desenhada rente ao chão sem disputar profundidade com ele (spec 221).
// Difusa de propósito: com reflexo, a noite azul da ilha tingia o vermelho.
Shader "Freyja/Blood Pool"
{
    Properties
    {
        _Color ("Cor", Color) = (0.30, 0.008, 0.014, 1)
        _Glow ("Cor mínima no escuro", Color) = (0.026, 0, 0.001, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" }
        Offset -2, -2
        CGPROGRAM
        #pragma surface surf Lambert

        fixed4 _Color;
        fixed4 _Glow;

        struct Input { float3 worldPos; };

        void surf(Input input, inout SurfaceOutput o)
        {
            o.Albedo = _Color.rgb;
            o.Emission = _Glow.rgb;
        }
        ENDCG
    }
}
