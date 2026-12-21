Shader "Hidden/Freyja/CoastalShadows"
{
    Properties { _MainTex ("Shadow mask", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _LightView, _ReceiverScale;

            float Eye(float2 uv)
            {
                float z = SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0));
                if (!unity_OrthoParams.w) return LinearEyeDepth(z);
                #if defined(UNITY_REVERSED_Z)
                    z = 1 - z;
                #endif
                return lerp(_ProjectionParams.y, _ProjectionParams.z, z);
            }

            // Screen-space approximation. Search for nearby blockers toward the sun,
            // then feather only within the receiver, never across a depth break.
            half4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float value = tex2D(_MainTex, uv).r;
                float d = Eye(uv);
                if (d >= _ProjectionParams.z * .99) return value;
                float3 light = _LightView.xyz;
                float2 scale = _ReceiverScale.xy / lerp(max(d,.1), 1, unity_OrthoParams.w);
                float separation = 1;
                [unroll] for (int j = 1; j <= 4; ++j)
                {
                    float travel = j * j * .05;
                    float blocker = Eye(uv + scale * light.xy * travel);
                    if (blocker < d - travel * light.z - .035) separation = min(separation, travel);
                }
                float2 radius = min(abs(_MainTex_TexelSize.xy) * 4, scale * .055 * separation);
                float sum = value * 2, weight = 2;
                [unroll] for (int k = 0; k < 12; ++k)
                {
                    float angle = k * 2.399963;
                    float2 offset = float2(cos(angle), sin(angle)) * sqrt((k+.5)/12.0);
                    float2 sampleUV = uv + radius * offset;
                    float w = 1 - smoothstep(.055,.18,abs(Eye(sampleUV) - d));
                    sum += tex2Dlod(_MainTex,float4(sampleUV,0,0)).r * w;
                    weight += w;
                }
                return sum / weight;
            }
            ENDCG
        }
    }
}
