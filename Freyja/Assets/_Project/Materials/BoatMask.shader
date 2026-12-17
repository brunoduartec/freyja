// Só profundidade: impede que a água da tempestade apareça dentro do bote (spec 222).
Shader "Freyja/Boat Mask"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite On
            Cull Off
            ColorMask 0
        }
    }
}
