// RETRY port: re-implemented (AssetRipper exported only a placeholder for the original compiled shader).
Shader "Custom/BackdropShader" {
Properties {
 _MainTex ("Base (RGB)", 2D) = "white" {}
 _Speed ("Scroll speed", Vector) = (1,1,0,0)
}
SubShader {
 Tags { "Queue"="Background" "RenderType"="Opaque" }
 ZWrite Off Cull Off Lighting Off
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex; float4 _MainTex_ST;
  float4 _Speed;
  struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
  struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR;  };
  v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color;  return o; }
  fixed4 frag (v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv + _Time.y * _Speed.xy); c.a = 1; return c; }
  ENDCG
 }
}
Fallback Off
}
