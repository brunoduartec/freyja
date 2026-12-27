// Fumaça das chaminés e vapor das panelas (spec 242). Tufos opacos que nascem na boca, sobem com o vento e encolhem até sumir.
// Cada tufo sabe quando nasceu: ligar e desligar só muda os que ainda vão nascer.
Shader "Freyja/Fumaca"
{
    Properties
    {
        _Light ("Topo", Color) = (1, 0.93, 0.80, 1)
        _Shade ("Sombra", Color) = (0.70, 0.61, 0.73, 1)
        _Life ("Vida do tufo (s)", Float) = 6
        _Rise ("Altura (m)", Float) = 3.4
        _Drift ("Arrasto do vento (m)", Float) = 2.6
        _Size ("Raio do tufo (m)", Float) = 0.58
        _Least ("Menor tufo (m)", Float) = 0.045
        _Blow ("Vendaval próprio (m, na vida do tufo)", Vector) = (0, 0, 0, 0)
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "UnityLightingCommon.cginc"
    #pragma target 3.0
    #pragma multi_compile_instancing

    static const float FadeIn = 1.2, FadeOut = 1.6;
    fixed4 _Light, _Shade;
    float _Life, _Rise, _Drift, _Size, _Least;
    float4 _Blow;
    float4 _FreyjaWind, _FreyjaWindGust;
    float4 _FumacaNilo; // centro do corpo e raio que fica livre à frente dele

    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Fluxo) // início, fim, volume, semente
    UNITY_INSTANCING_BUFFER_END(Props)

    struct appdata
    {
        float3 vertex : POSITION;
        float2 puff : TEXCOORD0; // índice e total
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float3 Random(float2 p)
    {
        float3 q = frac(p.xyx * float3(.1031, .1030, .0973));
        q += dot(q, q.yzx + 33.33);
        return frac((q.xxy + q.yzz) * q.zyx);
    }

    // Tufos entre a câmera e Nilo encolhem: a fumaça nunca passa na frente dele nem de quem conversa com ele.
    float ClearOfPlayer(float3 center, float radius)
    {
        if (_FumacaNilo.w <= 0) return 1;
        float3 toward = unity_OrthoParams.w > .5 ? -UNITY_MATRIX_V[2].xyz : normalize(_FumacaNilo.xyz - _WorldSpaceCameraPos);
        float3 offset = center - _FumacaNilo.xyz;
        float along = dot(offset, toward);
        float apart = length(offset - toward * along) - radius;
        return max(smoothstep(0, .8, along), smoothstep(_FumacaNilo.w, _FumacaNilo.w + 1, apart));
    }

    float3 Puff(appdata v, out float3 normal, out float age)
    {
        float4 flow = UNITY_ACCESS_INSTANCED_PROP(Props, _Fluxo);
        float cycle = _Time.y / _Life + v.puff.x / v.puff.y + flow.w;
        float turn = floor(cycle);
        age = cycle - turn;
        float born = _Time.y - age * _Life;
        float3 chance = Random(float2(v.puff.x + 1.7, fmod(turn, 289) + flow.w * 31));
        float emitted = saturate((born - flow.x) / FadeIn) * saturate((flow.y - born) / FadeOut);

        float radius = _Size * flow.z * lerp(.55, 1.2, chance.x) * sqrt(emitted)
            * (.24 + .76 * smoothstep(0, .5, age)) * (1 - smoothstep(.5, 1, age));
        float3 center = unity_ObjectToWorld._m03_m13_m23;
        center.y += _Rise * lerp(.7, 1, flow.z) * age * (1.45 - .45 * age);
        float gust = 1 + .3 * sin(_FreyjaWind.w - age * 2.4) * _FreyjaWindGust.y;
        center.xz += _FreyjaWind.xy * _FreyjaWind.z * _Drift * gust * age * age;
        center += _Blow.xyz * age * (.6 + .4 * age);
        float sway = 6.2832 * (chance.y + age * .7);
        float2 aside = float2(sin(sway), cos(sway)) * .95 * _Size * age * flow.z;
        center.xz += aside;

        radius *= ClearOfPlayer(center, radius);
        radius *= step(_Least, radius); // tufo menor que isso vira um pixel solto
        float3 offset = v.vertex * lerp(float3(1.1, .78, 1.1), float3(.95, 1, .95), chance.z) * radius;
        // A luz vê a coluna inteira além do tufo, e a borda do tom ondula: massa de nuvem, não bolas.
        normal = v.vertex + float3(aside.x + offset.x, 0, aside.y + offset.z) / _Size * .8;
        normal.y += .16 * sin(dot(v.vertex, float3(5.3, 2.1, 4.7)) + chance.x * 20);
        return center + offset;
    }
    ENDCG

    SubShader
    {
        // Fora da substituição de normais: ela desenharia os tufos parados. Quem as desenha é ChimneySmoke.
        Tags { "RenderType" = "Fumaca" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float age : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityWorldToClipPos(Puff(v, o.normal, o.age));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Mesmos dois degraus de tom das nuvens, com a luz do lado do sol ou da lua.
                float3 lamp = _WorldSpaceLightPos0.xyz * (_WorldSpaceLightPos0.y < 0 ? -1 : 1);
                float lit = dot(normalize(i.normal), normalize(float3(lamp.x * .7, .75 + lamp.y * .6, lamp.z * .7))) * .5 + .5;
                float tone = .5 * smoothstep(.40, .46, lit) + .5 * smoothstep(.70, .76, lit);
                tone *= lerp(.55, 1, smoothstep(.02, .3, i.age));
                // Com o sol baixo, acompanha a penumbra da ilha.
                float day = saturate(dot(_LightColor0.rgb, float3(.3, .6, .1)));
                return fixed4(lerp(_Shade.rgb, _Light.rgb, tone) * lerp(.62, 1, day), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(appdata v) : SV_POSITION
            {
                float3 normal; float age;
                UNITY_SETUP_INSTANCE_ID(v);
                return UnityWorldToClipPos(Puff(v, normal, age));
            }

            fixed4 frag() : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            // Só pelo CommandBuffer: a iluminação comum não conhece este LightMode.
            Name "Contorno"
            Tags { "LightMode" = "Contorno" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 normal; float age;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world = Puff(v, normal, age);
                o.pos = UnityWorldToClipPos(world);
                o.depth = -mul(UNITY_MATRIX_V, float4(world, 1)).z * _ProjectionParams.w;
                return o;
            }

            // Uma normal só: o traço contorna a fumaça inteira, não cada tufo.
            float4 frag(v2f i) : SV_Target { return EncodeDepthNormal(i.depth, float3(0, 0, 1)); }
            ENDCG
        }
    }
}
