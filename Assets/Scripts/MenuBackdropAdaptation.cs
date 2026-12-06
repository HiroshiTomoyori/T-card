using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Samples only the menu background sprite, never the composited UI or match video.
// A small whole-image sample finds the most frequently used palette colors.
internal sealed class MenuBackdropAdaptation : IDisposable
{
    public Color RimColor { get; private set; } = Color.white;
    public Color Tint { get; private set; } = Color.white;
    public float Opacity { get; private set; }
    public float Shadow { get; private set; } = 1;
    public float Rim { get; private set; } = 1;
    public float Blur { get; private set; } = 1;
    Color desiredTint=Color.white;
    float desiredOpacity, desiredShadow=1, desiredRim=1, desiredBlur=1;
    float nextSample;
    Material sampler;
    RenderTexture sample;
    AsyncGPUReadbackRequest request;
    bool pending, disposed;
    readonly int[] counts=new int[512];
    readonly Vector3[] sums=new Vector3[512];
    readonly Vector3[] selected=new Vector3[5];
    public Color Palette { get; private set; } = Color.white;
    public int PaletteColorCount { get; private set; }
    public int EligiblePixelCount { get; private set; }
    public MenuBackdropAdaptation(int index){nextSample=Time.unscaledTime+index*.07f;}
    public void Update(Image panel,MenuParchmentSettings settings)
    {
        if(disposed)return;
        if(pending&&request.done)
        {
            pending=false;
            if(!request.hasError&&settings.adaptToBackground)
            {
                var data=request.GetData<Color32>();
                Array.Clear(counts,0,counts.Length);Array.Clear(sums,0,sums.Length);
                float mean=0,square=0;EligiblePixelCount=0;
                for(int i=0;i<data.Length;i++)
                {
                    Color c=data[i];Vector3 rgb=new Vector3(c.r,c.g,c.b);
                    // Readability still measures the entire image, including dark areas.
                    float l=c.r*.2126f+c.g*.7152f+c.b*.0722f;mean+=l;square+=l*l;
                    Color.RGBToHSV(c,out _,out float saturation,out float brightness);
                    // Filter BEFORE counting occupancy: black, near-black and gray
                    // can never win a palette slot or dilute the color average.
                    if(brightness<=Mathf.Max(.01f,settings.paletteMinimumBrightness)||
                       saturation<=Mathf.Max(.01f,settings.paletteMinimumSaturation))continue;
                    EligiblePixelCount++;
                    int bin=(Mathf.Min(7,data[i].r/32)<<6)|(Mathf.Min(7,data[i].g/32)<<3)|Mathf.Min(7,data[i].b/32);
                    counts[bin]++;sums[bin]+=rgb;
                }
                if(data.Length>0)
                {
                    // Select up to five frequent, distinct colors. Average their
                    // actual RGB values by coverage; never normalize dark hues to red.
                    Vector3 palette=Vector3.zero;int coverage=0;PaletteColorCount=0;
                    for(int rank=0;rank<selected.Length;rank++)
                    {
                        int best=-1;
                        for(int bin=0;bin<counts.Length;bin++)
                        {
                            if(counts[bin]<Mathf.Max(2,EligiblePixelCount/200))continue;
                            Vector3 color=sums[bin]/counts[bin];bool distinct=true;
                            for(int k=0;k<PaletteColorCount;k++)if((color-selected[k]).sqrMagnitude<.0144f){distinct=false;break;}
                            if(distinct&&(best<0||counts[bin]>counts[best]))best=bin;
                        }
                        if(best<0)break;
                        selected[PaletteColorCount++]=sums[best]/counts[best];
                        palette+=sums[best];coverage+=counts[best];
                    }
                    // Include neighboring shades in their selected color's area,
                    // so quantization boundaries do not skew occupancy weights.
                    palette=Vector3.zero;coverage=0;
                    for(int bin=0;bin<counts.Length;bin++)
                    {
                        if(counts[bin]==0)continue;
                        Vector3 color=sums[bin]/counts[bin];float nearest=float.MaxValue;
                        for(int k=0;k<PaletteColorCount;k++)nearest=Mathf.Min(nearest,(color-selected[k]).sqrMagnitude);
                        if(nearest<=.04f){palette+=sums[bin];coverage+=counts[bin];}
                    }
                    // An achromatic image supplies no eligible hue; return to a
                    // neutral surface rather than retaining a previous background's color.
                    if(coverage>0)palette/=coverage;else palette=Vector3.one;
                    Palette=new Color(palette.x,palette.y,palette.z,1);
                    mean/=data.Length;
                    float detail=Mathf.Clamp01(Mathf.Sqrt(Mathf.Max(0,square/data.Length-mean*mean))*4);
                    float dark=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.75f,mean));
                    float luminance=palette.x*.2126f+palette.y*.7152f+palette.z*.0722f;
                    Vector3 faithful=Vector3.LerpUnclamped(Vector3.one*luminance,palette,settings.backgroundColorSaturation);
                    desiredTint=Color.Lerp(Color.white,new Color(Mathf.Clamp01(faithful.x),Mathf.Clamp01(faithful.y),Mathf.Clamp01(faithful.z),1),Mathf.Clamp01(settings.backgroundColorInfluence));
                    // Brightness is independent of palette saturation and white mix.
                    float brightnessGain=Mathf.Clamp(settings.surfaceBrightness,.5f,1.5f);
                    desiredTint=new Color(Mathf.Min(1,desiredTint.r*brightnessGain),Mathf.Min(1,desiredTint.g*brightnessGain),Mathf.Min(1,desiredTint.b*brightnessGain),1);
                    desiredOpacity=.12f*dark+.12f*detail;
                    desiredShadow=Mathf.Lerp(.8f,1.65f,mean);
                    desiredRim=Mathf.Lerp(.65f,1.5f,dark);
                    desiredBlur=1+detail*.45f;
                }
            }
        }
        if(!settings.adaptToBackground)
        {desiredTint=Color.white;desiredOpacity=0;desiredShadow=desiredRim=desiredBlur=1;}
        if(settings.adaptToBackground&&SystemInfo.supportsAsyncGPUReadback&&!pending&&Time.unscaledTime>=nextSample)
        {
            nextSample=Time.unscaledTime+Mathf.Max(.1f,settings.adaptationInterval);
            if(sampler==null)
            {
                var shader=Resources.Load<Shader>("TCardMenu/MenuBackdropSample");
                if(shader!=null){sampler=new Material(shader);sample=new RenderTexture(32,64,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);sample.Create();}
            }
            if(sampler!=null)
            {
                MenuReferenceGeometry.BindBackdrop(sampler);
                // Palette sampling is intentionally independent of panel position.
                // Only difficultyBackgroundImage (the main-menu background) is bound.
                Graphics.Blit(Texture2D.whiteTexture,sample,sampler);
                request=AsyncGPUReadback.Request(sample,0,TextureFormat.RGBA32);pending=true;
            }
        }
        float blend=1-Mathf.Exp(-Mathf.Max(.1f,settings.adaptationResponse)*Time.unscaledDeltaTime);
        RimColor=Color.Lerp(RimColor,settings.adaptToBackground?Palette:Color.white,blend);
        Tint=Color.Lerp(Tint,desiredTint,blend);Opacity=Mathf.Lerp(Opacity,desiredOpacity,blend);
        Shadow=Mathf.Lerp(Shadow,desiredShadow,blend);Rim=Mathf.Lerp(Rim,desiredRim,blend);Blur=Mathf.Lerp(Blur,desiredBlur,blend);
    }
    public void Dispose()
    {
        disposed=true;
        // Resources must outlive the outstanding request. This wait occurs only
        // on teardown, never during rendering or background transitions.
        if(pending&&!request.done)request.WaitForCompletion();
        if(sample!=null){sample.Release();UnityEngine.Object.Destroy(sample);}
        if(sampler!=null)UnityEngine.Object.Destroy(sampler);
    }
}
