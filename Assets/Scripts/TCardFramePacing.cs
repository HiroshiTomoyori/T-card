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
        QualitySettings.vSyncCount = 0;
        if (!Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60;
            return;
        }
        QualitySettings.globalTextureMipmapLimit = 0;
        QualitySettings.resolutionScalingFixedDPIFactor = 1;
        OnDemandRendering.renderFrameInterval = 1;
        Application.targetFrameRate = MobileTarget(Screen.currentResolution.refreshRateRatio.value, menuActive);
    }
}
