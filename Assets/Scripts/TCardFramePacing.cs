using UnityEngine;

static class TCardFramePacing
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void UseDisplayRefreshRate()
    {
        Apply();
        Application.focusChanged += focused => { if (focused) Apply(); };
    }

    static void Apply()
    {
        if (!Application.isMobilePlatform)
        {
            // Keep 60 fps presentation instead of saturating the GPU with uncapped UI rendering.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            return;
        }
        double refreshRate = Screen.currentResolution.refreshRateRatio.value;
        Application.targetFrameRate = refreshRate > 0 ? Mathf.RoundToInt((float)refreshRate) : 60;
    }
}
