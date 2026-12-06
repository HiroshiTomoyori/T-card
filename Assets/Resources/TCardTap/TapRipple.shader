Shader "TCard/UI/Tap Ripple Premultiplied"
{
    Properties { [PerRendererData] _MainTex ("AE Frames", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            sampler2D _MainTex;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
            float4 frag(v2f i):SV_Target
            {
                float4 texel=tex2D(_MainTex,i.uv);
                // AE's native PNG API writes RGB premultiplied in the working gamma space.
                float3 rgb=texel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=LinearToGammaSpace(rgb);
                #endif
                rgb=saturate(rgb/max(texel.a,.0001));
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=GammaToLinearSpace(rgb);
                #endif
                float alpha=texel.a*i.color.a;
                return float4(rgb*i.color.rgb*alpha,alpha);
            }
            ENDCG
        }
    }
}
