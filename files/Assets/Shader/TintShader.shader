// RETRY port: re-implemented (AssetRipper exported only a placeholder for the original compiled shader).
Shader "Retry/TintShader" {
Properties {
 _MainTex ("Base (RGB)", 2D) = "white" {}
 _TintColor ("Tint color", Color) = (0,0,0,0)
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
  fixed4 _TintColor;
  struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
  struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR;  };
  v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color;  return o; }
  fixed4 frag (v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv) * i.color; c.rgb = lerp(c.rgb, _TintColor.rgb, _TintColor.a); return c; }
  ENDCG
 }
}
Fallback Off
}
