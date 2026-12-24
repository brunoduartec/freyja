// Farinha, poeira, vapor, faísca e gotas dos ofícios (spec 245).
Shader "Freyja/Craft Particle"
{
    Properties
    {
        // 1 recebe a luz do dia; 0 brilha sozinha (faísca).
        _Lit ("Recebe luz", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_particles
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            half _Lit;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                // Metade da luz do sol: a partícula não tem face virada para ele.
                half3 day = _LightColor0.rgb * .5 + ShadeSH9(half4(0, 1, 0, 1));
                o.color = v.color;
                o.color.rgb *= lerp(half3(1, 1, 1), saturate(day), _Lit);
                o.uv = v.uv * 2 - 1;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Grão facetado, no traço da ilha: um hexágono com a borda em dois degraus.
                float2 p = abs(i.uv);
                half edge = max(p.x * .866 + p.y * .5, p.y);
                half body = edge < .62 ? 1 : edge < .9 ? .5 : 0;
                half alpha = body * i.color.a;
                clip(alpha - .004);
                fixed4 color = fixed4(i.color.rgb, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return fixed4(color.rgb * alpha, alpha * lerp(.35, 1, _Lit));
            }
            ENDCG
        }
    }
    Fallback Off
}
