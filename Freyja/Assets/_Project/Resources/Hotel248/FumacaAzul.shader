Shader "Freyja/FumacaAzul"
{
    Properties { _Face ("Centro do rosto", Vector) = (0,0,0,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+14" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Face;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                fixed4 tint : COLOR;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.texcoord.xy * 2 - 1;
                o.tint = v.color;
                return o;
            }

            float hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * float3(.1031,.1030,.0973));
                v += dot(v, v.yzx + 33.33);
                return frac((v.x+v.y)*v.z);
            }

            float mist(float2 p)
            {
                float2 a = floor(p);
                float2 k = frac(p);
                k = k*k*(3-2*k);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),k.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),k.x), k.y);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 drift = float2(_Time.y*.31, -_Time.y*.86);
                float2 curl = uv * 2.2 + drift;
                float billow = mist(curl + mist(curl*1.7-drift));
                float fine = mist(curl*3.1 + billow * 2.6);
                float density = saturate((1-dot(uv,uv)) * 1.6 + (billow-.68)*1.7 + (fine-.5)*.5);
                float edge = saturate((1-dot(uv,uv))*3.4);
                // Manter livre a linha entre a câmera e o rosto mesmo quando ela se vira.
                float3 ray = normalize(_Face.xyz - _WorldSpaceCameraPos.xyz);
                float head = length(cross(i.world - _Face.xyz,ray));
                float alpha = i.tint.a * edge * density * smoothstep(.13,.37,head);
                float3 color = lerp(float3(.012,.08,.68), float3(.13,.71,1.4), billow*.74+fine*.26);
                return float4(color, alpha);
            }
            ENDCG
        }
    }
}
