Shader "Freyja/Pier Rain"
{
    Properties { _Rain ("Chuva", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; };
            float _Rain;
            Varying vert(appdata_base v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float noise(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031,.1030,.0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }
            fixed4 frag(Varying i):SV_Target
            {
                float2 p = i.world.xz * 3.6;
                float2 cell = floor(p);
                float seed = noise(cell);
                float t = frac(_Time.y * 1.9 + seed * 17);
                float d = length(frac(p) - .5 - (float2(seed,noise(cell+1))-.5)*.46);
                float ring = saturate(1 - abs(d - t*.34)*19) * (1-t) * step(.33,seed);
                float grain = noise(floor(p * float2(2,12)));
                float3 eye = normalize(_WorldSpaceCameraPos - i.world);
                float fresnel = pow(1 - saturate(eye.y), 2);
                float amber = saturate(1 - abs(i.uv.x - .73 + grain*.14)*3.8) * i.uv.y;
                float3 color = lerp(float3(.09,.19,.26), float3(1,.51,.15), amber) + ring*.65;
                return float4(color, _Rain * saturate(.07 + fresnel*.32 + grain*.045 + ring*.78 + amber*.4));
            }
            ENDCG
        }
    }
}
