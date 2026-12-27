Shader "Freyja/Mare" {
 Properties { _Guia("Guia",Vector)=(0,0,0,0) }
 SubShader {
  Tags { "Queue"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Guia;
   struct v2f {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
   v2f vert(appdata_base v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   float4 frag(v2f i):SV_Target {
    float2 d=i.world.xz-_Guia.xz;
    float t=_Time.y;
    float k=sin(d.y*58+sin(d.x*11+t)*2+sin(d.y*132-t));
    float m=saturate(1-length(d*float2(1.85,.47)));
    return float4(.1,.63,1,m*m*(.47+.31*k)*_Guia.w);
   }
   ENDCG
  }
 }
}
