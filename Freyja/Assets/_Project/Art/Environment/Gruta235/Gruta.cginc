// Dados globais escritos por GrutaDaMina.cs a cada quadro.
#ifndef FREYJA_GRUTA
#define FREYJA_GRUTA
#define GRUTA_LUZES 24
float4 _GrutaPos[GRUTA_LUZES];   // xyz posição, w alcance
float4 _GrutaCor[GRUTA_LUZES];   // rgb cor x força, w nível
float _GrutaQuantas;
float4 _GrutaNivel;              // x opacidade do nível das escoras, y do nível do lago
float4 _GrutaAgua;               // x altura da água, y altura em que o teto escurece
float4 _GrutaAmbiente1, _GrutaAmbiente2;
float4 _GrutaJogador;            // xyz peito, w raio do recorte
float4 _GrutaPulso;              // x força da pulsação dos veios
float4 _GrutaCaustica;
float4 _GrutaMapa;               // xy canto, zw 1/tamanho
float4 _GrutaQueda;              // xyz base da cascata
float _GrutaEspelho;             // 1 na câmera do reflexo
sampler2D _GrutaMapaLago;

float GrutaBayer(float2 px)
{
    int2 q = int2(px) & 3;
    const float m[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
    return (m[q.y * 4 + q.x] + .5) / 16;
}

void GrutaRecorte(float3 p, float2 px, float level)
{
    float shown = level < .5 ? 1 : level < 1.5 ? _GrutaNivel.x : _GrutaNivel.y;
    float dither = GrutaBayer(px);
    clip(shown - dither);
    if (_GrutaEspelho > .5) { clip(p.y - _GrutaAgua.x - .01); return; }
    // Janela em volta do jogador para o que está entre ele e a câmera.
    if (p.y > _GrutaJogador.y - .55)
    {
        float3 v = mul(UNITY_MATRIX_V, float4(p, 1)).xyz, j = mul(UNITY_MATRIX_V, float4(_GrutaJogador.xyz, 1)).xyz;
        float2 d = (v.xy - j.xy) / float2(1, 1.25);
        if (v.z > j.z + .45) clip(length(d) / max(.01, _GrutaJogador.w) - .72 - dither * .5);
    }
}

float3 GrutaLuz(float3 p, float3 n, float level, float wet)
{
    float3 view = UNITY_MATRIX_V[2].xyz;
    float up = n.y * .5 + .5;
    float3 ambient = level > 1.5 || (level < .5 && p.y < _GrutaAgua.y - 1.6) ? _GrutaAmbiente2.rgb : _GrutaAmbiente1.rgb;
    float3 sum = ambient * lerp(.55, 1.15, up);
    for (int i = 0; i < (int)_GrutaQuantas; i++)
    {
        float3 d = _GrutaPos[i].xyz - p;
        float r = length(d) / _GrutaPos[i].w;
        if (r >= 1) continue;
        float fall = 1 - r * r;
        fall *= fall;
        float3 l = normalize(d);
        float lambert = saturate(dot(n, l) * .72 + .28);
        float shine = wet * pow(saturate(dot(n, normalize(l + view))), 22);
        sum += _GrutaCor[i].rgb * fall * (lambert + shine * 1.6);
    }
    return sum;
}

float GrutaMargem(float2 xz)
{
    float2 uv = (xz - _GrutaMapa.xy) * _GrutaMapa.zw;
    if (any(uv < 0) || any(uv > 1)) return -1;
    return tex2Dlod(_GrutaMapaLago, float4(uv, 0, 0)).r;
}

// Rede de luz do fundo raso, em pixels de 8 cm.
float GrutaCaustica(float2 p)
{
    p = floor(p * 12) / 12;
    float2 q = p * 1.5, i = q;
    float t = _Time.y * .45, c = 1;
    for (int k = 0; k < 3; k++)
    {
        float s = t * (1 - .35 / (k + 1)) + k * 2.1;
        i = q + float2(cos(s - i.x) + sin(s + i.y), sin(s - i.y) + cos(s + i.x));
        c += 1 / length(float2(q.x / (sin(i.x + s) / .055), q.y / (cos(i.y + s) / .055)) + .0001) * .05;
    }
    float web = abs(sin(i.x * 1.3) * cos(i.y * 1.3));
    return smoothstep(.12, .0, web) + smoothstep(.34, .05, web) * .35;
}
#endif
