// RETRY port: re-implemented (AssetRipper exported only a placeholder for the original compiled shader).
Shader "Somian/Unlit/Transparent" {
Properties {
 _Color ("Main Color (A=Opacity)", Color) = (1,1,1,1)
 _MainTex ("Base (A=Opacity)", 2D) = "" {}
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
  fixed4 _Color;
  struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
  struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR;  };
  v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color;  return o; }
  fixed4 frag (v2f i) : SV_Target { return tex2D(_MainTex, i.uv) * _Color; }
  ENDCG
 }
}
Fallback Off
}
