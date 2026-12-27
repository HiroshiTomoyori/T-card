Shader "T-card/UI/Preparation Icon"
{
 Properties{[PerRendererData] _MainTex("UI",2D)="white"{} _Ink("Ink",Color)=(.91,.8,.55,1) _Background("Background",Color)=(.2,.18,.145,1) _Pulse("Pulse",Float)=1}
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass{
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _Ink,_Background;float _Pulse;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float segment(float2 p,float2 a,float2 b){float2 d=b-a;return length(p-a-d*saturate(dot(p-a,d)/dot(d,d)));}
   float4 frag(v2f i):SV_Target{
    float2 p=i.uv;float aa=max(fwidth(length(p)),.0001);float disc=1-smoothstep(.97-aa,.97+aa,length(p));
    float rim=smoothstep(.87-aa,.87+aa,length(p));
    float2 q=float2(abs(p.x),p.y);
    float d=min(segment(q,float2(0,.467),float2(.333,.467)),segment(q,float2(0,-.467),float2(.333,-.467)));
    d=min(d,segment(q,float2(.333,.467),float2(.267,.20)));
    d=min(d,segment(q,float2(.267,-.20),float2(.333,-.467)));
    d=min(d,segment(p,float2(-.267,.20),float2(.267,-.20)));
    d=min(d,segment(p,float2(.267,.20),float2(-.267,-.20)));
    float stroke=1-smoothstep(.041-aa,.041+aa,d);
    float sand=(1-smoothstep(.066-aa,.066+aa,segment(p,float2(-.187,-.333),float2(.187,-.333))))*_Pulse;
    float ink=max(rim,max(stroke,sand));return float4(lerp(_Background.rgb,_Ink.rgb,ink),lerp(_Background.a,_Ink.a,ink)*disc*i.color.a);
   }
   ENDCG
  }
 }
}
