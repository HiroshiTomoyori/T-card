using UnityEngine;
using UnityEngine.Rendering;

static class TCardFramePacing
{
    static bool menuActive = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        menuActive = true;
        Application.focusChanged -= OnFocusChanged;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void UseDisplayRefreshRate()
    {
        Apply();
        Application.focusChanged -= OnFocusChanged;
        Application.focusChanged += OnFocusChanged;
    }

    static void OnFocusChanged(bool focused) { if (focused) Apply(); }

    public static void SetMenuActive(bool active)
    {
        if (menuActive == active) return;
        menuActive = active;
        Apply();
    }

    // Match the display's cadence: a 90 Hz menu must run at 90, rather than 45 fps.
    public static int MobileTarget(double refreshRate, bool inMenu)
    {
        int hz = refreshRate > 0 ? Mathf.Max(1, Mathf.RoundToInt((float)refreshRate)) : 60;
        int ceiling = inMenu ? 120 : 60;
        return Mathf.Max(1, hz / Mathf.Max(1, Mathf.CeilToInt(hz / (float)ceiling)));
    }

    static void Apply()
    {
        OnDemandRendering.renderFrameInterval = 1;
        if (!Application.isMobilePlatform)
        {
            // Present on display refresh boundaries. A free-running 60 fps cap
            // produces uneven cadence on 75/144/165 Hz desktop displays.
            double hz=Screen.currentResolution.refreshRateRatio.value;
            QualitySettings.vSyncCount=DesktopSyncInterval(hz);
            // Editor Game views may ignore vSync; keep their preview capped too.
            Application.targetFrameRate=Application.isEditor?Mathf.RoundToInt((float)(hz>0?hz:60)/QualitySettings.vSyncCount):-1;
            return;
        }
        QualitySettings.vSyncCount = 0;
        QualitySettings.globalTextureMipmapLimit = 0;
        QualitySettings.resolutionScalingFixedDPIFactor = 1;
        OnDemandRendering.renderFrameInterval = 1;
        Application.targetFrameRate = MobileTarget(Screen.currentResolution.refreshRateRatio.value, menuActive);
    }
    public static int DesktopSyncInterval(double refreshRate)=>Mathf.Clamp(Mathf.CeilToInt((float)(refreshRate>0?refreshRate:60)/120f),1,4);
}
