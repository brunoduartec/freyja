// Camadas da cena para o desenho a tinta do mapa (spec 241): direção da face e tipo; distância, objeto e claridade.
Shader "Hidden/Freyja/MapaCamadas"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Color ("Cor", Color) = (1, 1, 1, 1)
        _Cutoff ("Corte", Float) = 0
    }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Color;
            float _Cutoff, _MapKind, _MapObject;
            float3 _MapForward;

            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float2 uv : TEXCOORD1; float3 world : TEXCOORD2; };
            struct Layers { float4 surface : SV_Target0; float4 depth : SV_Target1; };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }

            Layers frag(Varyings input)
            {
                float4 albedo = tex2D(_MainTex, input.uv);
                clip(albedo.a - _Cutoff);
                float3 normal = normalize(input.normal);
                // Folhas e panos têm duas faces: vale a que a câmera do mapa vê.
                normal *= dot(normal, _MapForward) > 0 ? -1 : 1;
                Layers output;
                output.surface = float4(normal, _MapKind);
                output.depth = float4(dot(input.world, _MapForward), _MapObject, Luminance(albedo.rgb * _Color.rgb), 1);
                return output;
            }
            ENDCG
        }
    }
}
