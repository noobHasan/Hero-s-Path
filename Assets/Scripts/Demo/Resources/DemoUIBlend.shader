Shader "Hidden/DemoUIBlend" { Properties { _MainTex ("t", 2D) = "black" {} } SubShader { ZTest Always ZWrite Off Cull Off Blend One OneMinusSrcAlpha
Pass { HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex; struct v2f { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
v2f vert(appdata_img v){ v2f o; o.p=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord; return o; }
float4 frag(v2f i):SV_Target { return tex2D(_MainTex,i.uv); }
ENDHLSL } } }
