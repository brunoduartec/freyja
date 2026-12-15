// Prova visual 208: ambient occlusion e bloom escritos à mão para o pipeline Built-in.
// Passes (índice): 0 AO, 1 AO blur H, 2 AO blur V, 3 AO aplicar,
// 4 bloom prefiltro, 5 bloom blur H, 6 bloom blur V, 7 bloom compor, 8 só bloom (depuração).
Shader "Hidden/Freyja/CaisVisualProof"
{
    Properties { _MainTex ("Image", 2D) = "white" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    sampler2D _ProofAO;
    sampler2D _ProofBloom;
    sampler2D _CameraDepthNormalsTexture;

    float4 _ProofTexel;   // xy = 1/size da fonte do passe atual
    float4 _ProofView;    // xy = escala de visão (tan(fov/2)*aspect, tan(fov/2)) ou (ortho*aspect, ortho); z = 1 se ortográfica
    float4 _ProofAOParams;    // x = raio (m), y = intensidade, z = bias, w = amostras
    float4 _ProofBloomParams; // x = limiar, y = knee, z = intensidade, w = raio

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    // Retorna profundidade linear em metros (eye depth) e normal de visão.
    float SampleDepthNormal(float2 uv, out float3 normal)
    {
        float depth01;
        DecodeDepthNormal(tex2Dlod(_CameraDepthNormalsTexture, float4(uv, 0, 0)), depth01, normal);
        return depth01 * _ProjectionParams.z;
    }

    float3 ViewPos(float2 uv, float eyeDepth)
    {
        float2 ndc = uv * 2.0 - 1.0;
        float2 xy = ndc * _ProofView.xy * lerp(eyeDepth, 1.0, _ProofView.z);
        return float3(xy, -eyeDepth);
    }

    float2 ViewToUV(float3 p)
    {
        float2 ndc = p.xy / (_ProofView.xy * lerp(-p.z, 1.0, _ProofView.z));
        return ndc * 0.5 + 0.5;
    }

    // Ruído estável por pixel (sem cintilação temporal).
    float3 Hash3(float2 p, float k)
    {
        float3 q = float3(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)), k * 17.0 + dot(p, float2(419.2, 371.9)));
        return frac(sin(q) * 43758.5453) * 2.0 - 1.0;
    }

    fixed4 fragAO(v2f i) : SV_Target
    {
        float3 n;
        float d = SampleDepthNormal(i.uv, n);
        // Céu / plano distante: sem oclusão.
        if (d >= _ProjectionParams.z * 0.999) return fixed4(1, 1, 1, 1);

        float3 p = ViewPos(i.uv, d);
        float radius = _ProofAOParams.x;
        int count = (int)_ProofAOParams.w;
        float2 pixel = floor(i.uv / _ProofTexel.xy);
        float occ = 0.0;

        for (int k = 0; k < 16; k++)
        {
            if (k >= count) break;
            float3 h = Hash3(pixel, (float)k);
            h = normalize(h + 1e-4);
            h *= sign(dot(h, n) + 1e-5);          // hemisfério da normal
            float t = (k + 1.0) / count;
            h *= lerp(0.15, 1.0, t * t);          // amostras mais densas perto do ponto
            float3 sp = p + h * radius;
            float2 suv = ViewToUV(sp);
            if (any(suv < 0.0) || any(suv > 1.0)) continue;

            float3 sn;
            float sd = SampleDepthNormal(suv, sn);
            float sceneZ = -sd;
            float inside = step(sceneZ, 1e8);
            float occluded = step(sp.z + _ProofAOParams.z, sceneZ);     // superfície está à frente da amostra
            float range = smoothstep(0.0, 1.0, radius / max(abs(p.z - sceneZ), 1e-4));
            occ += occluded * range * inside;
        }

        float ao = 1.0 - saturate(occ / max(count, 1) * _ProofAOParams.y * 1.6);
        return fixed4(ao, ao, ao, 1);
    }

    fixed4 AOBlur(v2f i, float2 dir)
    {
        float3 nC;
        float dC = SampleDepthNormal(i.uv, nC);
        float sum = 0.0, wsum = 0.0;
        for (int k = -3; k <= 3; k++)
        {
            float2 uv = i.uv + dir * _ProofTexel.xy * k;
            float3 n;
            float d = SampleDepthNormal(uv, n);
            float w = exp(-k * k * 0.18) * exp(-abs(d - dC) * 4.0 / max(dC * 0.05, 0.05)) * saturate(dot(n, nC));
            sum += tex2D(_MainTex, uv).r * w;
            wsum += w;
        }
        float v = wsum > 1e-4 ? sum / wsum : tex2D(_MainTex, i.uv).r;
        return fixed4(v, v, v, 1);
    }

    fixed4 fragAOBlurH(v2f i) : SV_Target { return AOBlur(i, float2(1, 0)); }
    fixed4 fragAOBlurV(v2f i) : SV_Target { return AOBlur(i, float2(0, 1)); }

    fixed4 fragAOApply(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        c.rgb *= tex2D(_ProofAO, i.uv).r;
        return c;
    }

    fixed4 fragBloomPrefilter(v2f i) : SV_Target
    {
        float2 t = _ProofTexel.xy * 0.5;
        float3 c = tex2D(_MainTex, i.uv + float2(-t.x, -t.y)).rgb
                 + tex2D(_MainTex, i.uv + float2( t.x, -t.y)).rgb
                 + tex2D(_MainTex, i.uv + float2(-t.x,  t.y)).rgb
                 + tex2D(_MainTex, i.uv + float2( t.x,  t.y)).rgb;
        c *= 0.25;
        float br = max(c.r, max(c.g, c.b));
        float knee = _ProofBloomParams.x * _ProofBloomParams.y + 1e-4;
        float soft = clamp(br - _ProofBloomParams.x + knee, 0.0, 2.0 * knee);
        soft = soft * soft / (4.0 * knee);
        float contrib = max(soft, br - _ProofBloomParams.x) / max(br, 1e-4);
        return fixed4(c * contrib, 1);
    }

    fixed4 BloomBlur(v2f i, float2 dir)
    {
        // gaussiana de 9 taps; o raio escala o espaçamento dos taps
        const float w[5] = { 0.2270270, 0.1945946, 0.1216216, 0.0540541, 0.0162162 };
        float2 step1 = dir * _ProofTexel.xy * _ProofBloomParams.w;
        float3 c = tex2D(_MainTex, i.uv).rgb * w[0];
        for (int k = 1; k < 5; k++)
        {
            c += tex2D(_MainTex, i.uv + step1 * k).rgb * w[k];
            c += tex2D(_MainTex, i.uv - step1 * k).rgb * w[k];
        }
        return fixed4(c, 1);
    }

    fixed4 fragBloomBlurH(v2f i) : SV_Target { return BloomBlur(i, float2(1, 0)); }
    fixed4 fragBloomBlurV(v2f i) : SV_Target { return BloomBlur(i, float2(0, 1)); }

    fixed4 fragBloomCompose(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        c.rgb += tex2D(_ProofBloom, i.uv).rgb * _ProofBloomParams.z;
        return c;
    }

    fixed4 fragBloomOnly(v2f i) : SV_Target
    {
        return fixed4(tex2D(_ProofBloom, i.uv).rgb * _ProofBloomParams.z, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAO
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAOBlurH
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAOBlurV
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAOApply
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBloomPrefilter
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBloomBlurH
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBloomBlurV
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBloomCompose
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBloomOnly
        ENDCG }
    }
    Fallback Off
}
