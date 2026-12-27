// Luz que se vê no ar chuvoso: facho do farol (_Round 0) e clarão da lanterna (_Round 1).
Shader "Freyja/Facho"
{
    Properties { [HDR] _Color ("Cor", Color) = (1,.8,.5,1) _Round ("Redondo", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            float _Round;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 c = i.uv*2 - 1;
                float a;
                if (_Round > .5) a = pow(saturate(1 - length(c)), 2.2);
                else
                {
                    float open = .06 + .94*i.uv.x;
                    a = pow(saturate(1 - abs(c.y)/open), 1.5) * pow(1 - i.uv.x, 1.7) * smoothstep(0, .015, i.uv.x) / (.35 + open);
                    a *= .85 + .15*sin(i.uv.x*70 - _Time.y*9 + c.y*6);
                }
                return half4(_Color.rgb*a, 1);
            }
            ENDCG
        }
    }
}
