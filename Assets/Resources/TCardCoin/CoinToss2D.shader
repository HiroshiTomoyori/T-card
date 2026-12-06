Shader "T-card/Coin Toss 2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Coin Face", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 local:TEXCOORD1; };
            sampler2D _MainTex;
            float4 _FaceRect, _PanelSize, _Pose, _Spin, _Appearance, _Edge;
            float4 _CoinTint, _EdgeDark, _EdgeLight, _EdgeHighlight, _ClipRect;
            float4 _ShadowPose, _ShadowAppearance, _ShadowColor;
            float _Tarot;
            float4 _TarotFlight, _Reflection, _ReflectionColor, _ExitLight, _ExitLightColor;
            float4 _ResultHighlight, _ResultHighlightColor;
            v2f vert(appdata v)
            {
                v2f o; o.local=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.color=v.color; o.uv=v.uv; return o;
            }
            float ellipse(float2 p, float2 r)
            {
                float d=length(p/max(r,float2(0.5,0.5)));
                float aa=max(fwidth(d),0.001);
                return 1-smoothstep(1-aa,1+aa,d);
            }
            // Straight-alpha foreground over background.
            float4 over(float4 a,float4 b)
            {
                float alpha=a.a+b.a*(1-a.a);
                return float4((a.rgb*a.a+b.rgb*b.a*(1-a.a))/max(alpha,0.00001),alpha);
            }
            float3 toCoin(float3 v,float c,float s,float cr,float sr)
            {
                float3 r=float3(cr*v.x+sr*v.y,-sr*v.x+cr*v.y,v.z);
                return float3(r.x,c*r.y+s*r.z,-s*r.y+c*r.z);
            }
            float lightBlob(float2 p,float2 radius)
            {
                float d=length(p/max(radius,float2(.05,.05)));
                return exp(-d*d*9)*.6+exp(-d*d*2.4)*.4;
            }
            float4 tarot(float2 panel,v2f i,out float3 emission)
            {
                float4 result=float4(0,0,0,saturate(_Appearance.w));
                float2 sh=(panel-_ShadowPose.xy)/max(_ShadowPose.zw,float2(1,1));
                float softness=_ShadowAppearance.y*(1+1.5*_ShadowAppearance.w);
                float shadow=exp(-dot(sh,sh)*1.6/max(.2,softness))*_ShadowAppearance.x;
                result=over(float4(_ShadowColor.rgb,shadow*_ShadowColor.a),result);
                float exit=saturate(_TarotFlight.z),collapse=smoothstep(0,max(.05,_ExitLight.z),exit);
                float camera=max(1,_TarotFlight.w);
                float projection=camera/max(1,camera+_TarotFlight.x);
                float2 projectedCenter=float2(216,462)+(_Pose.xy-float2(216,462))*projection;
                // This halo starts at exactly the result-label cue. It remains
                // behind the solid coin and contracts uniformly with its exit.
                float contraction=max(.001,pow(1-collapse,1.35));
                float resultLight=_ResultHighlight.x*(1-collapse)*_ResultHighlightColor.a;
                float resultRadius=_Pose.z*.5*projection*contraction;
                float radialDistance=length(panel-projectedCenter)-resultRadius;
                float haloSpread=max(.1,_ResultHighlight.w*projection);
                // Continuous optical falloff from the bright coin edge: no outer cutoff band.
                float haloDistance=max(0,radialDistance)/haloSpread;
                // A luminous contact edge and two continuous Gaussian tails.
                float haloGradient = .78*exp(-3.6*haloDistance*haloDistance)
                    + .22*exp(-1.25*haloDistance*haloDistance);
                float2 lightDirection = normalize(panel-projectedCenter+float2(.001,.001));
                float softbox = .76+.24*dot(lightDirection,normalize(float2(-.5,-.8)));
                float halo=haloGradient*smoothstep(-.5,.65,radialDistance)*softbox*resultLight*_ResultHighlight.z;
                // Independent emissive layer: no extra opacity over the background.
                // Added after ordinary compositing so the scene retains its detail.
                emission=_ResultHighlightColor.rgb*max(0,halo);
                // Reject the conservative projected bounding sphere before any
                // cylinder intersections or texture reads (important on phones).
                float bound=(_Pose.z*.5)*camera/max(1,camera+_TarotFlight.x-_Pose.z*.5)*1.15+4;
                if(collapse<.999&&length(panel-projectedCenter)<bound)
                {
                    float3 center=float3(_Pose.xy,_TarotFlight.x);
                    float cr=cos(_Spin.y),sr=sin(_Spin.y),c=cos(_TarotFlight.y),s=sin(_TarotFlight.y);
                    float3 origin=toCoin(float3(216,462,-camera)-center,c,s,cr,sr);
                    float3 ray=toCoin(float3(panel-float2(216,462),camera),c,s,cr,sr);
                    // Preserve the solid coin's proportions. The separate flare may
                    // stretch horizontally; the metal itself contracts uniformly.
                    float shrink=max(.001,pow(1-collapse,1.35));
                    float2 scale=float2(shrink,shrink);
                    origin.xy/=scale;ray.xy/=scale;
                    float radius=max(.5,_Pose.z*.5),thickness=max(.15,_Pose.z*_Edge.x);
                    float z=ray.z>0?-thickness*.5:thickness*.5;
                    float denom=abs(ray.z)<.00001?.00001:ray.z;
                    float capT=(z-origin.z)/denom;
                    float3 cap=origin+capT*ray;
                    float aa=max(.08,fwidth(length(cap.xy)));
                    float capAlpha=(1-smoothstep(radius-aa,radius+aa,length(cap.xy)))*step(0,capT);
                    // Ray/cylinder intersection gives real thickness at every pitch.
                    float A=dot(ray.xy,ray.xy),B=2*dot(origin.xy,ray.xy),C=dot(origin.xy,origin.xy)-radius*radius;
                    float disc=B*B-4*A*C;
                    float sideT=(-B-sqrt(max(0,disc)))/max(.00001,2*A);
                    float3 side=origin+sideT*ray;
                    float edgeAA=max(.03,fwidth(side.z));
                    float sideAlpha=(1-smoothstep(thickness*.5-edgeAA,thickness*.5+edgeAA,abs(side.z)))*step(0,disc)*step(0,sideT)*step(.00001,A);
                    float wall=saturate(side.z/max(.01,thickness)+.5);
                    float grooves=.5+.5*cos(atan2(side.y,side.x)*radius*6.28318/max(1,_Edge.y));
                    float3 metal=lerp(_EdgeDark.rgb,_EdgeLight.rgb,pow(saturate(sin(wall*UNITY_PI)),.7));
                    metal*=lerp(1,.82+.24*grooves,_Edge.z);
                    // Cylindrical relief and fine reeding remain visible edge-on.
                    float3 sideNormal=normalize(float3(side.xy/max(.5,radius),0));
                    float3 sideLight=normalize(toCoin(normalize(float3(-.45,-.65,-.6)),c,s,cr,sr));
                    float edgeDiffuse=saturate(dot(sideNormal,-sideLight));
                    metal*=.72+.65*edgeDiffuse;
                    float lip=pow(saturate(abs(side.z)/max(.01,thickness*.5)),12);
                    metal=lerp(metal,_EdgeHighlight.rgb,lip*(.2+.45*edgeDiffuse));
                    float4 body=float4((metal+_ResultHighlightColor.rgb*resultLight*_ResultHighlight.y*.22)*_CoinTint.rgb,sideAlpha*_CoinTint.a);
                    float2 facePoint=cap.xy/max(1,_Pose.z);
                    if(_Pose.w<0)facePoint.y=-facePoint.y;
                    float2 uv=float2(facePoint.x+.5,.5-facePoint.y);
                    float4 face=tex2D(_MainTex,_FaceRect.xy+saturate(uv)*_FaceRect.zw);
                    float luma=dot(face.rgb,float3(.2126,.7152,.0722));
                    face.rgb=lerp(luma.xxx,face.rgb,_Appearance.y)*_CoinTint.rgb*_Appearance.x;
                    float u=saturate(_ExitLight.w),travel=u*u*(3-2*u);
                    float2 direction=float2(.9063078,-.4226183);
                    float d=dot(facePoint-float2(-.575+1.15*travel,0),direction);
                    float broad=exp(-3*pow(d/max(.01,_Reflection.y),2));
                    float fill=exp(-2*pow(dot(facePoint-float2(-.214,0),direction)/.79,2));
                    float rim=pow(saturate(length(facePoint)*2),22);
                    float sheen=(.13*(.6+.4*sin(UNITY_PI*u))*broad+_Reflection.w*fill+_Reflection.z*rim*broad)*_Reflection.x;
                    face.rgb+=_ReflectionColor.rgb*sheen*(.4+.6*sqrt(max(0,luma)));
                    // A narrow rounded bevel catches the same softbox as the side.
                    float bevel=smoothstep(.955,.998,length(cap.xy)/radius);
                    float bevelLight=.45+.55*saturate(dot(normalize(cap.xy+float2(.0001,.0001)),normalize(float2(-.5,-.8))));
                    face.rgb=lerp(face.rgb,lerp(_EdgeLight.rgb,_EdgeHighlight.rgb,bevelLight),bevel*.65);
                    face.rgb=lerp(face.rgb,_ExitLightColor.rgb,collapse*.65);
                    // Result lighting is confined to the physical outside rim.
                    // The central engraving receives no added result exposure.
                    float resultRim=smoothstep(.952,.996,length(cap.xy)/radius);
                    face.rgb+=_ResultHighlightColor.rgb*resultLight*_ResultHighlight.y*.29*resultRim;
                    face.a*=capAlpha*_CoinTint.a;
                    // A visible cap is always in front of the side at this pixel.
                    body=over(face,body);
                    result=over(body,result);
                }
                if(exit>0)
                {
                    // Scale the whole exit light, including its vertical bloom and central spark.
                    float2 p=(panel-_Pose.xy)/max(.01,_ExitLight.x/100);
                    float attack=smoothstep(0,.23,exit),fade=pow(1-smoothstep(.31,1,exit),1.4);
                    float lengthScale=.2+1-pow(1-exit,3);
                    float glow=lightBlob(p,float2(100*lengthScale,2.8))*.82;
                    glow+=lightBlob(p,float2(74*lengthScale,9.6))*.45;
                    glow+=lightBlob(p,float2(11*lengthScale,4.8))*.85;
                    float alpha=saturate(glow*attack*fade*_ExitLight.y);
                    result=over(float4(_ExitLightColor.rgb,alpha*_ExitLightColor.a),result);
                }
                return result;
            }
            float4 frag(v2f i):SV_Target
            {
                float fit=max(0.0001,min(_PanelSize.x/432,_PanelSize.y/924));
                float2 panel=(i.uv-0.5)*_PanelSize.xy/fit;
                panel.y=-panel.y; panel+=float2(216,462);
                if(_Tarot>.5)
                {
                    float3 emission;
                    float4 color=tarot(panel,i,emission)*i.color;
                    // Premultiplied body + additive optical emission in one UI draw.
                    color.rgb=color.rgb*color.a+emission*i.color.rgb*i.color.a;
                    #ifdef UNITY_UI_CLIP_RECT
                    color*=UnityGet2DClipping(i.local.xy,_ClipRect);
                    #endif
                    #ifdef UNITY_UI_ALPHACLIP
                    clip(color.a-.001);
                    #endif
                    return color;
                }
                float4 result=float4(0,0,0,saturate(_Appearance.w));
                // The floor projection stays at the landing plane, independently of the airborne coin.
                float2 sh=(panel-_ShadowPose.xy)/max(_ShadowPose.zw,float2(1,1));
                float shadow=exp(-dot(sh,sh)*1.6/max(.2,_ShadowAppearance.y))*_ShadowAppearance.x;
                float2 contact=sh/float2(.8,.55);
                shadow+=exp(-dot(contact,contact)*2.5)*_ShadowAppearance.x*_ShadowAppearance.z*pow(1-_ShadowAppearance.w,3);
                result=over(float4(_ShadowColor.rgb,saturate(shadow)*_ShadowColor.a),result);
                float2 delta=panel-_Pose.xy;
                float cs=cos(_Spin.y),sn=sin(_Spin.y);
                // Match the approved raster preview's image rotation convention.
                float2 q=float2(cs*delta.x-sn*delta.y,sn*delta.x+cs*delta.y);
                float2 radius=float2(_Pose.z*0.5,max(0.5,_Pose.z*abs(_Pose.w)*0.5));
                float edge=_Pose.z*max(0,_Edge.x)*abs(_Spin.x);
                float side=_Spin.x>=0?1:-1;
                float nearest=clamp(q.y,min(0,side*edge),max(0,side*edge));
                float shell=ellipse(float2(q.x,q.y-nearest),radius);
                float faceMask=ellipse(q,radius);
                float ey=sqrt(saturate(1-pow(q.x/max(radius.x,0.5),2)))*radius.y;
                float wall=saturate((side*q.y-ey)/max(edge,0.001));
                float light=pow(saturate(sin(wall*UNITY_PI)),0.7);
                float3 edgeColor=lerp(_EdgeDark.rgb,_EdgeLight.rgb,light);
                float grooves=0.5+0.5*cos(q.x*UNITY_PI*2/max(1,_Edge.y));
                edgeColor*=lerp(1,0.65+0.45*grooves,saturate(_Edge.z));
                float bevel=1-smoothstep(0.3,1.1,abs(side*q.y-ey));
                edgeColor=lerp(edgeColor,_EdgeHighlight.rgb,bevel*0.55);
                result=over(float4(edgeColor*_CoinTint.rgb,shell*_CoinTint.a),result);
                float2 uv=float2(q.x/max(1,_Pose.z)+0.5,0.5-q.y/max(1,radius.y*2));
                float2 sampleUV=_FaceRect.xy+saturate(uv)*_FaceRect.zw;
                float4 face=tex2D(_MainTex,sampleUV);
                float luma=dot(face.rgb,float3(0.2126,0.7152,0.0722));
                face.rgb=lerp(luma.xxx,face.rgb,_Appearance.y)*_CoinTint.rgb*_Appearance.x*(0.76+0.24*abs(_Pose.w));
                float sheenCenter=0.3+0.25*sin(_Spin.w*3);
                float shine=exp(-pow((uv.x-sheenCenter)/0.15,2))*_Appearance.z;
                face.rgb=lerp(face.rgb,float3(1,0.92,0.73),shine);
                face.a*=faceMask*_CoinTint.a;
                result=over(face,result);
                result*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a-0.001);
                #endif
                result.rgb*=result.a;
                return result;
            }
            ENDCG
        }
    }
}
