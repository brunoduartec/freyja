#ifndef FREYJA_FOLIAGE_LIGHTING_INCLUDED
#define FREYJA_FOLIAGE_LIGHTING_INCLUDED

// Marca a vegetação para o contorno de tinta (CaisVisualProof), que só conhece o relevo por baixo dela.
#define FOLIAGE_ALPHA 0.25

// Luz da vegetação instanciada: sol, ambiente em três faixas e até quatro luzes pontuais escolhidas em CoastalGrass.
float4 _FreyjaGrassLightPositionRange[4];
half4 _FreyjaGrassLightColor[4];
int _FreyjaGrassLightCount;
half4 _FreyjaGrassAmbientSky;
half4 _FreyjaGrassAmbientEquator;
half4 _FreyjaGrassAmbientGround;

half BladeLighting(half3 normal, half3 lightDir, half3 viewDir, half translucency)
{
    half incidence = dot(normal, lightDir);
    half backlight = saturate(-dot(lightDir, viewDir));
    return saturate(incidence) + saturate(-incidence) * backlight * backlight * translucency;
}

half3 AmbientLighting(half3 normal)
{
    if (_FreyjaGrassAmbientSky.w > 0)
    {
        half3 pole = normal.y >= 0 ? _FreyjaGrassAmbientSky.rgb : _FreyjaGrassAmbientGround.rgb;
        return lerp(_FreyjaGrassAmbientEquator.rgb, pole, abs(normal.y));
    }

    return max(ShadeSH9(half4(normal, 1)), 0);
}

half3 FoliageLighting(float3 world, half3 normal, half shadow, half translucency)
{
    half3 viewDir = normalize(_WorldSpaceCameraPos - world);
    half3 lighting = AmbientLighting(normal);
    lighting += _LightColor0.rgb * (shadow * BladeLighting(normal, _WorldSpaceLightPos0.xyz, viewDir, translucency));

    for (int index = 0; index < min(_FreyjaGrassLightCount, 4); index++)
    {
        float4 source = _FreyjaGrassLightPositionRange[index];
        float3 toLight = source.xyz - world;
        float distanceSquared = dot(toLight, toLight);
        half rangeFade = saturate(1 - distanceSquared / max(source.w * source.w, 0.0001));
        half attenuation = rangeFade * rangeFade / (1 + distanceSquared);
        half3 lightDirection = toLight * rsqrt(max(distanceSquared, 0.0001));
        lighting += _FreyjaGrassLightColor[index].rgb
            * (attenuation * BladeLighting(normal, lightDirection, viewDir, translucency));
    }
    return lighting;
}

// Manchas largas no campo: do verde fresco ao capim dourado de sol.
half3 FoliagePatch(float2 root)
{
    float wave = sin(root.x * 0.31 + 1.7 * sin(root.y * 0.17)) + sin(root.y * 0.37 + 1.3 * sin(root.x * 0.23 + 2.1));
    return lerp(half3(0.88, 1.03, 0.86), half3(1.22, 1.10, 0.84), smoothstep(-1.3, 1.5, wave));
}

#endif
