// RETRY port: re-implemented (AssetRipper exported only a placeholder for the original compiled shader).
Shader "Custom/FlightPath" {
Properties {
 _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
 _Speed ("Scroll speed", Float) = 1
 _TintColor ("Tint color", Color) = (1,1,1,1)
 _PlanePos ("Plane position", Vector) = (0,0,0,0)
 _Radius ("Radius around plane", Float) = 1
}
SubShader {
 Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
 ZWrite Off Cull Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex; float4 _MainTex_ST;
  float _Speed; fixed4 _TintColor; float4 _PlanePos; float _Radius;
  struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
  struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 wpos : TEXCOORD1; };
  v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color; o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
  fixed4 frag (v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv + float2(-_Time.y * _Speed, 0)) * _TintColor * i.color; float d = distance(i.wpos.xy, _PlanePos.xy); c.a *= saturate(d / max(_Radius, 0.0001)); return c; }
  ENDCG
 }
}
Fallback Off
}
