Shader "Freyja/Enseada"
{
    Properties
    {
        _Origin ("Referência do cais", Vector) = (0,0,0,0)
        // Lidos pelo passe interno de _CameraDepthNormalsTexture. Sem eles, a água sai zerada.
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 swell(float4 v)
        {
            float t = _Time.y;
            v.y += .048*sin(v.z * 1.8 + t * 2.1) + .034*sin(dot(v.xz,float2(1.23,.8)) - t * 1.5);
            return v;
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 _Origin;
            struct v2f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                v.vertex = swell(v.vertex);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = mul(unity_ObjectToWorld,v.vertex).xyz - _Origin.xyz;
                return o;
            }

            float hash(float2 id)
            {
                float3 v = frac(id.xyx * float3(.1031,.1030,.0973));
                v += dot(v,v.yzx + 33.33);
                return frac((v.x + v.y)*v.z);
            }

            // Faixas quebradas entre cada lampião e o observador, na direção da vista.
            float flare(float2 pos, float2 p, float2 direction, float wave)
            {
                float2 delta = pos - p;
                float along = dot(direction,delta);
                float across = abs(dot(float2(-direction.y,direction.x),delta)+wave*.33);
                float width = saturate(1 - across / (.55 + .09*abs(along)));
                return width*width*saturate(1-abs(along-1.7)*.138);
            }

            float4 frag(v2f i):SV_Target
            {
                float t = _Time.y;
                float2 p = i.p.xz;
                float3 eye = _WorldSpaceCameraPos.xyz - _Origin.xyz - i.p;
                float2 view = normalize(-eye.xz);
                float d = length(eye);
                float2 uv = p + float2(.12*t,.18*t);
                uv.y += .08*sin(uv.x*1.8+uv.y*2.1+t);
                float grid = hash(floor(uv*float2(2.6,13)));
                float wave = sin(uv.y*7.8+uv.x*1.7+sin(uv.y*3.9-t))*.57 + .27*sin(uv.x*6-uv.y*3+t) + .4*(grid-.5);
                float fresnel = 1-saturate(eye.y/d);
                float3 col = lerp(float3(.006,.044,.069),float3(.034,.149,.195),saturate(.43+.39*wave));
                col += float3(.075,.114,.156) * pow(fresnel,5);
                col += float3(.08,.17,.21)*smoothstep(.79,1.01,wave);
                float sparkle = saturate(.23+wave*.8+grid*.32);
                float gold = flare(float2(4,1),p,view,wave)+flare(float2(4,5.2),p,view,wave)
                           + flare(float2(4.3,8),p,view,wave)+flare(float2(4.1,15.5),p,view,wave)
                           + flare(float2(8.4,19.8),p,view,wave)+flare(float2(-4.5,24.3),p,view,wave)
                           + flare(float2(-5.5,16.5),p,view,wave)+flare(float2(-9,39.75),p,view,wave)
                           + flare(float2(0,26),p,view,wave)+flare(float2(12,39),p,view,wave);
                col += float3(1.06,.42,.085)*gold*step(.42,sparkle)*sparkle;
                return float4(lerp(col,float3(.058,.107,.16),smoothstep(27,93,d)),1);
            }
            ENDCG
        }
        // Sem este passe a água fica fora de _CameraDepthTexture e o contorno desenha as estacas submersas.
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(appdata_base v):SV_POSITION { return UnityObjectToClipPos(swell(v.vertex)); }
            fixed4 frag():SV_Target { return 0; }
            ENDCG
        }
    }
}
