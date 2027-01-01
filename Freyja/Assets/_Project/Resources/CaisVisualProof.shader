// Prova visual 208: ambient occlusion e bloom escritos à mão para o pipeline Built-in.
// Passes (índice): 0 AO, 1 AO blur H, 2 AO blur V, 3 AO aplicar,
// 4 bloom prefiltro, 5 blur H (bloom/DoF), 6 blur V (bloom/DoF), 7 bloom compor, 8 só bloom (depuração),
// 9 reduzir (DoF), 10 DoF compor, 11 vinheta + correção de cor, 12 névoa, 13 contorno, 14 filtro pictórico (Kuwahara), 15 rampa de cor por hora, 16 bandas de sombra, 17 contorno de tinta (irregular, com boil),
// 18 dithering, 19 meio-tom, 20 tom nítido, 21 nitidez, 22 reduzir o que está fora de foco, 23 e 24 blur H e V dele.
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
    sampler2D _ProofDof;
    float4 _ProofDofParams;   // x = foco (m), y = faixa (m), z = força
    float4 _ProofGrade;       // x = saturação, y = contraste, z = temperatura (-1..1), w = exposição
    float4 _ProofVignette;    // x = intensidade, y = raio, z = suavidade
    float4 _ProofFogColor;    // rgb
    float4 _ProofFogParams;   // x = início (m), y = fim (m), z = força
    float4 _ProofOutline;     // x = espessura (px), y = limiar de profundidade, z = limiar de normal, w = força
    float4 _ProofPaint;       // x = raio (px, inteiro), y = força (mistura com o original)
    float4 _ProofRamp;        // x = força
    float4 _ProofRampShadow;  // rgb por hora
    float4 _ProofRampMid;
    float4 _ProofRampLight;
    float4 _ProofBands;       // x = nº de bandas, y = suavidade, z = força
    float4 _ProofInk;         // x = espessura (px), y = limiar de profundidade, z = limiar de normal, w = força
    float4 _ProofInkFade;     // x = início do fade (m), y = fim (m), z = opacidade mínima, w = contorno claro à noite (0..1)
    float4 _ProofDither;      // x = níveis por canal, y = tamanho do bloco (px), z = força, w = mistura monocromática
    float4 _ProofHalftone;    // x = célula (px), y = limiar de luminância, z = força, w = hachura (0..1)
    float4 _ProofGradeEx;     // x = pivô do contraste (0,5 de dia; desce à noite para não esmagar os pretos)
    float4 _ProofDitherOff;   // xy = deslocamento do padrão em pixels (ancora na cena)
    float4 _ProofTone;        // x = exposição, y = contraste, z = saturação, w = abertura das sombras (0..1)
    float4 _ProofToneEx;      // x = temperatura, y = joelho dos realces, z = vinheta, w = raio da vinheta
    float4 _ProofToneNight;   // x = azul-violeta nas sombras, y = núcleo claro das luzes (0..1)
    float4 _ProofSharpen;     // x = força, y = folga além dos vizinhos (limita halo)
    float4 _ProofInkTime;     // x = quadro (boil), y = oscilação, z = falhas no traço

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

    #include "IslandAtmosphere.cginc"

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
        float3 halo = tex2D(_ProofBloom, i.uv).rgb * _ProofBloomParams.z;
        // Compress only strong halos, without clipping the emissive source.
        float peak = max(halo.r, max(halo.g, halo.b));
        c.rgb += halo / (1 + _FreyjaWeather.z * .85 * peak);
        return c;
    }

    fixed4 fragBloomOnly(v2f i) : SV_Target
    {
        return fixed4(tex2D(_ProofBloom, i.uv).rgb * _ProofBloomParams.z, 1);
    }

    fixed4 fragDownsample(v2f i) : SV_Target
    {
        float2 t = _ProofTexel.xy * 0.5;
        float3 c = tex2D(_MainTex, i.uv + float2(-t.x, -t.y)).rgb
                 + tex2D(_MainTex, i.uv + float2( t.x, -t.y)).rgb
                 + tex2D(_MainTex, i.uv + float2(-t.x,  t.y)).rgb
                 + tex2D(_MainTex, i.uv + float2( t.x,  t.y)).rgb;
        return fixed4(c * 0.25, 1);
    }

    // 0 em foco, até a força pedida fora dele; céu conta como distante.
    float OutOfFocus(float2 uv)
    {
        float3 n;
        float d = SampleDepthNormal(uv, n);
        float coc = saturate((abs(d - _ProofDofParams.x) - _ProofDofParams.y * 0.5) / max(_ProofDofParams.y, 0.01));
        return smoothstep(0.0, 1.0, coc) * _ProofDofParams.z;
    }

    // Só o que está fora de foco entra no desfoque: sem isso, a cor de quem conversa vazaria para o fundo.
    float4 fragDofDown(v2f i) : SV_Target
    {
        float2 t = _ProofTexel.xy * 0.5;
        float2 o[4] = { float2(-t.x, -t.y), float2(t.x, -t.y), float2(-t.x, t.y), float2(t.x, t.y) };
        float4 sum = 0;
        for (int k = 0; k < 4; k++)
        {
            float w = OutOfFocus(i.uv + o[k]);
            sum += float4(tex2Dlod(_MainTex, float4(i.uv + o[k], 0, 0)).rgb * w, w);
        }
        return sum * 0.25;
    }

    float4 DofBlur(v2f i, float2 dir)
    {
        const float w[5] = { 0.2270270, 0.1945946, 0.1216216, 0.0540541, 0.0162162 };
        float2 step1 = dir * _ProofTexel.xy * _ProofBloomParams.w;
        float4 c = tex2D(_MainTex, i.uv) * w[0];
        for (int k = 1; k < 5; k++)
            c += (tex2D(_MainTex, i.uv + step1 * k) + tex2D(_MainTex, i.uv - step1 * k)) * w[k];
        return c;
    }

    float4 fragDofBlurH(v2f i) : SV_Target { return DofBlur(i, float2(1, 0)); }
    float4 fragDofBlurV(v2f i) : SV_Target { return DofBlur(i, float2(0, 1)); }

    fixed4 fragDofCompose(v2f i) : SV_Target
    {
        fixed4 sharp = tex2D(_MainTex, i.uv);
        float4 blur = tex2D(_ProofDof, i.uv);
        sharp.rgb = lerp(sharp.rgb, blur.rgb / max(blur.a, 1e-3), OutOfFocus(i.uv) * step(1e-3, blur.a));
        return sharp;
    }

    fixed4 fragGrade(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float3 rgb = c.rgb * _ProofGrade.w;
        float lum = dot(rgb, float3(0.299, 0.587, 0.114));
        rgb = lerp(lum.xxx, rgb, _ProofGrade.x);
        rgb = (rgb - _ProofGradeEx.x) * _ProofGrade.y + _ProofGradeEx.x;
        float lum2 = dot(saturate(rgb), float3(0.299, 0.587, 0.114));
        rgb += _ProofVignette.w * (1.0 - saturate(rgb)) * (1.0 - lum2); // levanta as sombras
        rgb *= float3(1.0 + _ProofGrade.z * 0.12, 1.0, 1.0 - _ProofGrade.z * 0.12);
        float dist = length((i.uv - 0.5) * 2.0);
        float vig = smoothstep(_ProofVignette.y, _ProofVignette.y + max(_ProofVignette.z, 0.01), dist);
        rgb *= 1.0 - _ProofVignette.x * vig;
        c.rgb = saturate(rgb);
        return c;
    }

    fixed4 fragFog(v2f i) : SV_Target
    {
        float3 n;
        float d = SampleDepthNormal(i.uv, n);
        fixed4 c = tex2D(_MainTex, i.uv);
        if (d >= _ProjectionParams.z * 0.999) return c; // céu intacto
        float f = saturate((d - _ProofFogParams.x) / max(_ProofFogParams.y - _ProofFogParams.x, 0.01)) * _ProofFogParams.z;
        c.rgb = lerp(c.rgb, _ProofFogColor.rgb, f);
        return c;
    }

    fixed4 fragOutline(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float3 nC;
        float dC = SampleDepthNormal(i.uv, nC);
        if (dC >= _ProjectionParams.z * 0.999) return c;
        float2 o = _ProofTexel.xy * _ProofOutline.x;
        float2 offs[4] = { float2(o.x, 0), float2(-o.x, 0), float2(0, o.y), float2(0, -o.y) };
        float edge = 0.0;
        for (int k = 0; k < 4; k++)
        {
            float3 n;
            float d = SampleDepthNormal(i.uv + offs[k], n);
            float rel = abs(d - dC) / max(dC, 0.1);
            float de = smoothstep(_ProofOutline.y, _ProofOutline.y * 2.0, rel);
            float ne = smoothstep(_ProofOutline.z, _ProofOutline.z + 0.3, 1.0 - dot(n, nC));
            edge = max(edge, max(de, ne));
        }
        c.rgb = lerp(c.rgb, c.rgb * 0.2, edge * _ProofOutline.w);
        return c;
    }

    // Filtro de Kuwahara (4 quadrantes): escolhe a média do quadrante de menor variância de luminância.
    // Achata o detalhe em manchas, preservando as bordas fortes — efeito de pintura.
    fixed4 fragKuwahara(v2f i) : SV_Target
    {
        fixed4 original = tex2D(_MainTex, i.uv);
        int r = (int)_ProofPaint.x;
        float2 t = _ProofTexel.xy;
        float3 sumC[4] = { float3(0,0,0), float3(0,0,0), float3(0,0,0), float3(0,0,0) };
        float sumL[4] = { 0, 0, 0, 0 };
        float sumL2[4] = { 0, 0, 0, 0 };
        [loop] for (int y = -r; y <= r; y++)
        {
            [loop] for (int x = -r; x <= r; x++)
            {
                float3 c = tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * t, 0, 0)).rgb;
                float l = dot(c, float3(0.299, 0.587, 0.114));
                if (x <= 0 && y <= 0) { sumC[0] += c; sumL[0] += l; sumL2[0] += l * l; }
                if (x >= 0 && y <= 0) { sumC[1] += c; sumL[1] += l; sumL2[1] += l * l; }
                if (x <= 0 && y >= 0) { sumC[2] += c; sumL[2] += l; sumL2[2] += l * l; }
                if (x >= 0 && y >= 0) { sumC[3] += c; sumL[3] += l; sumL2[3] += l * l; }
            }
        }
        float n = (r + 1.0) * (r + 1.0);
        float best = 1e9;
        float3 result = original.rgb;
        for (int k = 0; k < 4; k++)
        {
            float mean = sumL[k] / n;
            float variance = sumL2[k] / n - mean * mean;
            if (variance < best) { best = variance; result = sumC[k] / n; }
        }
        original.rgb = lerp(original.rgb, result, _ProofPaint.y);
        return original;
    }

    fixed4 fragRamp(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float3 w = float3(0.299, 0.587, 0.114);
        float lum = dot(c.rgb, w);
        float3 ramp = lum < 0.5 ? lerp(_ProofRampShadow.rgb, _ProofRampMid.rgb, lum * 2.0)
                                : lerp(_ProofRampMid.rgb, _ProofRampLight.rgb, (lum - 0.5) * 2.0);
        ramp *= lum / max(dot(ramp, w), 1e-3); // mantém a luminância, troca só o matiz
        c.rgb = lerp(c.rgb, saturate(ramp), _ProofRamp.x);
        return c;
    }

    fixed4 fragBands(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
        float b = lum * _ProofBands.x;
        float level = (floor(b) + smoothstep(1.0 - max(_ProofBands.y, 0.01), 1.0, frac(b))) / _ProofBands.x;
        float scale = level / max(lum, 1e-3);
        c.rgb *= lerp(1.0, scale, _ProofBands.z);
        return c;
    }

    float Hash1(float2 p, float k)
    {
        return frac(sin(dot(p, float2(127.1, 311.7)) + k * 74.7) * 43758.5453);
    }



    fixed4 fragHalftone(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
        float thr = max(_ProofHalftone.y, 0.01);
        float d = saturate((thr - lum) / thr);              // 0 = claro, 1 = bem escuro
        float2 pix = floor(i.uv / _ProofTexel.xy) - _ProofDitherOff.xy;
        float cs = max(_ProofHalftone.x, 2.0);
        // grade de pontos girada 45°, alinhada à grade de pixels
        float2 r = float2(pix.x + pix.y, pix.x - pix.y) / 1.41421;
        float2 f = frac(r / cs) - 0.5;
        float dot_ = step(length(f), sqrt(d) * 0.62);        // raio cresce com a escuridão
        // hachura diagonal cruzada nas sombras mais profundas
        float h1 = step(frac((pix.x + pix.y) / (cs * 0.9)), 0.28) * step(0.55, d);
        float h2 = step(frac((pix.x - pix.y) / (cs * 0.9)), 0.28) * step(0.8, d);
        float hatch = saturate(h1 + h2) * _ProofHalftone.w;
        float m = saturate(max(dot_, hatch)) * _ProofHalftone.z * step(0.02, d);
        float3 ink = c.rgb * 0.3 + float3(0.01, 0.01, 0.03);
        c.rgb = lerp(c.rgb, ink, m);
        return c;
    }

    float Bayer2(float2 a) { a = floor(a); return frac(a.x * 0.5 + a.y * a.y * 0.75); }
    float Bayer8(float2 a) { return Bayer2(a * 0.25) * 0.0625 + Bayer2(a * 0.5) * 0.25 + Bayer2(a); }

    fixed4 fragDither(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float2 pix = floor(i.uv / _ProofTexel.xy) - _ProofDitherOff.xy;
        float2 cell = floor(pix / max(_ProofDither.y, 1.0));
        float b = Bayer8(cell) + 1.0 / 128.0;            // limiar ordenado 0..1
        float t = lerp(0.5, b, _ProofDither.z);
        float L = max(_ProofDither.x - 1.0, 1.0);
        float3 q = floor(c.rgb * L + t) / L;             // paleta limitada por canal
        float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
        float ql = floor(lum * L + t) / L;                // duas/poucas tintas (Obra Dinn)
        float3 mono = lerp(float3(0.07, 0.06, 0.09), float3(0.93, 0.88, 0.74), saturate(ql));
        c.rgb = lerp(saturate(q), mono, _ProofDither.w);
        return c;
    }

    // Alfa escrito pela grama e pelas flores (FOLIAGE_ALPHA em FoliageLighting.hlsl).
    float IsFoliage(float alpha) { return step(abs(alpha - 0.25), 0.03); }

    fixed4 fragInk(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float3 nC;
        float dC = SampleDepthNormal(i.uv, nC);
        if (dC >= _ProjectionParams.z * 0.999) return c;
        float2 pix = floor(i.uv / _ProofTexel.xy);
        float2 cell = floor(pix / 4.0);                 // traços em blocos de 4 px
        float frame = _ProofInkTime.x;
        float edge = 0.0;
        float foliage = IsFoliage(c.a);
        float2 dirs[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
        for (int k = 0; k < 4; k++)
        {
            float wob = 1.0 + (Hash1(cell, k + frame * 3.1) - 0.5) * 2.0 * _ProofInkTime.y;
            float2 o = round(dirs[k] * max(_ProofInk.x * wob, 1.0)) * _ProofTexel.xy; // sempre em pixels inteiros
            float3 n;
            float d = SampleDepthNormal(i.uv + o, n);
            float rel = abs(d - dC) / max(dC, 0.1);
            float de = smoothstep(_ProofInk.y, _ProofInk.y * 2.0, rel);
            float ne = smoothstep(_ProofInk.z, _ProofInk.z + 0.3, 1.0 - dot(n, nC));
            // Dobra do relevo coberta de capim dos dois lados não leva traço.
            float covered = foliage * IsFoliage(tex2Dlod(_MainTex, float4(i.uv + o, 0, 0)).a);
            edge = max(edge, max(de, ne) * (1.0 - covered));
        }
        float gap = Hash1(cell + 17.0, frame * 1.7);
        edge *= lerp(1.0, step(0.3, gap), _ProofInkTime.z); // falhas no traço
        float3 ink = c.rgb * 0.12 + float3(0.02, 0.015, 0.035);
        float3 inkLight = saturate(c.rgb * 1.9 + float3(0.05, 0.04, 0.09)); // contorno claro (luz de borda) à noite
        ink = lerp(ink, inkLight, _ProofInkFade.w);
        float fade = lerp(1.0, _ProofInkFade.z, smoothstep(_ProofInkFade.x, max(_ProofInkFade.y, _ProofInkFade.x + 0.01), dC)); // Sable: traço some com a distância
        c.rgb = lerp(c.rgb, ink, edge * _ProofInk.w * fade);
        return c;
    }

    // Tom nítido: comprime realces preservando o matiz (lampião continua âmbar, não branco) e aplica
    // contraste/sombras em espaço perceptual, para não esmagar nem lavar a noite.
    fixed4 fragTone(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float3 w = float3(0.2126, 0.7152, 0.0722);
        float3 rgb = max(IslandAir(c.rgb, i.uv), 0.0) * _ProofTone.x;
        float m = max(rgb.r, max(rgb.g, rgb.b));
        float knee = clamp(_ProofToneEx.y, 0.1, 0.95);
        if (m > knee) rgb *= (knee + (1.0 - knee) * (1.0 - exp(-(m - knee) / (1.0 - knee)))) / m;

        // só o que passa de 1 (vidro do lampião, janela acesa) clareia para um núcleo quente
        float hot = smoothstep(1.0, 2.2, m) * _ProofToneNight.y;
        rgb = lerp(rgb, float3(1.0, 0.93, 0.72), hot);

        float lum = dot(rgb, w);
        float g = sqrt(saturate(lum));
        float t = pow(g, lerp(1.0, 0.6, _ProofTone.w));              // abre as sombras sem somar cinza
        t = lerp(t, g, smoothstep(0.35, 0.85, g));                   // realces ficam onde estão
        float s = t * t * (3.0 - 2.0 * t);                           // curva em S: preto e branco fixos
        t = lerp(t, s, _ProofTone.y);
        rgb *= (t * t) / max(lum, 1e-4);

        float l2 = dot(rgb, w);
        float3 cool = rgb * float3(0.62, 0.92, 1.75);                // sombra fria, mesma luminância
        cool *= l2 / max(dot(cool, w), 1e-4);
        rgb = lerp(rgb, cool, _ProofToneNight.x * (1.0 - smoothstep(0.02, 0.22, l2)));
        rgb = max(lerp(l2.xxx, rgb, _ProofTone.z), 0.0);
        rgb *= float3(1.0 + _ProofToneEx.x * 0.12, 1.0, 1.0 - _ProofToneEx.x * 0.12);
        float m2 = max(rgb.r, max(rgb.g, rgb.b));
        rgb /= max(m2, 1.0);                                         // satura sem virar o matiz
        float vig = smoothstep(_ProofToneEx.w, _ProofToneEx.w + 0.7, length((i.uv - 0.5) * 2.0));
        c.rgb = rgb * (1.0 - _ProofToneEx.z * vig);
        return c;
    }

    // Nitidez de 1 px limitada à faixa dos vizinhos: define bordas sem halo claro.
    fixed4 fragSharpen(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float2 o = _ProofTexel.xy;
        float3 e = sqrt(saturate(c.rgb));
        float3 a = sqrt(saturate(tex2D(_MainTex, i.uv + float2(o.x, 0)).rgb));
        float3 b = sqrt(saturate(tex2D(_MainTex, i.uv - float2(o.x, 0)).rgb));
        float3 d = sqrt(saturate(tex2D(_MainTex, i.uv + float2(0, o.y)).rgb));
        float3 f = sqrt(saturate(tex2D(_MainTex, i.uv - float2(0, o.y)).rgb));
        float3 lo = min(e, min(min(a, b), min(d, f))) - _ProofSharpen.y;
        float3 hi = max(e, max(max(a, b), max(d, f))) + _ProofSharpen.y;
        float3 r = clamp(e + (e - (a + b + d + f) * 0.25) * _ProofSharpen.x, max(lo, 0.0), hi);
        c.rgb = r * r;
        return c;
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
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDownsample
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDofCompose
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragGrade
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFog
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragOutline
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragKuwahara
            #pragma target 3.5
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragRamp
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBands
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragInk
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDither
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragHalftone
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma target 3.5
            #pragma fragment fragTone
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragSharpen
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDofDown
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDofBlurH
            #pragma target 3.0
        ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDofBlurV
            #pragma target 3.0
        ENDCG }
    }
    Fallback Off
}
