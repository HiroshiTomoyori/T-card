Shader "T-card/UI/Act Badge Glow"
{
    Properties
    {
        [PerRendererData] _MainTex ("AE halo", 2D) = "white" {}
        _GlowColor ("Glow tint", Color) = (.686275,0,0,1)
        _Breath ("Breathing phase", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            sampler2D _MainTex;
            float4 _GlowColor;
            float _Breath;
            Output vert(Input v)
            {
                Output o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;
            }
            float4 frag(Output i):SV_Target
            {
                // Keep breathing broad at rest, with a restrained peak footprint.
                float spread=lerp(.84,.94,saturate(_Breath));
                float2 uv=(i.uv-.5)/spread+.5;
                // Blur the baked silhouette before shaping the falloff, so its outline
                // cannot become a solid contour at the brightest breathing phase.
                float2 stepUV=float2(.018,.018);
                float halo=tex2D(_MainTex,uv).a * .25;
                halo+=(tex2D(_MainTex,uv+float2(stepUV.x,0)).a
                     + tex2D(_MainTex,uv-float2(stepUV.x,0)).a
                     + tex2D(_MainTex,uv+float2(0,stepUV.y)).a
                     + tex2D(_MainTex,uv-float2(0,stepUV.y)).a) * .125;
                halo+=(tex2D(_MainTex,uv+stepUV).a
                     + tex2D(_MainTex,uv-stepUV).a
                     + tex2D(_MainTex,uv+float2(stepUV.x,-stepUV.y)).a
                     + tex2D(_MainTex,uv+float2(-stepUV.x,stepUV.y)).a) * .0625;
                // Fade spatially from a dense inner red into a long, faint outer tail.
                // Both value and slope reach zero, including at maximum intensity.
                float radius=length((uv-.5)*float2(1.0,1.04));
                float feather=1.0-smoothstep(.075,.24,radius);
                float falloff=saturate(halo*1.6)*pow(feather,2.5);
                float opacity=saturate(falloff * _GlowColor.a * i.color.a);
                return float4(_GlowColor.rgb * opacity * i.color.rgb, opacity);
            }
            ENDCG
        }
    }
}
