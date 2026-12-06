using System.Collections;
using TMPro;
using UnityEngine;

public class CoinTossManager : MonoBehaviour
{
    [Header("2D Coin / ここから設定アセットを編集")]
    public CoinTossSettings settings;
    [Tooltip("従来のCoinImage。既存シーンの参照を維持し、再生時は新しい2D描画へ置き換えます。")]
    public Transform coinModel;
    public GameObject resultTextObject;
    public TextMeshProUGUI resultText;
    [Header("Audio / 既存の効果音")]
    public AudioSource seSource;
    public AudioSource gameBgmSource;
    public AudioClip appearSE, spinSE, stopSE;

    private CoinTossGraphic graphic;
    private Coroutine routine;
    private AudioSource spinSource;
    private bool finished;
    private bool started;
    private TextMeshProUGUI tarotLabel;
    private TMP_FontAsset runtimeResultFont;
    private Material resultLabelMaterial;
    private PresentationSequenceLock.Lease inputLock;
    public bool IsSpinning => routine != null;

    public static void PreloadMatchAssets(GameObject matchRoot)
    {
        if(matchRoot == null) return;
        foreach(var coin in matchRoot.GetComponentsInChildren<CoinTossManager>(true))
        {
            if(coin.settings == null) coin.settings = Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");
            var config = coin.settings;
            if(config != null && config.resultFont == null && config.resultSourceFont != null && coin.runtimeResultFont == null)
            {
                coin.runtimeResultFont=TMP_FontAsset.CreateFontAsset(config.resultSourceFont,90,12,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);
                coin.runtimeResultFont.hideFlags=HideFlags.HideAndDontSave;
                coin.runtimeResultFont.TryAddCharacters("FIRSTSECOND");
            }
            // Decode before the backdrop starts moving, rather than blocking the
            // launch frame or the transition from the coin to the initial deal.
            foreach(var clip in new[] {coin.appearSE, coin.spinSE, coin.stopSE,
                        coin.gameBgmSource != null ? coin.gameBgmSource.clip : null})
                if(clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }
    }

    private void Start()
    {
        started = true;
        if (resultTextObject != null) resultTextObject.SetActive(false);
        StartCoinToss();
    }

    private void OnEnable()
    {
        if (started && !finished && routine == null) StartCoinToss();
    }

    public void StartCoinToss()
    {
        if (routine != null || finished) return;
        if (settings == null) settings = Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");
        if (settings == null || settings.coinShader == null || settings.butterflyTexture == null || settings.moonTexture == null)
        {
            Debug.LogError("Coin Toss Settings / shader / textures が未設定です。", this);
            return;
        }
        EnsureGraphic();
        routine = StartCoroutine(TossRoutine());
    }

    private void EnsureGraphic()
    {
        if (graphic != null) return;
        Transform parent = coinModel != null ? coinModel.parent : transform.parent;
        var go = new GameObject("Coin Toss 2D", typeof(RectTransform), typeof(CanvasRenderer), typeof(CoinTossGraphic));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        // Keep result labels and the remaining interface above the animation.
        if (coinModel != null)
        {
            rt.SetSiblingIndex(coinModel.GetSiblingIndex());
            coinModel.gameObject.SetActive(false);
        }
        graphic = go.GetComponent<CoinTossGraphic>();
        // Separate loop source: stopping the loop never cuts another shared SE.
        spinSource = go.AddComponent<AudioSource>();
        spinSource.playOnAwake = false; spinSource.loop = true;
        if (seSource != null)
        {
            spinSource.outputAudioMixerGroup = seSource.outputAudioMixerGroup;
            spinSource.volume = seSource.volume;
            spinSource.pitch = seSource.pitch;
        }
    }

    private IEnumerator TossRoutine()
    {
        if(settings.useTarotMotion)
        {
            yield return TarotRoutine();
            yield break;
        }
        bool front = Random.value > 0.5f;
        bool firstPlayer = !front; // Existing rule: butterfly = second, moon = first.
        finished = false;
        if (resultTextObject != null) resultTextObject.SetActive(false);
        graphic.gameObject.SetActive(true);
        if (appearSE != null && seSource != null) seSource.PlayOneShot(appearSE);
        if (spinSE != null) { spinSource.clip = spinSE; spinSource.Play(); }
        float progress = 0f;
        bool landed = false;
        while (progress < 1f)
        {
            graphic.ShowFrame(settings, CoinTossMotion.Evaluate(settings, progress, front));
            if (!landed && progress >= settings.flightPortion)
            {
                landed = true;
                if (stopSE != null && seSource != null) seSource.PlayOneShot(stopSE);
            }
            if (progress >= settings.spinPortion) StopSpinSound();
            yield return null;
            float dt = settings.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            progress = Mathf.Min(1f, progress + dt * Mathf.Max(0.05f, settings.playbackSpeed) / Mathf.Max(0.1f, settings.duration));
        }
        graphic.ShowFrame(settings, CoinTossMotion.Evaluate(settings, 1f, front));
        StopSpinSound();
        if (!landed && stopSE != null && seSource != null) seSource.PlayOneShot(stopSE);
        if (resultText != null) resultText.text = firstPlayer ? "First" : "Second";
        if (resultTextObject != null) resultTextObject.SetActive(true);
        float held = 0f;
        while (held < Mathf.Max(0f, settings.resultHoldSeconds))
        {
            // Continue applying live Inspector edits while holding the result.
            graphic.ShowFrame(settings, CoinTossMotion.Evaluate(settings, 1f, front));
            yield return null;
            held += settings.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        }
        graphic.gameObject.SetActive(false);
        if (resultTextObject != null) resultTextObject.SetActive(false);
        routine = null;
        finished = true;
        if (gameBgmSource != null) gameBgmSource.Play();
        var flow = FindFirstObjectByType<GameFlowManager>();
        if (flow != null) flow.OnCoinTossFinished(firstPlayer);
        else Debug.LogError("GameFlowManager が見つかりません。", this);
    }

    private IEnumerator TarotRoutine()
    {
        bool front=Random.value>.5f;
        bool firstPlayer=front==settings.justiceMeansFirst;
        inputLock=PresentationSequenceLock.Acquire(this);
        if(resultTextObject!=null)resultTextObject.SetActive(false);
        graphic.gameObject.SetActive(true);
        if(tarotLabel==null)
        {
            var go=new GameObject("Tarot result / First or Second",typeof(RectTransform),typeof(TextMeshProUGUI));
            go.layer=gameObject.layer;go.transform.SetParent(graphic.transform,false);
            tarotLabel=go.GetComponent<TextMeshProUGUI>();
            if(resultText!=null)tarotLabel.font=resultText.font;
            if(settings.resultFont!=null)tarotLabel.font=settings.resultFont;
            else if(settings.resultSourceFont!=null)
            {
                if(runtimeResultFont==null)
                {
                    runtimeResultFont=TMP_FontAsset.CreateFontAsset(settings.resultSourceFont,90,12,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);
                    runtimeResultFont.hideFlags=HideFlags.HideAndDontSave;
                }
                tarotLabel.font=runtimeResultFont;
            }
            tarotLabel.alignment=TextAlignmentOptions.Center;
            tarotLabel.textWrappingMode=TextWrappingModes.NoWrap;
            tarotLabel.raycastTarget=false;tarotLabel.extraPadding=true;
        }
        tarotLabel.text=firstPlayer?"FIRST":"SECOND";
        if(appearSE!=null&&seSource!=null)seSource.PlayOneShot(appearSE);
        if(spinSE!=null){spinSource.clip=spinSE;spinSource.Play();}
        float elapsed=0;bool landed=false;
        // Prepare the glyph atlas/materials before starting the flight clock.
        // A slow first-frame font upload must never skip the launch animation.
        var initialLabelColor=settings.resultColor;initialLabelColor.a=0;tarotLabel.color=initialLabelColor;
        CoinTossGraphic.StyleResult(tarotLabel,settings,ref resultLabelMaterial);
        tarotLabel.ForceMeshUpdate();
        graphic.ShowFrame(settings,CoinTossMotion.EvaluateTime(settings,0,front));
        Canvas.ForceUpdateCanvases();
        try
        {
            // Render the launch pose once, then measure time from that frame.
            yield return new WaitForEndOfFrame();
            double previousClock=settings.useUnscaledTime?Time.realtimeSinceStartupAsDouble:Time.timeAsDouble;
            while(elapsed<settings.TotalSeconds)
            {
                graphic.ShowFrame(settings,CoinTossMotion.EvaluateTime(settings,elapsed,front));
                if(!landed&&elapsed>=settings.duration)
                {
                    landed=true;StopSpinSound();
                    if(stopSE!=null&&seSource!=null)seSource.PlayOneShot(stopSE);
                }
                float enter=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-settings.ResultStart)/Mathf.Max(.01f,settings.resultFadeSeconds)));
                float exit=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-settings.ExitStart)/(Mathf.Max(.01f,settings.exitSeconds)*Mathf.Max(.05f,settings.collapsePortion))));
                var rect=graphic.rectTransform.rect;float fit=Mathf.Min(rect.width/432,rect.height/924);
                Vector2 center=new Vector2(216,924*settings.restingHeightFromTop)+settings.positionOffset+settings.resultOffset*settings.overallScale;
                tarotLabel.rectTransform.anchorMin=tarotLabel.rectTransform.anchorMax=new Vector2(.5f,.5f);
                tarotLabel.rectTransform.anchoredPosition=new Vector2(center.x-216,462-center.y)*fit;
                tarotLabel.rectTransform.sizeDelta=new Vector2(rect.width,80*fit);
                tarotLabel.fontSize=settings.resultFontSize*settings.overallScale*fit;
                var color=settings.resultColor;color.a*=enter*(1-exit);tarotLabel.color=color;
                CoinTossGraphic.StyleResult(tarotLabel,settings,ref resultLabelMaterial);
                yield return null;
                double now=settings.useUnscaledTime?Time.realtimeSinceStartupAsDouble:Time.timeAsDouble;
                elapsed+=(float)System.Math.Max(0,now-previousClock)*Mathf.Max(.05f,settings.playbackSpeed);
                previousClock=now;
            }
        }
        finally {inputLock?.Dispose();inputLock=null;StopSpinSound();}
        graphic.gameObject.SetActive(false);
        routine=null;finished=true;
        if(gameBgmSource!=null)gameBgmSource.Play();
        var flow=FindFirstObjectByType<GameFlowManager>();
        if(flow!=null)flow.OnCoinTossFinished(firstPlayer);else Debug.LogError("GameFlowManager is missing.",this);
    }

    private void StopSpinSound()
    {
        if (spinSource != null && spinSource.isPlaying) spinSource.Stop();
    }

    private void OnDisable()
    {
        StopAllCoroutines(); routine = null; StopSpinSound();
        inputLock?.Dispose();inputLock=null;
        if (graphic != null) graphic.gameObject.SetActive(false);
        if (resultTextObject != null) resultTextObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if(resultLabelMaterial!=null)Destroy(resultLabelMaterial);
        if (graphic != null) Destroy(graphic.gameObject);
        if(runtimeResultFont!=null)
        {
            if(runtimeResultFont.material!=null)Destroy(runtimeResultFont.material);
            foreach(var atlas in runtimeResultFont.atlasTextures)if(atlas!=null)Destroy(atlas);
            Destroy(runtimeResultFont);
        }
    }
}
