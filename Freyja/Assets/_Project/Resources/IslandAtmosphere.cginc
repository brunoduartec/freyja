#ifndef FREYJA_ISLAND_ATMOSPHERE
#define FREYJA_ISLAND_ATMOSPHERE

float4 _FreyjaWeather; // dawn mist, direct shafts, highlights, rock detail
float4 _FreyjaSunbeam;
float3 _FreyjaMist;
float4 _FreyjaCrown;
float4 _FreyjaTerrain, _FreyjaRelief;
sampler2D _FreyjaHeights;
UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
float4x4 _ProofCameraToWorld;

// Low-frequency facets on three planes, anchored to the coast instead of the camera.
float RockGrain(float2 p)
{
    float2 cell = floor(p * float2(3, 7));
    float3 h = frac(cell.xyx * float3(.1031,.1030,.0973));
    h += dot(h, h.yzx + 33.33);
    return frac((h.x + h.y) * h.z) - .5;
}

float RockDetail(float3 p, float3 n)
{
    if (p.y < .05 || p.y > 4 || abs(n.y) > .78) return 1;
    float2 uv = (p.xz - _FreyjaTerrain.xy) * _FreyjaTerrain.zw;
    if (any(uv < 0) || any(uv > 1)) return 1;
    float ground = _FreyjaRelief.x + _FreyjaRelief.y * UnpackHeightmap(tex2Dlod(_FreyjaHeights, float4(uv,0,0)));
    float shore = (1 - smoothstep(.05,.24,abs(ground-p.y))) * (1 - smoothstep(2,4,p.y));
    float3 weight = n*n;
    weight *= weight;
    float3 grain = float3(RockGrain(p.zy), RockGrain(p.xz), RockGrain(p.xy));
    return 1 + .24 * shore * (1 - smoothstep(.48,.78,abs(n.y))) * dot(grain,weight) / max(.001,dot(weight,1));
}

// Integrate narrow shafts emerging through gaps in a crown. The camera ray stops
// at the first opaque surface, so a wall in front of a shaft hides it.
float Shaft(float3 eye, float3 ray, float distance, float3 source, float width)
{
    float3 light = _FreyjaSunbeam.xyz;
    float3 across = cross(ray, light);
    float denom = max(.001, dot(across,across));
    float3 offset = source - eye;
    float along = dot(cross(offset,light),across) / denom;
    float fall = dot(cross(ray,offset),across) / denom;
    float r = width * (1 + .09 * max(fall,0));
    float separation = abs(dot(offset,across)) * rsqrt(denom);
    float visible = smoothstep(-r,r,distance-along) * smoothstep(0,.7,along);
    float span = smoothstep(.1,1,fall) * (1 - smoothstep(3,8,fall));
    return visible * span * (1 - smoothstep(0,r,separation)) * smoothstep(.01,.15,denom);
}

// The sea is transparent and writes no depth. Walk back from what is behind it to its
// surface, so the open sea gets the same mist as the water over the seabed.
float2 MistPoint(float3 p, float3 view, float d)
{
    float3 ray = mul((float3x3)_ProofCameraToWorld, lerp(view / max(d,.001), float3(0,0,-1), _ProofView.z));
    float back = p.y < 0 && ray.y < -.0001 ? p.y / ray.y : 0;
    return float2(max(0, p.y), d - back);
}

float3 IslandAir(float3 color, float2 uv)
{
    if (_FreyjaWeather.x + _FreyjaWeather.y + _FreyjaWeather.w <= 0) return color;
    // The built-in depth-normal replacement pass can omit instanced terrain.
    // Reconstruct both slope and position from the same opaque depth as the sea.
    float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
    float d = LinearEyeDepth(raw);
    #if defined(UNITY_REVERSED_Z)
        raw = 1 - raw;
    #endif
    d = lerp(d,lerp(_ProjectionParams.y,_ProjectionParams.z,raw),_ProofView.z);
    float3 view = ViewPos(uv,d);
    float3 p = mul(_ProofCameraToWorld,float4(view,1)).xyz;
    float3 normal = normalize(cross(ddx(p),ddy(p)) + float3(0,1e-8,0));
    bool open = d >= _ProjectionParams.z * .999;
    if (_FreyjaWeather.x > 0 && (!open || p.y < 0))
    {
        float2 mist = MistPoint(p,view,d); // height, distance
        float low = 1 - smoothstep(.1,3.8,mist.x);
        float range = smoothstep(lerp(4,16,_ProofView.z),lerp(28,31,_ProofView.z),mist.y);
        color = lerp(color,_FreyjaMist,low * range * _FreyjaWeather.x);
    }
    if (open) return color;
    if (_FreyjaWeather.w > 0) color *= RockDetail(p,normal);
    if (_FreyjaWeather.y > 0 && _FreyjaCrown.w > 0)
    {
        float3 ray = lerp(normalize(view),float3(0,0,-1),_ProofView.z);
        ray = mul((float3x3)_ProofCameraToWorld,ray);
        float distance = lerp(length(view),d,_ProofView.z);
        float3 eye = p - ray * distance;
        float3 center = _FreyjaCrown.xyz;
        float3 across = normalize(cross(float3(0,1,0),_FreyjaSunbeam.xyz)) * _FreyjaCrown.w;
        float shafts = Shaft(eye,ray,distance,center + across*.41,.32)
                     + Shaft(eye,ray,distance,center + across*.12,.11)*.72
                     + Shaft(eye,ray,distance,center - across*.57,.19)*.6;
        color += shafts * _FreyjaWeather.y * .078 * float3(1,_FreyjaSunbeam.w,.58);
    }
    return color;
}
#endif
