using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameStartLogoAnimator : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    [Header("SE")] public AudioSource seSource;
    public AudioClip gameStartSE;
    public float showTime=1.5f;
    public float fadeTime=.8f;
    [Header("FACE OFF")]
    [Min(0)] public float holdReduction=.25f;
    [Min(.05f)] public float exitDuration=.24f;
    [Range(.5f,1.3f)] public float widthRatio=1f;
    public Vector2 centerOffset=new Vector2(0,60);
    public Color lettering=new Color(1,.985f,.95f,1);
    [HideInInspector] public bool isExtraTurn;
    [HideInInspector] public string headline;
    public bool IsPlaying { get; private set; }
    FaceOffPresentation presentation;
    PresentationSequenceLock.Lease inputLock;
    void Awake()
    {
        if(canvasGroup==null)canvasGroup=GetComponent<CanvasGroup>();
        if(canvasGroup==null)canvasGroup=gameObject.AddComponent<CanvasGroup>();
        var legacy=GetComponent<Image>();if(legacy!=null)legacy.enabled=false;
        canvasGroup.blocksRaycasts=false;canvasGroup.interactable=false;
        gameObject.SetActive(false);
    }
    public void Play()
    {
        StopAllCoroutines();inputLock?.Dispose();
        gameObject.SetActive(true);canvasGroup.alpha=1;
        if(presentation==null)presentation=FaceOffPresentation.Create(this);
        if(presentation==null){gameObject.SetActive(false);return;}
        IsPlaying=true;inputLock=PresentationSequenceLock.Acquire(this);
        presentation.gameObject.SetActive(true);presentation.Show(0,Duration);
        if(seSource!=null&&gameStartSE!=null)seSource.PlayOneShot(gameStartSE);
        StartCoroutine(PlayRoutine());
    }
    public float Duration=>Mathf.Max(.42f,(showTime+fadeTime)*.70f-Mathf.Max(0,holdReduction))+Mathf.Max(.05f,exitDuration);
    IEnumerator PlayRoutine()
    {
        try
        {
            for(float elapsed=0;elapsed<Duration;elapsed+=Time.unscaledDeltaTime)
            {presentation.Show(elapsed,Duration);yield return null;}
        }
        finally { Finish(); }
        gameObject.SetActive(false);
    }
    void Finish()
    {
        IsPlaying=false;inputLock?.Dispose();inputLock=null;
        if(presentation!=null)presentation.gameObject.SetActive(false);
        if(canvasGroup!=null)canvasGroup.alpha=0;
    }
    void OnDisable(){StopAllCoroutines();Finish();}
    void OnDestroy(){Finish();if(presentation!=null)Destroy(presentation.gameObject);}
}
