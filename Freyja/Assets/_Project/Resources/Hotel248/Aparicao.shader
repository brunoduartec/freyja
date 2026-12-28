Shader "Freyja/Aparicao" {
 Properties { _MainTex("Albedo",2D)="white" {} _Color("Cor",Color)=(1,1,1,1) }
 SubShader {
  Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
  // A face de trás do xale e as pernas não atravessam a silhueta.
  Pass { ZWrite On ColorMask 0 }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Color;
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 v:TEXCOORD2;};
   v2f vert(appdata_base v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.v=WorldSpaceViewDir(v.vertex);
    o.uv=v.texcoord;
    return o;
   }
   float4 frag(v2f i):SV_Target {
    float3 n=normalize(i.n);
    float edge=pow(1-saturate(dot(n,normalize(i.v))),2);
    float tone=dot(tex2D(_MainTex,i.uv).rgb*_Color.rgb,float3(.25,.6,.15));
    float shade=.76+.24*n.y;
    float3 col=lerp(float3(.012,.069,.24),float3(.36,.84,1),saturate(tone*1.75))*shade;
    return float4(col+edge*float3(.28,1.2,1.7),.72+.27*edge);
   }
   ENDCG
  }
  Pass {
   // Só pelo CommandBuffer. Sem ele, o traço dos móveis de trás passa por cima do corpo.
   Name "Contorno"
   Tags { "LightMode"="Contorno" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION;float depth:TEXCOORD0;};
   v2f vert(appdata_base v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.depth=COMPUTE_DEPTH_01;
    return o;
   }
   // Uma normal só: o traço contorna a silhueta, não cada dobra.
   float4 frag(v2f i):SV_Target { return EncodeDepthNormal(i.depth,float3(0,0,1)); }
   ENDCG
  }
 }
}
