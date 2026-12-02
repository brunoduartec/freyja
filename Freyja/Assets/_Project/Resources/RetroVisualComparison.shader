Shader "Hidden/Freyja/RetroVisualComparison"
{
    Properties { _MainTex ("Image", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, i.uv);
                float luminance = dot(source.rgb, float3(0.299, 0.587, 0.114));
                float3 muted = lerp(source.rgb, luminance.xxx, 0.13);
                float shadowWeight = 1.0 - smoothstep(0.15, 0.7, luminance);
                float lightWeight = smoothstep(0.25, 0.85, luminance);
                float3 shadow = float3(-0.025, 0.004, 0.055) * shadowWeight;
                float3 warm = float3(0.085, 0.035, -0.025) * lightWeight;
                // Fixed grain avoids introducing temporal flicker during comparisons.
                float2 grainCell = floor(i.uv * float2(960.0, 540.0));
                float grain = frac(sin(dot(grainCell, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                source.rgb = saturate(muted * 0.96 + shadow + warm + grain * 0.028);
                return source;
            }
            ENDCG
        }
    }
    Fallback Off
}
