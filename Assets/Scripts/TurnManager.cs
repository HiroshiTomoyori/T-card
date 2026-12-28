using DG.Tweening;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public partial class TurnManager : MonoBehaviour
{
    public int PlayerWallCountForAI => GetAlivePlayerWallCount();
    public int EnemyWallCountForAI => GetAliveEnemyWallCount();
    [Header("Ace spell presentation")]
    public AudioClip aceCastSE;
    public AudioClip aceWaitingSE;
    [Range(0f, 1f)] public float aceSEVolume = 0.45f;
    [Min(0f)] public float enemyAceSelectionDuration = 1.2f;
    AceSelectionEffect aceSelectionEffect;
    int turnCount = 1;
    // The player intro runs immediately before StartPlayerTurn increments it.
    public int GetTurnSignalNumber(bool opponent) => Mathf.Max(1, turnCount +
        (!opponent && !(isFirstTurnStarting && isPlayerFirst) ? 1 : 0));

    int wallBreakCount = 0;
    int maxWallBreakCount = 1;
    bool isPlayerFirst = true;
    bool isBattlePhase = false;
    bool enemyBattleIconsActive;
    int actionGlowTurn; // 0: between turns, 1: player turn, 2: enemy turn
    bool battleIconsEnded;

    bool enemyExtraTurnRequested = false;
private bool isPlayerMainPhase = false;

public bool CanDragPlayerHand
{
    get
    {
        bool isResource =
            resourcePhaseManager != null &&
            resourcePhaseManager.IsRunning();

        return !ZoneInspection.IsOpen && !PresentationSequenceLock.IsLocked && !CardPlayPresentation.IsPlaying && !AttackMotionPresentation.IsPlaying && !IsChoosingEnemyHand && !IsPlayerDecisionOpen && (CardEffectManager.I == null || !CardEffectManager.I.IsResolvingNine && !CardEffectManager.I.IsResolvingSummon) && (handDealer == null || (!handDealer.IsHandLimitSelecting && !handDealer.IsTurnDrawAnimating && !handDealer.IsWallPlacementRunning && !handDealer.IsResolvingWallAttack && !handDealer.IsResolvingEnemyWallAttack)) && isPlayerTurnActive &&
               !isEndingTurn &&
               !isBattlePhase &&
               !HandDealer.IsRedrawSelecting &&
               !IsSelectingTarget() &&
               !IsSelectingDestroyTarget() &&
               (isResource || isPlayerMainPhase);
    }
}

    public bool IsOpponentTurn => !IsBattleEnded && actionGlowTurn == 2;
    bool lowerPlayerHandForOpponent;
    public bool ShouldLowerPlayerHand => !IsBattleEnded && (lowerPlayerHandForOpponent || IsOpponentTurn);
    void SyncPlayerHandTurnPosition()
    {
        if (handDealer != null && handDealer.handArea != null)
            handDealer.handArea.GetComponent<HandController>()?.RefreshTurnPosition();
    }

    public bool IsBattlePhase
    {
        get { return isBattlePhase; }
    }
    public enum FirstPhase
    {
        Draw,
        Resource
    }

    [Header("First Turn Order")]
    public FirstPhase firstPhase = FirstPhase.Draw;

    [Header("Turn Settings")]
    public float enemyTurnWaitTime = 0.8f;

    public Transform playerBattleArea;
    public EnemyResourceManager enemyResourceManager;

    [Header("Managers")]
    public GameStartLogoAnimator gameStartLogoAnimator;
    public ResourcePhaseManager resourcePhaseManager;
    public MainPhaseManager mainPhaseManager;
    public BattlePhaseManager battlePhaseManager;
    public HandDealer handDealer;
    public AttackArrowManager attackArrowManager;

    [Header("T-card AI 1.0")]
    public TCardEnemyAIBrain enemyAIBrain;

    [Header("Turn Logo")]
    public GameObject playerTurnLogo;
    public GameObject enemyTurnLogo;

    [Header("Turn SE")]
    public AudioSource seSource;

    public AudioClip playerTurnSE;
    public AudioClip enemyTurnSE;


    [Header("Enemy Main Phase")]
    public Transform enemyBattleArea;
    public GameObject cardPrefab;
    //public EnemyResourceManager enemyResourceManager;
    GameObject currentAttacker;
    bool selectingTarget = false;

    [Header("Enemy Battle Phase")]
    public Transform playerWallArea;

    public GameObject slashEffectPrefab;
    public AudioClip slashSE;

    [Header("Enemy Layout")]
    public BattleAreaLayout enemyBattleLayout;

    [Header("No Block Button")]
    public GameObject noBlockButton;
    public Vector2 noBlockButtonOffset = new Vector2(0f, -90f);
    
    [Header("UI")]
    public Button endTurnButton;
    [Tooltip("ボタンの背景などを含む表示ルート。未設定なら endTurnButton 本体を使用")]
    public GameObject endTurnButtonRoot;

    [Header("Debug Mode")]
    public bool debugForceEnemyQ = false;

    [Header("Graveyard")]
    public Transform playerGraveyard;
    public Transform enemyGraveyard;

    [Header("Graveyard Card Size")]
    [Tooltip("墓地に置かれるカードの固定サイズ（ピクセル）")]
    [SerializeField]
    Vector2 graveyardCardSize = new Vector2(65f, 94f);

    [Header("Blocker Slash")]
    public GameObject blockerSlashPrefab;

    [Header("Battle Result UI")]
    public GameObject resultPanel;
    public GameObject retryButton;
    public GameObject exitButton;

    [Header("Hide Objects On Result")]
    public GameObject gameStartLogo;
    //public Transform playerWallArea;
    public Transform enemyWallArea;

    bool isEndingTurn = false;
    public bool IsBattleEnded { get; private set; }
    bool battleFrozen;
    float timeScaleBeforeResult = 1f;
    readonly List<Tween> frozenTweens = new List<Tween>();
    readonly List<Animator> frozenAnimators = new List<Animator>();
    readonly List<ParticleSystem> frozenParticles = new List<ParticleSystem>();

    // プレイヤーターンの唯一の状態フラグ。
    // ボタン表示・入力可否・二重ターン開始の防止に共通利用する。
    bool isPlayerTurnActive = false;
    bool isFirstTurnStarting = false;

    bool playerExtraTurnRequested = false;

    List<GameObject> pendingWallTargets =
    new List<GameObject>();

    [Header("Joker Effect Select")]
    public GameObject jokerEffectPanel;
    public Button jokerClearButton;
    public Button jokerExtraTurnButton;

    CardController pendingJokerEffectCard;
    //bool playerExtraTurnRequested = false;

    public float resultWaitTime = 3f;

    void Awake()
    {
        TurnSignalSettings.Load(); // Preload AE frames before the match.
        AEAttackSettings.Load(); // Cache approved attack frames before combat.
        if (playerTurnLogo != null) playerTurnLogo.SetActive(false);
        if (enemyTurnLogo != null) enemyTurnLogo.SetActive(false);
        ConfirmationWindow.StyleEndTurnButton(endTurnButton);
        // シーン上でボタンが有効になっていても、マッチ開始前は必ず隠す。
        SetEndTurnButton(false);

        if(enemyAIBrain == null)
        {
            enemyAIBrain =
                FindFirstObjectByType<TCardEnemyAIBrain>();
        }

        if(enemyAIBrain == null)
        {
            Debug.LogWarning(
                "TCardEnemyAIBrain が見つかりません"
            );
        }
        else
        {
            Debug.Log(
                "T-card AI 1.0 接続完了"
            );
        }
    }

    void LateUpdate()
    {
        PositionPlayerDecisionPanel();
        PositionEnemyHandChoice();
        PositionHandLimitChoice();
        if (resultChoiceVisible && resultWindow != null) PositionResultChoice();
        ObserveEarlyTurnHand();
        TryAutoEndEarlyTurn();
        TickDecisionTimer();
        // Animatorや別UI処理に再表示されても、自ターン以外では必ず隠す。
        SyncEndTurnButtonVisibility();

        // Inspectorでサイズを変更した場合や、別のUI処理に上書きされた場合も
        // 墓地内のカードへ毎フレーム固定サイズを再適用する。
        SyncGraveyardCardSizes();
        SyncBattleActionIcons();
        SyncAttackSelectionPresentation();
        SyncDefenseSelectionPresentation();
    }

    public void StartFirstTurn(bool playerFirst)
    {
        // StartFirstTurn が複数回呼ばれても、進行中のターンを重ねない。
        if(isFirstTurnStarting || isPlayerTurnActive || isEndingTurn)
        {
            Debug.LogWarning("ターン進行中のため、先攻開始要求を無視しました");
            return;
        }

        battleIconsEnded = false;
        isPlayerFirst = playerFirst;
        turnCount = 1;
        isFirstTurnStarting = true;

        SetEndTurnButton(false);

        StartCoroutine(FirstTurnRoutine());
    }

    bool resolvingEnemyBlock = false;
    bool waitingBlockSelect = false;
    bool enemyAttackBlocked = false;
    CardController pendingEnemyAttacker;
    GameObject pendingEnemyTargetWall;
    CardController pendingEnemyRestedTarget;
    bool resolvingPlayerCardAttack;

IEnumerator FirstTurnRoutine()
{
    if(gameStartLogoAnimator != null)
    {
        gameStartLogoAnimator.Play();

        while(gameStartLogoAnimator!=null&&gameStartLogoAnimator.IsPlaying)yield return null;
        yield return new WaitForSecondsRealtime(.25f);
    }

    // プレイヤー先攻
    if(isPlayerFirst)
    {
        Debug.Log("プレイヤー先攻1ターン目");

        yield return ShowTurnLogo(playerTurnLogo, playerTurnSE);
        isFirstTurnStarting = false;
        StartPlayerTurn(true);

        yield break;
    }

    // 敵先攻
    else
    {
        Debug.Log("敵先攻1ターン目");

        yield return StartCoroutine(
            EnemyTurnRoutine(true)
        );

        yield return ShowTurnLogo(
            playerTurnLogo,
            playerTurnSE
        );

        isFirstTurnStarting = false;
        StartPlayerTurn();

        yield break;
    }
}

    void StartDrawPhase()
    {
        isPlayerMainPhase = false;
        Debug.Log("Draw Phase");

        if(handDealer != null)
        {
            handDealer.DrawOneCard();
        }
    }

    void StartResourcePhase()
    {
        isPlayerMainPhase = false;
        Debug.Log("Resource Phase");

        if(resourcePhaseManager != null)
        {
            resourcePhaseManager.StartResourcePhase();
        }
    }

    void StartMainPhase()
    {
        isPlayerMainPhase = true;
        Debug.Log("Main Phase");

        if (mainPhaseManager != null)
        {
            mainPhaseManager.StartMainPhase();
        }
        else
        {
            Debug.LogError("MainPhaseManager が未設定");
        }
    }

    void StartPlayerBattlePhase()
    {
        if (PresentationSequenceLock.IsLocked || IsBattleEnded || !isPlayerTurnActive || isEndingTurn || isBattlePhase ||
            (handDealer != null && handDealer.IsHandLimitSelecting)) return;
        if (mainPhaseManager != null) mainPhaseManager.EndMainPhase();
        isPlayerMainPhase = false;
        isBattlePhase = true;
        if (battlePhaseManager != null) battlePhaseManager.StartBattlePhase();
        LockPlayerHand(true);
        ShowAttackableCards();
    }

public void StartBattleByAttackSelect(GameObject attacker)
{
    if (!CanChooseAttackCard(attacker)) return;
    if (selectingTarget && currentAttacker == attacker) { CancelAttackSelection(); return; }
    ClearPendingAttackConfirmation();currentAttacker=attacker;selectingTarget=true;choosingMonarchWalls=false;
    pendingWallTargets.Clear();wallBreakCount=0;maxWallBreakCount=IsMonarchAttacker?2:1;
    SetEnemyWallClickable(true);HideAttackArrow();
}
public void SelectAttackTarget(GameObject target)
{
    if(!AttackSelectionActive || !IsLiveAttackWall(target))return;
    if(IsMonarchAttacker && LiveAttackWalls().Count>1)
    {
        if(!choosingMonarchWalls){BeginMonarchWallChoice();return;}
        ToggleMonarchWallTarget(target);
        return;
    }
    CommitSelectedWallAttack(new System.Collections.Generic.List<GameObject>{target});
}

CardController SelectEnemyBlocker(
    CardController attacker,
    CardController protectedTarget = null
)
{
    if(attacker == null ||
       attacker.data == null)
    {
        return null;
    }

    int enemyWallCount =
        GetAliveEnemyWallCount();

    List<CardController> blockers =
        new List<CardController>();

    if(enemyBattleArea != null)
    {
        for(int i = 0;
            i < enemyBattleArea.childCount;
            i++)
        {
            CardController card =
                enemyBattleArea
                .GetChild(i)
                .GetComponent<CardController>();

            if(card == null ||
               card.data == null)
            {
                continue;
            }

            if(card.isTapped || !card.gameObject.activeInHierarchy)
                continue;

            if(!IsGuardCard(card.data))
                continue;

            blockers.Add(card);
        }
    }

    if(enemyAIBrain!=null&&enemyAIBrain.Difficulty==CpuDifficulty.King)
        return enemyAIBrain.SelectBestBlocker(attacker,blockers,enemyWallCount,
            TCardAIUnityBridge.GetCards(playerBattleArea),TCardAIUnityBridge.GetCards(enemyBattleArea),
            GetAlivePlayerWallCount(),protectedTarget);

    if (protectedTarget != null)
    {
        // Protect a rested ally when blocking wins, trades, or saves a more valuable card.
        if (CompareBattleCards(attacker, protectedTarget) < 0) return null;
        CardController guard = null;
        int bestProtection = int.MinValue;
        foreach (CardController candidate in blockers)
        {
            int outcome = CompareBattleCards(attacker, candidate);
            candidate.data.SetPowerFromName();
            protectedTarget.data.SetPowerFromName();
            int savedValue = protectedTarget.data.power - candidate.data.power;
            if (outcome > 0 && savedValue <= 0) continue;
            int score = (outcome < 0 ? 10000 : outcome == 0 ? 5000 : 0) + savedValue;
            if (score > bestProtection) { bestProtection = score; guard = candidate; }
        }
        return guard;
    }

    if (enemyWallCount <= 0 && blockers.Count > 0)
    {
        // Passing a direct hit loses immediately. A legal guard must intercept.
        CardController guard = null;
        int bestDefense = int.MinValue;
        foreach (CardController candidate in blockers)
        {
            int score = -CompareBattleCards(attacker, candidate) * 10000 - candidate.data.power;
            if (score > bestDefense) { bestDefense = score; guard = candidate; }
        }
        return guard;
    }

    if(enemyAIBrain != null)
    {
        return enemyAIBrain
            .SelectBestBlocker(
                attacker,
                blockers,
                enemyWallCount,
                TCardAIUnityBridge.GetCards(playerBattleArea),
                TCardAIUnityBridge.GetCards(enemyBattleArea),
                GetAlivePlayerWallCount()
            );
    }

    //=========================
    // AI Brainがない場合の旧処理
    //=========================

    bool dangerousAttack =
        IsMonarchCard(attacker.data) ||
        attacker.data.name.Contains("K") ||
        attacker.data.name.Contains("Joker");

    if(enemyWallCount >= 5 &&
       !dangerousAttack &&
       attacker.data.power <= 4)
    {
        return null;
    }

    CardController bestBlocker = null;
    int bestScore = -999;

    foreach(CardController card in blockers)
    {
        card.data.SetPowerFromName();

        int score = 0;

        if(card.data.power == 2)
            score += 40;

        if(card.data.power == 3)
            score += 40;

        if(card.data.power == 4)
            score += 35;

        if(dangerousAttack)
            score += 80;
        else
            score += 25;

        score -= card.data.power;

        if(score > bestScore)
        {
            bestScore = score;
            bestBlocker = card;
        }
    }

    return bestBlocker;
}

int GetAliveEnemyWallCount()
{
    if(handDealer == null)
        return 0;

    if(handDealer.enemyWallArea == null)
        return 0;

    int count = 0;

    for(int i = 0; i < handDealer.enemyWallArea.childCount; i++)
    {
        if (handDealer.enemyWallArea.GetChild(i).GetComponentInChildren<CardController>() == null) continue;
        CanvasGroup cg =
            handDealer.enemyWallArea.GetChild(i)
            .GetComponent<CanvasGroup>();

        if(cg != null && cg.alpha <= 0.01f)
            continue;

        count++;
    }

    return count;
}
    public void SelectEnemyBattleCardTarget(GameObject target)
    {
        if (IsBattleEnded || !isPlayerTurnActive || resolvingPlayerCardAttack) return;
        if(!selectingTarget)
            return;

        if(currentAttacker == null)
            return;

        if(target == null)
            return;

        CardController attackerCard =
            currentAttacker.GetComponent<CardController>();

        if(attackerCard == null)
            return;

        CardController targetCard =
            target.GetComponent<CardController>();

        if(targetCard == null)
            return;

        if(!targetCard.isTapped)
            return;

        if (enemyBattleArea == null || !targetCard.transform.IsChildOf(enemyBattleArea) ||
            playerBattleArea == null || !attackerCard.transform.IsChildOf(playerBattleArea) || attackerCard.isTapped)
            return;

        if(!AttackSelectionActive || choosingMonarchWalls)return;
        if(RequestAttackConfirmation(AttackConfirmationKind.Field, "Attack this card?",()=>SelectEnemyBattleCardTarget(target),target))return;
        StartPlayerBattlePhase();

        NotifyPlayerActionCommitted();
        selectingTarget = false;
        pendingWallTargets.Clear();
        wallBreakCount = 0;
        maxWallBreakCount = 1;
        SetEnemyWallClickable(false);

        StartCoroutine(
            BattleCardVsCardRoutine(
                attackerCard,
                targetCard
            )
        );

    }
    IEnumerator DestroyEnemyBattleCardRoutine(
    CardController attackerCard,
    CardController targetCard
    )
    {
        if(targetCard == null)
            yield break;

        RectTransform targetRt =
            targetCard.GetComponent<RectTransform>();

        if(slashEffectPrefab != null && targetRt != null)
        {
            GameObject slash =
                Instantiate(
                    slashEffectPrefab,
                    targetRt.parent
                );

            RectTransform slashRt =
                slash.GetComponent<RectTransform>();

            if(slashRt != null)
            {
                slashRt.position = targetRt.position;
                slashRt.localScale = Vector3.one;
            }

            Destroy(slash, 0.5f);
        }

        if(seSource != null && slashSE != null)
        {
            seSource.PlayOneShot(slashSE);
        }

        yield return new WaitForSeconds(0.25f);

        //Destroy(targetCard.gameObject);
        SendToGraveyard(targetCard.gameObject, enemyGraveyard, destroyed: true);

        attackerCard.Tap();
        attackerCard.SetAttackable(false);

        CardActionIcon icon =
            attackerCard.GetComponent<CardActionIcon>();

        if(icon != null)
        {
            icon.HideAll();
        }

        currentAttacker = null;

        HideAttackArrow();
    }

    IEnumerator BattleCardVsCardRoutine(CardController attackerCard, CardController targetCard)
    {
        if (attackerCard == null || targetCard == null) yield break;
        resolvingPlayerCardAttack = true;
        attackerCard.Tap();
        attackerCard.SetAttackable(false);
        try
        {
            CardController blocker = SelectEnemyBlocker(attackerCard, targetCard);
            CardController defender = blocker != null ? blocker : targetCard;
            if (attackArrowManager != null)
                attackArrowManager.ShowPlayerArrow(attackerCard.GetComponent<RectTransform>(), defender.GetComponent<RectTransform>());
            yield return PlayAttackBattleMotion(attackerCard,defender,blocker!=null);
            if (!IsBattleEnded && attackerCard != null && defender != null)
                ResolveCardBattle(attackerCard, defender);
        }
        finally
        {
            resolvingPlayerCardAttack = false;
            currentAttacker = null;
            HideAttackArrow();
            if (!IsBattleEnded) ShowAttackableCards();
        }
    }
IEnumerator AttackRoutine(
    CardController attackerCard,
    GameObject target
)
{
    yield return new WaitForSeconds(0.4f);

    // タップ敵カードなら
    CardController targetCard =
        target.GetComponent<CardController>();

    if(targetCard != null)
    {
        Debug.Log(
            "敵バトルカード攻撃"
        );

Destroy(
    targetCard.gameObject
);
    }
    else
    {
        Debug.Log(
            "敵Wall攻撃"
        );

if(handDealer != null)
{
    handDealer.DamageEnemyWall(target);
}
    }

    attackerCard.Tap();

    attackerCard.SetAttackable(false);

    if(attackArrowManager != null)
    {
        attackArrowManager.Hide();
    }

    currentAttacker = null;
}

    bool resourceCompletionDeferred;
    IEnumerator CompleteResourceAfterPresentation()
    {
        while (PresentationSequenceLock.IsLocked) yield return null;
        resourceCompletionDeferred = false;
        if (!IsBattleEnded && isPlayerTurnActive && !isEndingTurn && !isPlayerMainPhase && !isBattlePhase)
            OnResourcePhaseComplete();
    }
    public void OnResourcePhaseComplete()
    {
        if (PresentationSequenceLock.IsLocked)
        {
            if (!resourceCompletionDeferred)
            {
                resourceCompletionDeferred = true;
                StartCoroutine(CompleteResourceAfterPresentation());
            }
            return;
        }
        // A late resource callback cannot restart a finished turn or an existing phase.
        if (!isPlayerTurnActive || isEndingTurn || IsBattleEnded || isPlayerMainPhase || isBattlePhase) return;
        Debug.Log("Resource完了");
        ObserveEarlyTurnHand();
        StartMainPhase();
        TryAutoEndEarlyTurn();
    }
    public bool IsSelectingTarget()
    {
        return selectingTarget;
    }

public GameObject GetCurrentAttacker()
{
    return currentAttacker;
}
public bool CanDirectAttack()
{
    if(handDealer == null)
        return false;

    return handDealer.IsEnemyWallZero();
}
public void ShowAttackArrowTo(GameObject target)
{
    Debug.Log("ShowAttackArrowTo 呼ばれた");

    if(!selectingTarget)
        return;

    if(currentAttacker == null)
        return;

    if(target == null || pendingWallTargets.Contains(target))
        return;

    if(attackArrowManager == null)
        return;

    RectTransform from =
        currentAttacker.GetComponent<RectTransform>();

    RectTransform to =
        target.GetComponent<RectTransform>();

    attackArrowManager.ShowPlayerArrow(
        from,
        to
    );
}

public void HideAttackArrow()
{
    if(attackArrowManager != null)
        attackArrowManager.Hide();
}

    public void EndPlayerTurn()
    {
        // Automatic callers use the stricter three-turn/no-actions policy.
        if (automaticDecisionDepth > 0) { TryAutoEndEarlyTurn(); return; }
        if (!CanBeginPlayerTurnEnd() || HasMovingPlayerCard()) return;
        // The button owns this decision, including a later cancellation.
        earlyTurnAutoEndSuppressed = true;
        if (RequestPlayerDecision("end-turn", "End your turn?", EndPlayerTurn)) return;
        CommitPlayerTurnEnd();
    }

    IEnumerator EndPlayerTurnRoutine()
    {
        Debug.Log("自ターン終了");

        selectingTarget = false;
        currentAttacker = null;
        isBattlePhase = false;

        ClearAttackableCards();

        HideAttackArrow();
        HideAllCardIcons();

        LockPlayerHand(false);

    if(playerExtraTurnRequested)
    {
        playerExtraTurnRequested = false;

        Debug.Log("Joker効果：エクストラターン開始");

        yield return ShowTurnLogo(
            playerTurnLogo,
            playerTurnSE, extra:true
    );

    StartPlayerTurn();

    isEndingTurn = false;
    yield break;
    }

if(playerExtraTurnRequested)
{
    playerExtraTurnRequested = false;

    Debug.Log("JOKER効果：追加ターン開始");

    yield return ShowTurnLogo(
        playerTurnLogo,
        playerTurnSE, extra:true
    );

    StartPlayerTurn();

    isEndingTurn = false;

    yield break;
}

yield return StartCoroutine(EnemyTurnRoutine());

yield return ShowTurnLogo(
    playerTurnLogo,
    playerTurnSE
);

StartPlayerTurn();

isEndingTurn = false;
    }

void StartPlayerTurn(bool firstTurn = false)
{
    if (IsBattleEnded) return;
    // 同じターン開始イベントが重複しても、ドロー等を二重実行しない。
    if(isPlayerTurnActive)
    {
        Debug.LogWarning("自ターンは既に開始済みです。重複開始を無視しました");
        return;
    }

    isPlayerTurnActive = true;
    earlyTurnAutoEndSuppressed = false;
    actionGlowTurn = 1;
    lowerPlayerHandForOpponent = false;
    SyncPlayerHandTurnPosition();
    ClearEnemySummonSickness();
    mainTurnCountdown.Reset();
    mainTurnCountdown.Advance("player-turn", 25f, 0f, false, false);

    if(!firstTurn)
    {
        turnCount++;
    }

    Debug.Log("自ターン開始：" + turnCount);

    ClearPlayerSummonSickness();

    UntapPlayerBattleCards();

    ResourceManager rm =
        FindFirstObjectByType<ResourceManager>();

    if(rm != null)
    {
        rm.RecoverResource();
    }

    StartCoroutine(StartPlayerTurnDrawRoutine());
}

IEnumerator StartPlayerTurnDrawRoutine()
{
    SetEndTurnButton(false);
    isPlayerMainPhase = false;
    if (!(isPlayerFirst && turnCount == 1) && handDealer != null)
        yield return handDealer.DrawTurnStartCard();
    SetEndTurnButton(true);
    StartResourcePhase();
}

void UntapPlayerBattleCards()
{
    if(playerBattleArea == null)
    {
        Debug.LogWarning("playerBattleArea が未設定");
        return;
    }

    for(int i = 0; i < playerBattleArea.childCount; i++)
    {
        CardController card =
            playerBattleArea.GetChild(i)
            .GetComponent<CardController>();

        if(card != null)
        {
            card.Untap();
        }
    }

    Debug.Log("自軍バトルカードをアンタップ");
}

    public void SelectDirectAttackTarget(GameObject target)
    {
        if(!selectingTarget)
            return;

        if(currentAttacker == null)
            return;

        if(target == null)
            return;

        if(!CanDirectAttack())
        {
            Debug.Log("敵ウォールが残っているため直接攻撃不可");
            return;
        }

        if(!AttackSelectionActive || choosingMonarchWalls)return;
        if(RequestAttackConfirmation(AttackConfirmationKind.Direct, "Attack the opponent directly?",()=>SelectDirectAttackTarget(target),target))return;
        StartPlayerBattlePhase();

        Debug.Log(
            currentAttacker.name +
            " が敵本体へ直接攻撃"
        );

        CardController attackerCard =
            currentAttacker.GetComponent<CardController>();

        if(attackerCard != null)
        {
            NotifyPlayerActionCommitted();
            attackerCard.Tap();
            // 攻撃済みなので消す
            attackerCard.SetAttackable(false);

        }

        selectingTarget = false;
        currentAttacker = null;
        HideAttackArrow();

        if (attackerCard != null) StartCoroutine(PlayerDirectAttackWithGuard(attackerCard));
    }

void ShowAttackableCards()
{
    if(playerBattleArea == null)
        return;

    for(int i = 0; i < playerBattleArea.childCount; i++)
    {
        CardController card =
            playerBattleArea.GetChild(i)
            .GetComponent<CardController>();

        if(card == null)
            continue;

        // 一旦全解除
        card.SetAttackable(false);

        CardActionIcon icon =
            card.GetComponent<CardActionIcon>();

        if(icon != null)
        {
            icon.HideAll();
        }

        // タップ済み
        if(card.isTapped)
            continue;

        // 召喚酔い
        if(card.hasSummonSickness)
            continue;

        // 攻撃不可効果
        if(card.data != null &&
        card.data.effectTypes != null &&
        System.Array.Exists(
            card.data.effectTypes,
            x => x == EffectType.CannotAttack
        ))
        {
            continue;
        }

        // 攻撃可能
        card.SetAttackable(true);

        if(icon != null)
        {
            icon.ShowAttackIcon();
        }
    }

    Debug.Log("攻撃可能カード表示");
}

void SetEnemyWallClickable(bool value)
{
    if(handDealer == null)
        return;

    if(handDealer.enemyWallArea == null)
        return;

    for(int i = 0; i < handDealer.enemyWallArea.childCount; i++)
    {
        GameObject wall =
            handDealer.enemyWallArea.GetChild(i).gameObject;

        CanvasGroup cg =
            wall.GetComponent<CanvasGroup>();

        if(cg == null)
            cg = wall.AddComponent<CanvasGroup>();

        if(cg.alpha <= 0.01f)
            continue;

        cg.blocksRaycasts = value;
        cg.interactable = value;
    }

    Debug.Log(
        value ?
        "敵WallクリックON" :
        "敵WallクリックOFF"
    );
}

    void LockPlayerHand(bool locked)
{
    if(handDealer == null)
        return;

    if(handDealer.handArea == null)
        return;

    for(int i = 0; i < handDealer.handArea.childCount; i++)
    {
        Transform child =
            handDealer.handArea.GetChild(i);

        CanvasGroup cg =
            child.GetComponent<CanvasGroup>();

        if(cg == null)
            cg = child.gameObject.AddComponent<CanvasGroup>();

        // バトル中は操作だけをロックし、手札の見た目は透過させない。
        // 以前は locked 時に 0.45f にしていたため、ターン終了まで
        // 手札が透けた状態になっていた。
        cg.alpha = 1f;
        cg.blocksRaycasts = !locked;
        cg.interactable = !locked;

        CardDrag drag =
            child.GetComponent<CardDrag>();

        if(drag != null)
        {
            drag.enabled = !locked;
        }
    }

    Debug.Log(
        locked ?
        "手札をロックしました" :
        "手札ロック解除"
    );
}

        IEnumerator EnemyTurnRoutine(bool openingTurn = false)
        {
            bool extraEnemy=enemyExtraTurnRequested;enemyExtraTurnRequested=false;
            actionGlowTurn = 2;
            SyncPlayerHandTurnPosition();
            ClearPlayerSummonSickness();
            try
            {
            Debug.Log("=== 敵ターン開始 ===");

            ClearEnemySummonSickness();
            if(enemyResourceManager != null)
            {
                enemyResourceManager.RecoverResource();
            }
            yield return ShowTurnLogo(
                enemyTurnLogo,
                enemyTurnSE,
                true, extra:extraEnemy
            );

            // The first player skips only the opening draw, including when the CPU starts.
            if(!openingTurn && handDealer != null)
            {
                yield return handDealer.DrawEnemyTurnStartCard();
            }

            yield return StartCoroutine(
                EnemyResourcePhase()
            );

            yield return StartCoroutine(
                EnemyMainPhase()
            );

            yield return StartCoroutine(
                EnemyBattlePhase()
            );

            Debug.Log("=== 敵ターン終了 ===");

            if(enemyExtraTurnRequested)
            {

                Debug.Log("敵エクストラターン発動");

                yield return new WaitForSeconds(0.5f);

                yield return StartCoroutine(
                    EnemyTurnRoutine()
                );

                yield break;
            }
            }
            finally { actionGlowTurn = 0; }
        }

CardData SelectEnemyResourceChargeCard()
{
    if(handDealer == null)
        return null;

    if(handDealer.enemyHandCards == null)
        return null;

    if(handDealer.enemyHandCards.Count == 0)
        return null;

    // AI Brainがある場合は、新AIで選択
    if(enemyAIBrain != null)
    {
        int enemyWallCount =
            GetAliveEnemyWallCount();

        int playerFieldCount =
            playerBattleArea != null
            ? playerBattleArea.childCount
            : 0;

        enemyAIBrain.MaximumResourceForAI = enemyResourceManager != null ? enemyResourceManager.maxResource : 0;
        enemyAIBrain.KingRecoveriesAvailable = handDealer.EnemyKingRecoveryRemaining;
        enemyAIBrain.RaisesAvailable = handDealer.EnemyRaisesRemaining;
        CardData aiSelectedCard =
            enemyAIBrain.SelectResourceCard(
                handDealer.enemyHandCards,
                enemyResourceManager != null
                    ? enemyResourceManager.maxResource
                    : 0,
                enemyWallCount,
                playerFieldCount,
                TCardAIUnityBridge.GetCards(playerBattleArea),
                TCardAIUnityBridge.GetCards(enemyBattleArea),
                GetAlivePlayerWallCount()
            );

        if(aiSelectedCard != null)
        {
            Debug.Log(
                "AI 1.0 リソース選択：" +
                GetCardName(aiSelectedCard)
            );
        }
        else
        {
            Debug.Log(
                "AI 1.0 リソースチャージ見送り"
            );
        }

        return aiSelectedCard;
    }

    //=========================
    // AI Brainがない場合の旧処理
    //=========================

    bool lowPriorityCharge = false;

    if(enemyResourceManager != null &&
       enemyResourceManager.currentResource >= 13)
    {
        lowPriorityCharge = true;
    }

    CardData bestCard = null;
    int bestScore = -999;

    foreach(CardData card in handDealer.enemyHandCards)
    {
        if(card == null)
            continue;

        card.SetPowerFromName();

        int score = 0;

        if(turnCount <= 10)
        {
            if(card.power == 2)
                score += 40;

            if(card.power == 3)
                score += 40;

            if(card.power == 9)
                score += 35;

            if(GetCardName(card).Contains("Q"))
                score += 35;
        }

        if(GetCardName(card).Contains("K"))
            score -= 80;

        if(card.power == 1)
            score -= 80;

        if(GetCardName(card).Contains("Joker"))
            score -= 100;

        if(card.power >= 2 &&
           card.power <= 6)
        {
            score += 10;
        }

        if(score > bestScore)
        {
            bestScore = score;
            bestCard = card;
        }
    }

    // リソース13未満なら最低1枚チャージ
    if(!lowPriorityCharge)
    {
        if(bestCard != null)
        {
            Debug.Log(
                "旧CPUリソースチャージ：" +
                GetCardName(bestCard)
            );

            return bestCard;
        }

        return handDealer.enemyHandCards[
            Random.Range(
                0,
                handDealer.enemyHandCards.Count
            )
        ];
    }

    // 13以降は慎重
    if(bestScore < 20)
    {
        Debug.Log("旧CPUリソース温存");
        return null;
    }

    return bestCard;
}

IEnumerator EnemyResourcePhase()
{
    Debug.Log("敵 Resource Phase");

    CardData chargeCard =
        SelectEnemyResourceChargeCard();

    if(chargeCard == null)
    {
        Debug.Log("敵はリソースチャージを見送り");
        yield return new WaitForSeconds(0.3f);
        yield break;
    }

    if(handDealer != null)
    {
        yield return StartCoroutine(
            handDealer.EnemyChargeSpecificResourceAnimation(
                chargeCard
            )
        );
    }

    if(enemyResourceManager != null)
    {
        enemyResourceManager.AddResource(chargeCard);
    }

    yield return new WaitForSeconds(Mathf.Max(0,EnemyPresentationSettings.Load().afterChargeDelay));
}

IEnumerator EnemyMainPhase()
{
    Debug.Log("=== Enemy Main Phase 開始 ===");

    yield return new WaitForSeconds(0.5f);

    if(handDealer == null)
    {
        Debug.LogWarning("HandDealer が未設定");
        yield break;
    }

    if(enemyResourceManager == null)
    {
        Debug.LogWarning("EnemyResourceManager が未設定");
        yield break;
    }

    if(enemyBattleArea == null)
    {
        Debug.LogWarning("enemyBattleArea が未設定");
        yield break;
    }

    if(cardPrefab == null)
    {
        Debug.LogWarning("cardPrefab が未設定");
        yield break;
    }

    int maxSummons = 1;

    if(enemyAIBrain != null)
    {
        maxSummons =
            enemyAIBrain.GetMaxSummonsPerTurn();
    }

    int summonCount = 0;

    while(summonCount < maxSummons)
    {
        if (enemyAIBrain != null) enemyAIBrain.RaisesAvailable = handDealer.EnemyRaisesRemaining;
        if(handDealer.enemyHandCards == null ||
           handDealer.enemyHandCards.Count == 0)
        {
            Debug.Log("敵手札なし：メインフェイズ終了");
            yield break;
        }

        List<CardData> summonableCards =
            new List<CardData>();

        // =========================
        // 召喚可能カードを取得
        // =========================

        foreach(CardData card in handDealer.enemyHandCards)
        {
            if(card == null)
                continue;

            // A and Nine can be cast even when all six creature slots are occupied.
            CardController availableKingBase = enemyAIBrain != null
                ? enemyAIBrain.SelectKingBase(card, TCardAIUnityBridge.GetCards(enemyBattleArea), enemyResourceManager.currentResource) : null;
            if(!BattleAreaLayout.IsSpell(card) && !BattleAreaLayout.CanAccept(enemyBattleArea, availableKingBase))
                continue;

            card.SetPowerFromName();
            card.SetCostFromName();

            Debug.Log(
                "敵手札コスト確認：" +
                GetCardName(card) +
                " cost=" +
                card.cost +
                " / enemyResource=" +
                enemyResourceManager.currentResource
            );

            // デバッグONならコストを無視
            if(debugForceEnemyQ ||
               (availableKingBase != null || card.cost <= enemyResourceManager.currentResource))
            {
                summonableCards.Add(card);
            }
        }

        if(summonableCards.Count == 0)
        {
            Debug.Log("召喚可能カードなし：敵メイン終了");
            yield break;
        }

        // =========================
        // 召喚カードを選択
        // =========================

        CardData selectedCard = null;

        if(debugForceEnemyQ)
        {
            // デバッグ時はQを優先して選択
            selectedCard = summonableCards.Find(
                card => GetCardName(card).Contains("Q")
            );

            if(selectedCard == null)
            {
                Debug.LogWarning(
                    "DEBUG：召喚可能なQが敵手札にありません"
                );

                yield break;
            }

            Debug.Log(
                "DEBUG：コスト無視でQを召喚：" +
                GetCardName(selectedCard)
            );
        }
        else
        {
            // 通常時は既存AIに選択させる
            selectedCard =
                SelectEnemySummonCard(handDealer.enemyHandCards);
        }

        if(selectedCard == null)
        {
            Debug.Log("AI判断：これ以上召喚しない");
            yield break;
        }

        // =========================
        // リソース消費
        // =========================

        CardController kingBase = !debugForceEnemyQ && enemyAIBrain != null ? enemyAIBrain.PlannedKingBase : null;
        if(kingBase != null && (kingBase.transform.parent != enemyBattleArea || handDealer.EnemyRaisesRemaining == 0)) kingBase = null;
        if (!BattleAreaLayout.IsSpell(selectedCard) && !BattleAreaLayout.CanAccept(enemyBattleArea, kingBase)) yield break;
        int summonCost = selectedCard.cost;
        if(kingBase != null)
        {
            kingBase.data.SetPowerFromName();
            summonCost = Mathf.Max(0, selectedCard.cost - kingBase.data.power);
        }
        if(!debugForceEnemyQ)
        {
            bool usedResource =
                enemyResourceManager.UseResource(
                    summonCost
                );

            if(!usedResource)
            {
                Debug.LogWarning(
                    "敵リソース不足：" +
                    GetCardName(selectedCard)
                );

                yield break;
            }
        }
        else
        {
            Debug.Log(
                "DEBUG：リソース消費をスキップ"
            );
        }

        // =========================
        // 敵手札から削除
        // =========================

        if (kingBase != null) handDealer.SpendRaise(true);
        handDealer.enemyHandCards.Remove(selectedCard);
        handDealer.enemyHandCount=handDealer.enemyHandCards.Count;
        handDealer.RefreshEnemyHandVisual();
        handDealer.UpdateEnemyHandCountText();

        // Both players share the approved reveal; effects run after it finishes.
        yield return CardPlayPresentation.Play(selectedCard,enemyBattleArea,kingBase,isEnemy:true);

        // =========================
        // カードを場に召喚
        // =========================

        GameObject obj =
            Instantiate(
                cardPrefab,
                enemyBattleArea
            );

        CardController controller =
            obj.GetComponent<CardController>();

        if(controller != null)
        {
            controller.SetData(selectedCard);
            if(BattleAreaLayout.IsSpell(selectedCard)) ActCardPresentation.HideOnField(controller);
            if (kingBase != null)
            {
                controller.transform.SetSiblingIndex(kingBase.transform.GetSiblingIndex());
                StackEnemyKingBase(controller, kingBase);
            }

            bool noSummonSickness =
                controller.data.effectTypes != null &&
                System.Array.Exists(
                    controller.data.effectTypes,
                    x => x == EffectType.NoSummonSickness
                );

            noSummonSickness = noSummonSickness || kingBase != null;
            controller.SetSummonSickness(!noSummonSickness);

            if(!noSummonSickness)
            {
                controller.SetAttackable(false);
            }

            // 召喚時効果
            if(CardEffectManager.I != null)
            {
                CardEffectManager.I.ActivateOnSummon(
                    controller,
                    false,
                    true
                );
            }
            else
            {
                Debug.LogWarning(
                    "CardEffectManager が未配置"
                );
            }
        }

        // =========================
        // 敵カードのクリック処理
        // =========================

        if(obj.GetComponent<EnemyBattleCardTargetClick>() == null)
        {
            obj.AddComponent<EnemyBattleCardTargetClick>();
        }

        // =========================
        // カードサイズ・配置
        // =========================

        RectTransform rt =
            obj.GetComponent<RectTransform>();

        if(rt != null)
        {
            rt.localScale = Vector3.one * 0.7f;

            rt.sizeDelta = new Vector2(160f, 230f);

            rt.anchoredPosition = Vector2.zero;
        }

        // =========================
        // UI更新
        // =========================

        handDealer.UpdateEnemyHandCountText();

        if(enemyBattleLayout != null)
        {
            enemyBattleLayout.Refresh();
            if(controller!=null&&(kingBase!=null||CardPlaySettings.Load().enabledEffect))enemyBattleLayout.PlaceImmediately(controller);
        }

        while(PresentationSequenceLock.IsLocked || IsSelectingDestroyTarget() || (CardEffectManager.I != null && (CardEffectManager.I.IsResolvingNine || CardEffectManager.I.IsResolvingSummon))) yield return null;

        yield return new WaitUntil(() => handDealer == null || !handDealer.IsWallPlacementRunning);
        if(!BattleAreaLayout.IsSpell(selectedCard)) summonCount++;

        Debug.Log(
            "敵が召喚：" +
            selectedCard.cardName +
            " (" +
            summonCount +
            "/" +
            maxSummons +
            ")"
        );

        yield return new WaitForSeconds(0.5f);

        /*
         * A・9・Jokerなどの効果で
         * 手札・リソースが変化する可能性があるため、
         * 次のループで候補を再取得する。
         */
    }

    Debug.Log(
        "敵の召喚回数上限：" +
        summonCount
    );
}

CardData SelectEnemySummonCard(
    List<CardData> summonableCards
)
{
        if(summonableCards == null ||
       summonableCards.Count == 0)
    {
        return null;
    }

    if(enemyAIBrain != null)
    {
        List<CardController> playerCards =
            TCardAIUnityBridge.GetCards(
                playerBattleArea
            );

        List<CardController> enemyCards =
            TCardAIUnityBridge.GetCards(
                enemyBattleArea
            );

        int playerWallCount =
            GetAlivePlayerWallCount();

        int enemyWallCount =
            GetAliveEnemyWallCount();

        enemyAIBrain.MaximumResourceForAI = enemyResourceManager != null ? enemyResourceManager.maxResource : 0;
        enemyAIBrain.KingRecoveriesAvailable = handDealer.EnemyKingRecoveryRemaining;
        CardData aiSelectedCard =
            enemyAIBrain.SelectSummonCard(
                handDealer.enemyHandCards,
                enemyWallCount,
                playerWallCount,
                playerCards,
                enemyCards,
                enemyResourceManager.currentResource,
                enemyBattleArea.GetComponent<BattleAreaLayout>() != null
                    ? Mathf.Clamp(enemyBattleArea.GetComponent<BattleAreaLayout>().maxCards, 1, 6) : 6
            );

        if(aiSelectedCard != null)
        {
            Debug.Log(
                "AI 1.0 召喚選択：" +
                GetCardName(aiSelectedCard)
            );
        }
        else
        {
            Debug.Log(
                "AI 1.0 召喚候補なし"
            );
        }

        return aiSelectedCard;
    }
    CardData bestCard = null;
    int bestScore = -999;

    foreach(CardData card in summonableCards)
    {
        if(card == null)
            continue;

        card.SetPowerFromName();

        int score = 0;

        string name = GetCardName(card);

// Aceは破壊対象がいないなら召喚候補から除外
if(card.power == 1 && !HasPlayerFaceCard())
{
    Debug.Log("CPU召喚除外：Ace空撃ち " + name);
    continue;
}

// Reverseは有効対象がないなら召喚候補から除外
if(IsReverseCard(card) && !HasUsefulReverseTarget())
{
    Debug.Log("CPU召喚除外：Reverse空撃ち " + name);
    continue;
}

        // Reverseカードはメリットがないなら出さない
if(IsReverseCard(card))
{
    if(HasUsefulReverseTarget())
    {
        score += 50;
    }
    else
    {
        score -= 100;
    }
}

    // Aceは破壊対象がいないなら空撃ちしない
    if(card.power == 1)
    {
        if(HasPlayerFaceCard())
        {
            score += 80;
        }
        else
        {
            score -= 100;
        }
    }

        // 前半は5を積極的にプレイ
        if(turnCount <= 10 && card.power == 5)
            score += 50;

        // 後半はKing優先
        if(turnCount > 10 &&
        GetCardName(card).Contains("K"))
            score += 45;

        // Guardカードは状況次第
        if(IsGuardCard(card))
        {
            if(HasPlayerAttackableCard())
                score += 30;
            else
                score -= 40;
        }

        // 高パワーは少し優先
        score += card.power;

        if(score > bestScore)
        {
            bestScore = score;
            bestCard = card;
        }
    }

    if(bestCard == null)
    {
        return summonableCards[
            Random.Range(
                0,
                summonableCards.Count
            )
        ];
    }

    if(bestCard == null)
    {
        Debug.Log("CPU召喚選択：候補なし");
        return summonableCards[0];
    }

    Debug.Log(
        "CPU召喚選択：" +
        GetCardName(bestCard) +
        " score=" +
        bestScore
    );

    // どれか選ばれていれば、スコアが低くても召喚する
    if(bestCard != null)
    {
        Debug.Log(
            "CPU召喚選択：" +
            GetCardName(bestCard) +
            " score=" +
            bestScore
        );

        return bestCard;
    }

    // 本当に何も選べなかった時だけランダム
    Debug.Log("CPU召喚：強制ランダム選択");

    return summonableCards[
        Random.Range(
            0,
            summonableCards.Count
        )
    ];
}

string GetCardName(CardData data)
{
    if(data == null)
        return "";

    if(!string.IsNullOrEmpty(data.cardName))
        return data.cardName;

    return data.name;
}

bool IsReverseCard(CardData card)
{
    if(card == null || card.effectTypes == null)
        return false;

    return System.Array.Exists(
        card.effectTypes,
        x => x == EffectType.TapAllEnemyBattle
    );
}

bool HasUsefulReverseTarget()
{
    // まずは仮で「プレイヤー場にカードがある時だけ有効」にする
    if(playerBattleArea == null)
        return false;

    return playerBattleArea.childCount > 0;
}

bool HasPlayerFaceCard()
{
    if(playerBattleArea == null)
        return false;

    for(int i = 0; i < playerBattleArea.childCount; i++)
    {
        CardController card =
            playerBattleArea.GetChild(i)
            .GetComponent<CardController>();

        if(card == null || card.data == null)
            continue;

        string name = GetCardName(card.data);

        if(name.Contains("J") ||
           name.Contains("Q") ||
           name.Contains("K") ||
           name.Contains("Joker"))
        {
            return true;
        }
    }

    return false;
}
bool IsGuardCard(CardData card)
{
    if(card == null)
        return false;

    if(card.effectTypes == null)
        return false;

    return System.Array.Exists(
        card.effectTypes,
        x => x == EffectType.BlockOnly
    );
}

bool HasPlayerAttackableCard()
{
    if(playerBattleArea == null)
        return false;

    for(int i = 0; i < playerBattleArea.childCount; i++)
    {
        CardController card =
            playerBattleArea.GetChild(i)
            .GetComponent<CardController>();

        if(card == null)
            continue;

        if(card.isTapped)
            continue;

        if(card.hasSummonSickness)
            continue;

        if(card.data != null &&
        card.data.effectTypes != null &&
        System.Array.Exists(
            card.data.effectTypes,
            x => x == EffectType.CannotAttack
        ))
        {
            continue;
        }

        return true;
    }

    return false;
}

IEnumerator EnemyBattlePhase()
{
    Debug.Log("=== Enemy Battle Phase ===");

    if(enemyBattleArea == null ||
       playerWallArea == null)
    {
        yield break;
    }

    if(enemyAIBrain != null) enemyAIBrain.ConfigureBattleReserve(
        handDealer != null ? handDealer.enemyHandCards : null,
        enemyResourceManager != null ? enemyResourceManager.maxResource : 0);
    enemyBattleIconsActive = true;
    SyncBattleActionIcons();
    try
    {
    // 現在の敵バトルカードをリスト化
    List<CardController> attackers =
        TCardAIUnityBridge.GetCards(
            enemyBattleArea
        );

    int playerWallCount =
        GetAlivePlayerWallCount();

    while(attackers.Count > 0)
    {
        // Replan after each battle and shield trigger using the current visible board.
        attackers.RemoveAll(card => card == null || card.transform.parent != enemyBattleArea);
        if(enemyAIBrain != null)
            attackers = enemyAIBrain.OrderAttackers(attackers, GetAlivePlayerWallCount(),
                TCardAIUnityBridge.GetCards(playerBattleArea), GetAliveEnemyWallCount(),
                TCardAIUnityBridge.GetCards(enemyBattleArea));
        if(attackers.Count == 0) break;
        CardController attacker = attackers[0];
        attackers.RemoveAt(0);
        // 攻撃途中で墓地へ送られた場合
        if(attacker == null)
            continue;

        if(attacker.gameObject == null)
            continue;

        // すでに敵場から離れている場合
        if(attacker.transform.parent != enemyBattleArea)
            continue;

        if(attacker.isTapped)
            continue;

        if(attacker.data == null)
            continue;

        if(attacker.data.effectTypes != null &&
           System.Array.Exists(
               attacker.data.effectTypes,
               x => x == EffectType.CannotAttack
           ))
        {
            Debug.Log(
                "敵の攻撃不可カードなので攻撃しない：" +
                attacker.name
            );

            continue;
        }

        if(attacker.hasSummonSickness)
        {
            Debug.Log(
                "敵カードは召喚酔い中なので攻撃不可：" +
                attacker.name
            );

            continue;
        }

        CardController restedTarget = GetEnemyRestedAttackTarget(attacker);
        if (restedTarget != null)
        {
            yield return EnemyAttackRestedCardRoutine(attacker, restedTarget);
            if (IsBattleEnded) yield break;
            continue;
        }

        if(!ShouldEnemyAttack(attacker))
        {
            Debug.Log(
                "CPU判断：攻撃見送り：" +
                attacker.data.cardName
            );

            continue;
        }

        List<RectTransform> targets =
            new List<RectTransform>();

        for(int w = 0;
            w < playerWallArea.childCount;
            w++)
        {
            RectTransform wall =
                playerWallArea.GetChild(w)
                .GetComponent<RectTransform>();

            if(wall == null || wall.GetComponentInChildren<CardController>() == null)
                continue;

            CanvasGroup cg =
                wall.GetComponent<CanvasGroup>();

            if(cg != null &&
               cg.alpha <= 0.01f)
            {
                continue;
            }

            targets.Add(wall);
        }

        // Wallがない場合は直接攻撃
        if(targets.Count == 0)
        {
            Debug.Log(
                "プレイヤーWallなし。敵が直接攻撃"
            );

            RectTransform attackerRt =
                attacker.GetComponent<RectTransform>();

            RectTransform targetRt =
                playerBattleArea != null
                ? playerBattleArea
                    .GetComponent<RectTransform>()
                : null;

            if(attackArrowManager != null &&
               attackerRt != null &&
               targetRt != null)
            {
                attackArrowManager.ShowEnemyArrow(
                    attackerRt,
                    targetRt
                );
            }

            pendingEnemyAttacker = attacker;
            pendingEnemyTargetWall = null;
            pendingEnemyRestedTarget = null;
            pendingEnemyWallTargets.Clear();
            enemyAttackBlocked = false;
            attacker.Tap();
            yield return ShowIncomingSwordPreview();
            if (!IsBattleEnded&&HasUntappedPlayerBlocker())
            {
                waitingBlockSelect = true;
                ShowBlockableCards();
                ShowNoBlockButton(attacker.GetComponent<RectTransform>());
                while (waitingBlockSelect || resolvingEnemyBlock) yield return null;
            }
            HideNoBlockButton();
            HideAllCardIcons();
            HideAttackArrow();
            bool blocked = enemyAttackBlocked;
            pendingEnemyAttacker = null;
            pendingEnemyTargetWall = null;
            waitingBlockSelect = false;
            enemyAttackBlocked = false;
            if (!blocked)
            {
                yield return PlayAttackMotion(attacker,new List<CardController>(),new List<CardController>(),null);
                if(IsBattleEnded)yield break;
                StartBattleEndResult(true);
                yield break;
            }
            yield return new WaitForSeconds(0.4f);
            continue;
        }

        // 現状は攻撃対象Wallをランダム選択
        RectTransform targetWall =
            targets[
                Random.Range(
                    0,
                    targets.Count
                )
            ];

        if(attackArrowManager != null)
        {
            attackArrowManager.ShowEnemyArrow(
                attacker.GetComponent<RectTransform>(),
                targetWall
            );
        }

        pendingEnemyAttacker = attacker;
        pendingEnemyTargetWall = targetWall.gameObject;
        pendingEnemyRestedTarget = null;
        PrepareIncomingWallTargets(attacker,pendingEnemyTargetWall,targets);
        enemyAttackBlocked = false;
        yield return ShowIncomingSwordPreview();
        if (IsBattleEnded) yield break;

        if(!IsBattleEnded&&HasUntappedPlayerBlocker())
        {
            waitingBlockSelect = true;

            ShowBlockableCards();

            ShowNoBlockButton(
                attacker.GetComponent<RectTransform>()
            );

            Debug.Log(
                "ブロックするカードを選んでください"
            );

            while(waitingBlockSelect || resolvingEnemyBlock)
            {
                yield return null;
            }

            HideNoBlockButton();
            HideAttackArrow();

            if(enemyAttackBlocked)
            {
                // 戦闘解決で攻撃カードが
                // 墓地へ送られている可能性がある
                if(attacker != null &&
                   attacker.transform.parent ==
                   enemyBattleArea)
                {
                    attacker.Tap();
                }

                enemyAttackBlocked = false;

                yield return new WaitForSeconds(
                    0.4f
                );

                continue;
            }
        }
        else
        {
            Debug.Log(
                "ブロッカーなし：Wallを自動破壊"
            );

            HideNoBlockButton();
            HideAttackArrow();
        }

        if (handDealer != null && pendingEnemyTargetWall != null)
        {
            var wallTargets = IncomingWallTargets();
            yield return EnemyWallAttackMotion(attacker,wallTargets);
        }
        // Shield Triggerなどで攻撃カードが
        // 墓地へ送られた可能性を考慮
        if(attacker != null &&
           attacker.transform.parent ==
           enemyBattleArea)
        {
            attacker.Tap();
        }

        pendingEnemyAttacker = null;
        pendingEnemyTargetWall = null;
        enemyAttackBlocked = false;
        waitingBlockSelect = false;

        yield return new WaitForSeconds(0.4f);
    }
    }
    finally
    {
        enemyBattleIconsActive = false;
        SyncBattleActionIcons();
    }
}

bool ShouldEnemyAttack(
    CardController attacker
)
{
    // DEBUG：召喚したQは必ず攻撃する
    if(debugForceEnemyQ &&
    attacker != null &&
    attacker.data != null &&
    GetCardName(attacker.data).Contains("Q"))
    {
        Debug.Log("DEBUG：Qの攻撃を強制実行");
        return true;
    }

    if(attacker == null ||
       attacker.data == null)
    {
        return false;
    }

    int playerWallCount =
        GetAlivePlayerWallCount();

    if(enemyAIBrain != null)
    {
        List<CardController> playerCards =
            TCardAIUnityBridge.GetCards(
                playerBattleArea
            );

        List<CardController> enemyCards =
            TCardAIUnityBridge.GetCards(
                enemyBattleArea
            );

        enemyAIBrain.DefensiveWallCount = GetAliveEnemyWallCount();
        return enemyAIBrain.ShouldAttack(
            attacker,
            playerWallCount,
            playerCards,
            enemyCards
        );
    }

    //=========================
    // AI Brainがない場合の旧処理
    //=========================

    attacker.data.SetPowerFromName();

    if(playerWallCount <= 0)
        return true;

    if(playerWallCount <= 1)
        return true;

    if(IsMonarchCard(attacker.data))
        return true;

    if(attacker.data.name.Contains("K"))
        return true;

    if(attacker.data.name.Contains("Joker"))
        return true;

    if(playerWallCount >= 4 &&
       attacker.data.power < 9)
    {
        return false;
    }

    if(attacker.data.power >= 9)
        return true;

    return false;
}

int GetAlivePlayerWallCount()
{
    if(playerWallArea == null)
        return 0;

    int count = 0;

    for(int i = 0; i < playerWallArea.childCount; i++)
    {
        if (playerWallArea.GetChild(i).GetComponentInChildren<CardController>() == null) continue;
        CanvasGroup cg =
            playerWallArea.GetChild(i)
            .GetComponent<CanvasGroup>();

        if(cg != null && cg.alpha <= 0.01f)
            continue;

        count++;
    }

    return count;
}

bool IsMonarchCard(CardData card)
{
    if(card == null)
        return false;

    if(card.effectTypes == null)
        return false;

    return System.Array.Exists(
        card.effectTypes,
        x => x == EffectType.DoubleWallBreak
    );
}    void LayoutEnemyBattleCards()
    {
        if(enemyBattleArea == null)
            return;

        int count = enemyBattleArea.childCount;

        if(count == 0)
            return;

        float spacing = 140f;

        float startX = -spacing * (count - 1) / 2f;

        for(int i = 0; i < count; i++)
        {
            RectTransform rt =
                enemyBattleArea.GetChild(i)
                .GetComponent<RectTransform>();

            if(rt == null)
                continue;

            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(120f, 170f);
            rt.anchoredPosition =
                new Vector2(startX + spacing * i, 0f);
        }
    }

    GameObject GetRandomPlayerWall()
    {
        if(playerWallArea == null)
            return null;

        List<GameObject> wallSlots = new List<GameObject>();

        for(int i = 0; i < playerWallArea.childCount; i++)
        {
            Transform slot = playerWallArea.GetChild(i);

            CardController card =
                slot.GetComponent<CardController>();

            if(card == null)
                card = slot.GetComponentInChildren<CardController>();

            if(card != null)
            {
                wallSlots.Add(slot.gameObject);
            }
        }

        if(wallSlots.Count == 0)
            return null;

        int index = Random.Range(0, wallSlots.Count);
        return wallSlots[index];
    }

void ShowEnemyAttackArrow(GameObject attacker, GameObject target)
{
    Debug.Log("敵赤矢印表示処理");

    if(attackArrowManager == null)
    {
        attackArrowManager =
            FindFirstObjectByType<AttackArrowManager>();
    }

    if(attackArrowManager == null)
    {
        Debug.LogWarning("AttackArrowManager が見つからない");
        return;
    }

    Debug.Log("使用中の矢印 = " + attackArrowManager.name);

    attackArrowManager.SetArrowColor(Color.red);

    RectTransform from =
        attacker.GetComponent<RectTransform>();

    RectTransform to =
        target.GetComponent<RectTransform>();

    attackArrowManager.ShowArrow(from, to);
}

    void UntapEnemyBattleCards()
    {
        if(enemyBattleArea == null)
        {
            Debug.LogWarning("enemyBattleArea が未設定");
            return;
        }

        for(int i = 0; i < enemyBattleArea.childCount; i++)
        {
            CardController card =
                enemyBattleArea.GetChild(i)
                .GetComponent<CardController>();

            if(card != null)
            {
                card.Untap();
            }
        }

        Debug.Log("敵バトルカードをアンタップ");
    }

        IEnumerator ShowTurnLogo(
        GameObject logo,
        AudioClip se,
        bool opponent = false, bool extra = false
    )
    {
        // Refresh the field as the turn begins, before its logo and draw animation.
        if(opponent)UntapEnemyBattleCards();else if(playerBattleArea!=null)UntapPlayerBattleCards();
        if(extra){yield return ExtraTurnPresentation.Play(this,opponent,se);yield break;}
        var signalSettings = TurnSignalSettings.Load();
        if (signalSettings != null && !signalSettings.enabledEffect)
        {
            if (seSource != null && se != null) seSource.PlayOneShot(se);
            yield break;
        }
        if (TurnSignalPresentation.CanPlay(this, opponent))
        {
            yield return TurnSignalPresentation.Play(this, opponent, se);
            yield break;
        }
        // Keep the legacy fade as a fallback if the AE asset is unavailable.
        if(logo == null)
            yield break;

        logo.SetActive(true);

        CanvasGroup cg =
            logo.GetComponent<CanvasGroup>();

        if(cg == null)
            cg =
                logo.AddComponent<CanvasGroup>();

        cg.alpha = 0f;

        if(seSource != null && se != null)
        {
            seSource.PlayOneShot(se);
        }

        float t = 0f;

        // フェードイン
        while(t < 0.3f)
        {
            t += Time.deltaTime;

            cg.alpha =
                Mathf.Lerp(
                    0f,
                    1f,
                    t/0.3f
                );

            yield return null;
        }

        yield return new WaitForSeconds(0.7f);

        t = 0f;

        // フェードアウト
        while(t < 0.3f)
        {
            t += Time.deltaTime;

            cg.alpha =
                Mathf.Lerp(
                    1f,
                    0f,
                    t/0.3f
                );

            yield return null;
        }

        logo.SetActive(false);
    }

    GameObject GetRandomPlayerBlocker()
    {
        if(playerBattleArea == null)
            return null;

        List<GameObject> blockers =
            new List<GameObject>();

        for(int i = 0; i < playerBattleArea.childCount; i++)
        {
            CardController card =
                playerBattleArea.GetChild(i)
                .GetComponent<CardController>();

            if(card == null)
                continue;

            if(card.isTapped)
                continue;

            blockers.Add(card.gameObject);
        }

        if(blockers.Count == 0)
            return null;

        return blockers[
            Random.Range(0, blockers.Count)
        ];
    }

    public void SelectBlocker(GameObject blocker)
    {
        if(!waitingBlockSelect)
            return;

        if(blocker == null)
            return;

        CardController blockerCard =
            blocker.GetComponent<CardController>();

        if(blockerCard == null)
            return;

        if (playerBattleArea == null || !blockerCard.transform.IsChildOf(playerBattleArea) ||
            !CardActionIcon.CanBlock(blockerCard)) return;

        if(blockerCard.isTapped)
        {
            Debug.Log("タップ済みカードはブロック不可");
            return;
        }

        if(!DefenseSelectionActive)return;
        if(RequestDefenseConfirmation(blockerCard,()=>SelectBlocker(blocker)))return;

        enemyAttackBlocked = true;
        waitingBlockSelect = false;

        HideAllCardIcons();

        resolvingEnemyBlock = true;
        StartCoroutine(
            BlockRoutine(blocker)
        );
    }
    IEnumerator BlockRoutine(GameObject blocker)
    {
        try
        {
        HideAttackArrow();

        if(blocker != null)
        {
            yield return StartCoroutine(
                PlayAttackBattleMotion(pendingEnemyAttacker,blocker.GetComponent<CardController>(),true)
            );

            CardController blockerCard =
                blocker.GetComponent<CardController>();

            ResolveCardBattle(
                pendingEnemyAttacker,
                blockerCard
            );

            pendingEnemyAttacker = null;
            pendingEnemyTargetWall = null;
            pendingEnemyRestedTarget = null;

            yield break;
        }

        // ブロッカーなしなら既存Wall破壊処理
        if(pendingEnemyTargetWall != null)
        {
            if(handDealer != null)
            {
                handDealer.DamagePlayerWall(
                    pendingEnemyTargetWall
                );
            }
        }

        pendingEnemyAttacker = null;
        pendingEnemyTargetWall = null;
        pendingEnemyRestedTarget = null;
            }
        finally { resolvingEnemyBlock = false; }
    }
    public bool IsWaitingBlockSelect()
    {
        return waitingBlockSelect;
    }

    IEnumerator PlayBlockerSlash(GameObject blocker)
    {
        if(blocker == null)
            yield break;

        RectTransform blockerRt =
            blocker.GetComponent<RectTransform>();

        if(blockerSlashPrefab != null &&
        blockerRt != null)
        {
            GameObject slash =
                Instantiate(
                    blockerSlashPrefab,
                    blockerRt
                );

            RectTransform slashRt =
                slash.GetComponent<RectTransform>();

            if(slashRt != null)
            {
                slashRt.anchorMin = new Vector2(0.5f, 0.5f);
                slashRt.anchorMax = new Vector2(0.5f, 0.5f);
                slashRt.pivot = new Vector2(0.5f, 0.5f);
                slashRt.anchoredPosition = Vector2.zero;
                slashRt.localScale = Vector3.one;
            }

            Destroy(slash, 0.35f);
        }

        if(seSource != null && slashSE != null)
            seSource.PlayOneShot(slashSE);

        yield return new WaitForSeconds(0.25f);
    }

bool HasUntappedPlayerBlocker()
{
    if(playerBattleArea==null)return false;
    foreach(Transform child in playerBattleArea)
        if(child.gameObject.activeInHierarchy&&CardActionIcon.CanBlock(child.GetComponent<CardController>()))return true;
    return false;
}

    void ShowNoBlockButton(RectTransform attackerRt)
    {
        // The new button lives above the hand on the defense presentation canvas.
        if(noBlockButton!=null)noBlockButton.SetActive(false);
        SyncDefenseSelectionPresentation();
    }

    void HideNoBlockButton()
    {
        if(noBlockButton != null)
            noBlockButton.SetActive(false);
    }
void ShowBlockableCards()
{
    if(playerBattleArea == null)
        return;

    for(int i = 0; i < playerBattleArea.childCount; i++)
    {
        CardController card =
            playerBattleArea.GetChild(i)
            .GetComponent<CardController>();

        if(card == null)
            continue;

        if(card.isTapped)
            continue;

        if(card.data == null)
            continue;

        bool canBlock =
            card.data.effectTypes != null &&
            System.Array.Exists(
                card.data.effectTypes,
                x => x == EffectType.BlockOnly
            );

        if(!canBlock)
            continue;

        CardActionIcon icon =
            card.GetComponent<CardActionIcon>();

        if(icon != null)
        {
            icon.ShowBlockIcon();
        }
    }

    Debug.Log("ブロック可能カード表示");
}

    void HideAllCardIcons()
    {
        CardController[] cards =
            FindObjectsByType<CardController>(
                FindObjectsSortMode.None
            );

        foreach(CardController card in cards)
        {
            CardActionIcon icon =
                card.GetComponent<CardActionIcon>();

            if(icon != null)
            {
                icon.HideAll();
            }
        }
    }
    public void OnNoBlockButtonClicked()
    {
        if(!waitingBlockSelect)
            return;

        if(!DefenseSelectionActive)return;
        if(RequestDefenseConfirmation(null,OnNoBlockButtonClicked))return;

        Debug.Log("ブロックしない");

        enemyAttackBlocked = false;
        waitingBlockSelect = false;

        HideNoBlockButton();
    }

    void SendToGraveyard(GameObject cardObj, Transform graveyard, bool destroyed = false)
    {
        if(cardObj == null)
            return;

        if (destroyed) PetalDestructionPresentation.Play(cardObj.GetComponent<CardController>());
        Debug.Log("SendToGraveyard 実行：" + cardObj.name);

        if(graveyard == null)
        {
            Destroy(cardObj);
            return;
        }

        StackedCard stacked =
            cardObj.GetComponent<StackedCard>();

        if(stacked != null &&
        stacked.baseCard != null)
        {
            GameObject baseCard =
                stacked.baseCard;

            stacked.baseCard = null;

            SendToGraveyard(
                baseCard,
                graveyard
            );
        }

        // Cancel both field movement and CCP's child hover/scale animations.
        foreach(Transform visual in cardObj.GetComponentsInChildren<Transform>(true))
            visual.DOKill();
        CCP.Card proCard = cardObj.GetComponent<CCP.Card>();
        if(proCard != null)
        {
            proCard.enabled = false;
            if(proCard.parentCardGroup != null) proCard.parentCardGroup.RemoveCard(proCard);
            proCard.isBeingMovedManually = true;
        }
        CardDrag graveDrag = cardObj.GetComponent<CardDrag>();
        if(graveDrag != null) graveDrag.enabled = false;

        bool arrived = cardObj.transform.parent != graveyard;
        cardObj.transform.SetParent(graveyard, false);
        cardObj.transform.SetAsLastSibling();

        RectTransform rt =
            cardObj.GetComponent<RectTransform>();

        if(rt != null)
        {
            FitGraveyardCard(rt, graveyard);
        }

        LayoutElement layout =
            cardObj.GetComponent<LayoutElement>();

        if(layout == null)
            layout = cardObj.AddComponent<LayoutElement>();

        // 墓地ではカードを同じ位置に重ね、親のLayout Groupによる
        // サイズ上書きを受けないようにする。
        layout.ignoreLayout = true;

        CardController card =
            cardObj.GetComponent<CardController>();

        if(card != null)
        {
            card.Untap();
            card.SetAttackable(false);
        }

        CanvasGroup cg =
            cardObj.GetComponent<CanvasGroup>();

        if(cg == null)
            cg = cardObj.AddComponent<CanvasGroup>();

        cg.alpha = 1f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        CardDrag drag =
            cardObj.GetComponent<CardDrag>();

        if(drag != null)
            drag.enabled = false;

        BattleCardClick click =
            cardObj.GetComponent<BattleCardClick>();

        if(click != null)
            click.enabled = false;

        CardActionIcon icon =
            cardObj.GetComponent<CardActionIcon>();

        if(icon != null)
            icon.HideAll();

        SyncGraveyardCardSizes(graveyard);
        if (arrived && rt != null) PlayDiscardArrival(graveyard, rt);
    }

    const int DiscardArrivalColumns = 7;
    const int DiscardArrivalFrames = 49;
    const float DiscardArrivalFps = 60f;
    const float DiscardArrivalTileWidth = 192f;
    const float DiscardArrivalTileHeight = 234f;
    const float DiscardArrivalPreviewScale = .76f / 164f;

    sealed class DiscardArrival
    {
        public RawImage Image;
        public float StartedAt;
    }

    readonly Dictionary<Transform, DiscardArrival> discardArrivals = new Dictionary<Transform, DiscardArrival>();
    Texture2D discardArrivalAtlas;

    void PlayDiscardArrival(Transform pile, RectTransform card)
    {
        if (!isActiveAndEnabled || !card.gameObject.activeInHierarchy) return;
        if (discardArrivalAtlas == null)
            discardArrivalAtlas = Resources.Load<Texture2D>("TCardField/DiscardArrival");
        if (discardArrivalAtlas == null) return;

        bool create = !discardArrivals.TryGetValue(pile, out DiscardArrival arrival) || arrival.Image == null;
        if (create)
        {
            var visual = new GameObject("Discard arrival", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
            visual.layer = pile.gameObject.layer;
            visual.GetComponent<LayoutElement>().ignoreLayout = true;
            arrival = new DiscardArrival { Image = visual.GetComponent<RawImage>() };
            arrival.Image.texture = discardArrivalAtlas;
            arrival.Image.raycastTarget = false;
            arrival.Image.maskable = false;
            visual.transform.SetParent(pile, false);
            discardArrivals[pile] = arrival;
        }

        var effect = arrival.Image.rectTransform;
        var discardSurface=pile.Find("GraveBackground");
        effect.SetParent(discardSurface!=null&&discardSurface.GetComponent<DiscardZoneView>()!=null?discardSurface:card, false);
        effect.anchorMin = effect.anchorMax = new Vector2(.5f, .5f);
        effect.pivot = new Vector2(.5f, 1f - 608f / 780f);
        effect.sizeDelta = new Vector2(640f, 780f) * (card.rect.width * DiscardArrivalPreviewScale);
        effect.position = card.TransformPoint(card.rect.center);
        effect.SetAsLastSibling();
        arrival.StartedAt = Time.unscaledTime;
        SampleDiscardArrival(arrival.Image, 0);
        if (create) StartCoroutine(AnimateDiscardArrival(pile, arrival));
    }

    IEnumerator AnimateDiscardArrival(Transform pile, DiscardArrival arrival)
    {
        while (pile != null && pile.gameObject.activeInHierarchy && arrival.Image != null)
        {
            int frame = (int)((Time.unscaledTime - arrival.StartedAt) * DiscardArrivalFps);
            if (frame >= DiscardArrivalFrames) break;
            SampleDiscardArrival(arrival.Image, frame);
            yield return null;
        }
        discardArrivals.Remove(pile);
        if (arrival.Image != null) Destroy(arrival.Image.gameObject);
    }

    void ClearDiscardArrivals()
    {
        foreach (var arrival in discardArrivals.Values)
            if (arrival.Image != null) Destroy(arrival.Image.gameObject);
        discardArrivals.Clear();
    }

    static void SampleDiscardArrival(RawImage image, int frame)
    {
        float insetX = .5f / DiscardArrivalTileWidth;
        float insetY = .5f / DiscardArrivalTileHeight;
        image.uvRect = new Rect(
            (frame % DiscardArrivalColumns + insetX) / DiscardArrivalColumns,
            (DiscardArrivalColumns - 1 - frame / DiscardArrivalColumns + insetY) / DiscardArrivalColumns,
            (1f - 2f * insetX) / DiscardArrivalColumns,
            (1f - 2f * insetY) / DiscardArrivalColumns);
    }


    void FitGraveyardCard(RectTransform cardRect, Transform graveyard)
    {
        RectTransform background = graveyard.Find("GraveBackground") as RectTransform;
        Vector2 size = GetDiscardCardSize(graveyard);
        if(background != null)
        {
            background.localRotation = Quaternion.identity;
            background.localScale = Vector3.one;
            background.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            background.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        }
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.localRotation = Quaternion.identity;
        cardRect.localScale = Vector3.one;
        cardRect.sizeDelta = size;
        cardRect.anchoredPosition3D = Vector3.zero;
        if(background != null) cardRect.position = background.TransformPoint(background.rect.center);

        CardController card = cardRect.GetComponent<CardController>();
        if(card == null || card.artworkImage == null) return;
        // Normalize the complete image path, including CCP's scaled visual container.
        // The image then occupies exactly the shared graveyard size for either prefab.
        card.artworkImage.preserveAspect = false;
        Transform visual = card.artworkImage.transform;
        while(visual != null)
        {
            AspectRatioFitter aspect = visual.GetComponent<AspectRatioFitter>();
            if(aspect != null) aspect.enabled = false;
            ContentSizeFitter fitter = visual.GetComponent<ContentSizeFitter>();
            if(fitter != null) fitter.enabled = false;
            LayoutGroup layoutGroup = visual.GetComponent<LayoutGroup>();
            if(layoutGroup != null) layoutGroup.enabled = false;
            if(visual == cardRect) break;
            RectTransform imageRect = visual as RectTransform;
            if(imageRect != null)
            {
                imageRect.anchorMin = Vector2.zero;
                imageRect.anchorMax = Vector2.one;
                imageRect.pivot = new Vector2(0.5f, 0.5f);
                imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
                imageRect.localRotation = Quaternion.identity;
                imageRect.localScale = Vector3.one;
            }
            visual = visual.parent;
        }
    }

    void SyncGraveyardCardSizes()
    {
        SyncGraveyardCardSizes(playerGraveyard);
        SyncGraveyardCardSizes(enemyGraveyard);
    }

    void SyncGraveyardCardSizes(Transform graveyard)
    {
        if(graveyard == null) return;
        RectTransform deck=handDealer!=null?(graveyard==enemyGraveyard?handDealer.enemyDeckPosition:handDealer.deckPosition):null;
        if(deck!=null)
        {
            var bg=graveyard.Find("GraveBackground") as RectTransform;
            var zone=graveyard as RectTransform;
            Vector3 center=bg!=null?bg.TransformPoint(bg.rect.center):zone!=null?zone.TransformPoint(zone.rect.center):graveyard.position;
            Vector3 position=graveyard.position;
            position.y+=OpeningShuffleView.DealPosition(deck).y-center.y;
            graveyard.position=position;
        }
        var size=GetDiscardCardSize(graveyard);
        var background=graveyard.Find("GraveBackground") as RectTransform;
        if(background!=null){background.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);background.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.y);}
        Transform top=null;
        foreach(Transform child in graveyard)if(child.TryGetComponent<CardController>(out _))top=child;
        var discardView=DiscardZoneView.Ensure(graveyard,background);
        discardView.Show(top!=null?top.GetComponent<CardController>():null,size);
        bool customDiscard=discardView.IsReady;
        foreach(Transform child in graveyard)
        {
            if(!child.TryGetComponent<CardController>(out _))continue;
            bool visible=child==top;
            var cg=child.GetComponent<CanvasGroup>();if(cg==null)cg=child.gameObject.AddComponent<CanvasGroup>();
            cg.alpha=visible&&!customDiscard?1:0;cg.blocksRaycasts=false;cg.interactable=false;
            // Keep history/data while the zone renders the latest artwork under its emblem.
            if(child.gameObject.activeSelf!=visible)child.gameObject.SetActive(visible);
            if(!visible)continue;
            var layout=child.GetComponent<LayoutElement>();if(layout!=null)layout.ignoreLayout=true;
            if(child is RectTransform rt)FitGraveyardCard(rt,graveyard);
        }
    }
    public Vector2 GetDiscardCardSize(Transform graveyard)
    {
        RectTransform deck=handDealer!=null?(graveyard==enemyGraveyard?handDealer.enemyDeckPosition:handDealer.deckPosition):null;
        if(deck==null||graveyard==null)return new Vector2(Mathf.Max(1,graveyardCardSize.x),Mathf.Max(1,graveyardCardSize.y));
        Vector3 right=deck.TransformVector(Vector3.right*deck.rect.width),up=deck.TransformVector(Vector3.up*deck.rect.height);
        var stack=OpeningShuffleView.ForDeck(deck);
        if(stack!=null&&stack.OverlayCanvas!=null&&stack.RenderedCardSize.x>0&&stack.RenderedCardSize.y>0)
        {
            right=stack.OverlayCanvas.transform.TransformVector(Vector3.right*stack.RenderedCardSize.x);
            up=stack.OverlayCanvas.transform.TransformVector(Vector3.up*stack.RenderedCardSize.y);
        }
        return new Vector2(Mathf.Max(1,graveyard.InverseTransformVector(right).magnitude),Mathf.Max(1,graveyard.InverseTransformVector(up).magnitude));
    }
void ResolveCardBattle(CardController attacker, CardController defender)
{
    Debug.Log("ResolveCardBattle 呼ばれた");

    if(attacker == null || defender == null)
        return;

    if(attacker.data == null || defender.data == null)
    {
        Debug.LogWarning("data が null");
        return;
    }

    attacker.data.SetPowerFromName();
    defender.data.SetPowerFromName();
    // Blocking rests the defender even when it survives combat.
    defender.Tap();

    int attackerPower = attacker.data.power;
    int defenderPower = defender.data.power;

    if(GameSettings.IsAdvancedRule)
    {
        int attackerBonus =
            GetSuitBattleBonus(
                attacker.data.suit,
                defender.data.suit
            );

        int defenderBonus =
            GetSuitBattleBonus(
                defender.data.suit,
                attacker.data.suit
            );

        attackerPower += attackerBonus;
        defenderPower += defenderBonus;

        Debug.Log(
            "SECRETスート補正：" +
            attacker.data.suit +
            " +" + attackerBonus +
            " / " +
            defender.data.suit +
            " +" + defenderBonus
        );
    }

    Transform attackerGrave =
        attacker.transform.IsChildOf(playerBattleArea)
        ? playerGraveyard
        : enemyGraveyard;

    Transform defenderGrave =
        defender.transform.IsChildOf(playerBattleArea)
        ? playerGraveyard
        : enemyGraveyard;

    if(HasSpecialWin(attacker, defender))
    {
        Debug.Log("攻撃側 特殊勝利");

        SendToGraveyard(defender.gameObject, defenderGrave, destroyed: true);

        return;
    }

    if(HasSpecialWin(defender, attacker))
    {
        Debug.Log("防御側 特殊勝利");

        SendToGraveyard(attacker.gameObject, attackerGrave, destroyed: true);

        return;
    }

    Debug.Log(
        "バトル判定: " +
        attacker.data.name +
        "(" + attackerPower + ") vs " +
        defender.data.name +
        "(" + defenderPower + ")"
    );

    if(attackerPower > defenderPower)
    {
        SendToGraveyard(defender.gameObject, defenderGrave, destroyed: true);
    }
    else if(attackerPower < defenderPower)
    {
        SendToGraveyard(attacker.gameObject, attackerGrave, destroyed: true);
    }
    else
    {
        SendToGraveyard(attacker.gameObject, attackerGrave, destroyed: true);

        SendToGraveyard(defender.gameObject, defenderGrave, destroyed: true);
    }
}

int GetSuitBattleBonus(Suit mySuit, Suit enemySuit)
{
    if(mySuit == Suit.Spade &&
       enemySuit == Suit.Heart)
        return 2;

    if(mySuit == Suit.Heart &&
       enemySuit == Suit.Club)
        return 2;

    if(mySuit == Suit.Club &&
       enemySuit == Suit.Diamond)
        return 2;

    if(mySuit == Suit.Diamond &&
       enemySuit == Suit.Spade)
        return 2;

    return 0;
}

string GetSuitFromCardName(string cardName)
{
    if(string.IsNullOrEmpty(cardName))
        return "";

    if(cardName.Contains("Spade"))
        return "Spade";

    if(cardName.Contains("Heart"))
        return "Heart";

    if(cardName.Contains("Club"))
        return "Club";

    if(cardName.Contains("Diamond"))
        return "Diamond";

    return "";
}
    CardController pendingDestroySelfCard;
    bool isSelectingDestroyTarget = false;
    bool resolvingEnemyAce;

public void StartSelectEnemyBattleToDestroy(
    CardController selfCard
)
{
    if(selfCard == null || selfCard.data == null)
        return;

    // 破壊効果を持たないカードから選択モードを開始させない。
    bool hasDestroyEffect =
        selfCard.data.effectTypes != null &&
        System.Array.Exists(
            selfCard.data.effectTypes,
            x => x == EffectType.DestroyOneEnemyBattle
        );

    if(!hasDestroyEffect)
    {
        Debug.LogWarning("選択破壊効果を持たないカードからの開始要求を拒否");
        return;
    }

    bool sourceIsEnemy = enemyBattleArea != null && selfCard.transform.IsChildOf(enemyBattleArea);
    Transform opponents = sourceIsEnemy ? playerBattleArea : enemyBattleArea;
    if (TCardAIUnityBridge.GetCards(opponents).Count == 0)
    {
        SendCardToOwnGraveyard(selfCard);
        return;
    }
    pendingDestroySelfCard = selfCard;
    isSelectingDestroyTarget = true;

    Debug.Log(
        "破壊効果発動カード：" +
        GetCardName(selfCard.data)
    );

    bool isEnemyCard =
        enemyBattleArea != null &&
        selfCard.transform.IsChildOf(enemyBattleArea);

    Debug.Log("A効果 isEnemyCard = " + isEnemyCard);

    if(aceSelectionEffect != null) Destroy(aceSelectionEffect.gameObject);
    Canvas spellCanvas = selfCard.GetComponentInParent<Canvas>();
    if(spellCanvas != null)
    {
        GameObject fx = new GameObject("Ace Selection Effect", typeof(RectTransform));
        fx.layer = spellCanvas.rootCanvas.gameObject.layer;
        fx.transform.SetParent(spellCanvas.rootCanvas.transform, false);
        aceSelectionEffect = fx.AddComponent<AceSelectionEffect>();
        aceSelectionEffect.Initialize(this, isEnemyCard ? playerBattleArea : enemyBattleArea,
            isEnemyCard, aceCastSE, aceWaitingSE, aceSEVolume);
    }

    if(isEnemyCard)
    {
        StartCoroutine(ResolveEnemyAceAfterCue(selfCard));
        return;
    }

    Debug.Log("破壊する敵カードを選択してください");
}

IEnumerator ResolveEnemyAceAfterCue(CardController selfCard)
{
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, enemyAceSelectionDuration));
        if(!isSelectingDestroyTarget || pendingDestroySelfCard != selfCard) yield break;
        CardController target =
            GetCpuDestroyTargetFromPlayerBattle();

        if(target == null)
        {
            Debug.Log("CPU A効果：破壊対象なし");

            SendCardToOwnGraveyard(selfCard);

            pendingDestroySelfCard = null;
            isSelectingDestroyTarget = false;
            yield break;
        }

        Debug.Log(
            "CPU A効果：破壊対象 = " +
            GetCardName(target.data)
        );

        resolvingEnemyAce = true;
        try { TrySelectDestroyTarget(target); }
        finally { resolvingEnemyAce = false; }
}

CardController GetCpuDestroyTargetFromPlayerBattle()
{
    if(playerBattleArea == null)
        return null;

    CardController plannedTarget = enemyAIBrain != null ? enemyAIBrain.ConsumePlannedDestroyTarget() : null;
    if(plannedTarget != null && plannedTarget.transform.parent == playerBattleArea)
        return plannedTarget;

    if(enemyAIBrain != null)
        return enemyAIBrain.SelectDestroyTarget(
            TCardAIUnityBridge.GetCards(playerBattleArea),
            TCardAIUnityBridge.GetCards(enemyBattleArea),
            GetAlivePlayerWallCount(), GetAliveEnemyWallCount());
    CardController bestTarget = null;
    int bestScore = -999;

    for(int i = 0; i < playerBattleArea.childCount; i++)
    {
        CardController card =
            playerBattleArea.GetChild(i)
            .GetComponent<CardController>();

        if(card == null || card.data == null)
            continue;

        card.data.SetPowerFromName();

        int score = card.data.power;

        string name = GetCardName(card.data);

        if(name.Contains("Joker"))
            score += 100;

        if(name.Contains("K"))
            score += 80;

        if(name.Contains("Q"))
            score += 60;

        if(name.Contains("J"))
            score += 50;

        if(score > bestScore)
        {
            bestScore = score;
            bestTarget = card;
        }
    }

    return bestTarget;
}

public bool TrySelectDestroyTarget(
    CardController target
)
{
    // 通常のカードタップから直接呼ばれても破壊しない。
    if(!isSelectingDestroyTarget)
    {
        Debug.Log("選択破壊モードではないため、カードタップを無視");
        return false;
    }

    if(target == null || target.data == null)
        return false;

    if(pendingDestroySelfCard == null ||
       pendingDestroySelfCard.data == null)
    {
        Debug.LogWarning("選択破壊の発動元がないため処理を中止");
        isSelectingDestroyTarget = false;
        pendingDestroySelfCard = null;
        return false;
    }

    bool sourceIsEnemy =
        enemyBattleArea != null &&
        pendingDestroySelfCard.transform.IsChildOf(enemyBattleArea);

    bool sourceIsPlayer =
        playerBattleArea != null &&
        pendingDestroySelfCard.transform.IsChildOf(playerBattleArea);

    if(sourceIsEnemy && !resolvingEnemyAce) return false;

    bool targetIsValidOpponent =
        (sourceIsEnemy &&
         playerBattleArea != null &&
         target.transform.IsChildOf(playerBattleArea)) ||
        (sourceIsPlayer &&
         enemyBattleArea != null &&
         target.transform.IsChildOf(enemyBattleArea));

    if(!targetIsValidOpponent || target == pendingDestroySelfCard)
    {
        Debug.Log("選択破壊の対象外カードをタップしたため無視");
        return false;
    }

    if (sourceIsPlayer && RequestPlayerDecision("destroy-target:" + target.GetInstanceID(),
        $"Destroy {GetCardName(target.data).Replace('_', ' ')}?", () => TrySelectDestroyTarget(target),
        cancel: () => aceSelectionEffect?.ClearPreview(),
        opened: () => aceSelectionEffect?.Preview(target), focusCard: target)) return true;

    Debug.Log(
        "選択破壊：" +
        GetCardName(target.data)
    );

    Debug.Log(
        "A自身：" +
        (
            pendingDestroySelfCard != null
            ? GetCardName(pendingDestroySelfCard.data)
            : "NULL"
        )
    );

    // Close selection immediately, but let the approved AE focus land before moving cards.
    isSelectingDestroyTarget = false;
    CardController source = pendingDestroySelfCard;
    pendingDestroySelfCard = null;
    AceSelectionEffect focus = aceSelectionEffect;
    if (focus != null) focus.Confirm(target);
    if (focus != null && focus.IsConfirming)
        StartCoroutine(ResolveAceAfterFocus(target, source, sourceIsEnemy, focus));
    else
        FinishAceDestruction(target, source, sourceIsEnemy);
    return true;
}

IEnumerator ResolveAceAfterFocus(CardController target, CardController source, bool sourceIsEnemy, AceSelectionEffect focus)
{
    yield return new WaitForSecondsRealtime(focus.ResolveDelay);
    if (focus != null) focus.ReleaseCardVisual();
    if (!IsBattleEnded) FinishAceDestruction(target, source, sourceIsEnemy);
    if(focus!=null&&focus.UsesAfterglow)Destroy(focus.gameObject);
}

void FinishAceDestruction(CardController target, CardController source, bool sourceIsEnemy)
{
    // A scene change or another effect must not send a stale card to the wrong graveyard.
    Transform ownArea = sourceIsEnemy ? enemyBattleArea : playerBattleArea;
    Transform targetArea = sourceIsEnemy ? playerBattleArea : enemyBattleArea;
    if (target != null && targetArea != null && target.transform.IsChildOf(targetArea))
        SendCardToOwnGraveyard(target, destroyed: !(AceSelectionSettings.Load().useAfterglow&&AceAfterglowClip.Available));
    if (source != null && ownArea != null && source.transform.IsChildOf(ownArea))
        SendToGraveyard(source.gameObject, sourceIsEnemy ? enemyGraveyard : playerGraveyard);
}

public bool IsSelectingDestroyTarget()
{
    return isSelectingDestroyTarget;
}
    public void JokerClearBattleArea(CardController summonedJoker)
    {
        if (summonedJoker == null) return;
        bool sourceIsEnemy = enemyBattleArea != null && summonedJoker.transform.IsChildOf(enemyBattleArea);
        bool sourceIsPlayer = playerBattleArea != null && summonedJoker.transform.IsChildOf(playerBattleArea);
        if (!sourceIsEnemy && !sourceIsPlayer) return;
        // Snapshot both sides before moving cards; leave only the Joker that activated the effect.
        var targets = TCardAIUnityBridge.GetCards(playerBattleArea);
        targets.AddRange(TCardAIUnityBridge.GetCards(enemyBattleArea));
        int cleared = 0;
        foreach (var target in targets)
        {
            if (target == null || target == summonedJoker) continue;
            SendCardToOwnGraveyard(target, destroyed: true);
            cleared++;
        }
        if (cleared > 0 && PetalDestructionPresentation.ActiveCount > 0)
            JokerArrivalPresentation.Begin(summonedJoker);
        else SwiftPlayPresentation.Begin(summonedJoker);
        Debug.Log("JOKER: both fields cleared except source (" + cleared + ")");
    }
    bool HasSpecialWin(
        CardController attacker,
        CardController target
    )
    {
        if(attacker == null ||
        attacker.data == null ||
        target == null ||
        target.data == null)
        {
            return false;
        }

        if(attacker.data.effectTypes == null)
            return false;

        target.data.SetPowerFromName();
        attacker.data.SetPowerFromName(); if(attacker.data.suit!=Suit.Joker&&target.data.suit!=Suit.Joker&&attacker.data.power==11&&target.data.power==11)return false; string targetName =
            target.data.name;

        foreach(EffectType effect in attacker.data.effectTypes)
        {
            // Jokerに勝利
            if(effect == EffectType.BreakableJoker)
            {
                if(target.data.suit == Suit.Joker || targetName.IndexOf("Joker", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            // J,Q,K,JOKERに勝利
            if(effect == EffectType.BreakableFace)
            {
                if(targetName.Contains("JOKER") ||
                targetName.Contains("J") ||
                targetName.Contains("Q") ||
                targetName.Contains("K"))
                {
                    return true;
                }
            }

            // Jに勝利
            if(effect == EffectType.BreakableJack)
            {   //0529修正
                if(target.data.suit != Suit.Joker && target.data.power == 11)
                    return true;
            }
        }

        return false;
    }

    public void DiscardPlayerHandCard(CardController card)
    {
        if(card != null && handDealer != null && handDealer.handArea != null &&
           card.transform.IsChildOf(handDealer.handArea))
            SendToGraveyard(card.gameObject, playerGraveyard);
    }

    public void SendCardToOwnGraveyard(CardController card, bool destroyed = false)
    {
        if(card == null)
            return;

        if(card.transform.IsChildOf(playerBattleArea))
        {
            SendToGraveyard(
                card.gameObject,
                playerGraveyard, destroyed
            );
        }
        else if(card.transform.IsChildOf(enemyBattleArea))
        {
            SendToGraveyard(
                card.gameObject,
                enemyGraveyard, destroyed
            );
        }
    }

    public void TapAllEnemyBattle(CardController card)
    {
        Transform targetArea =
            card.transform.IsChildOf(playerBattleArea)
            ? enemyBattleArea
            : playerBattleArea;

        for(int i = 0; i < targetArea.childCount; i++)
        {
            CardController target =
                targetArea.GetChild(i)
                .GetComponent<CardController>();

            if(target != null)
            {
                if(target.data!=null&&target.data.IgnoresNine){if(CardEffectManager.I!=null)CardEffectManager.I.PlayNineImmunityPulse(target);}
                else target.TapFromNine();
            }
        }
    }

    public void DestroyRandomEnemyBattle(CardController card)
    {
        Transform targetArea =
            card.transform.IsChildOf(playerBattleArea)
            ? enemyBattleArea
            : playerBattleArea;

        List<CardController> targets =
            new List<CardController>();

        for(int i = 0; i < targetArea.childCount; i++)
        {
            CardController target =
                targetArea.GetChild(i)
                .GetComponent<CardController>();

            if(target != null)
            {
                targets.Add(target);
            }
        }

        if(targets.Count == 0)
            return;

        CardController selected =
            targets[
                Random.Range(
                    0,
                    targets.Count
                )
            ];

        SendCardToOwnGraveyard(selected, destroyed: true);
    }

    void ClearPlayerSummonSickness()
    {
        foreach(Transform child in playerBattleArea)
        {
            CardController card =
                child.GetComponent<CardController>();

            if(card == null)
                continue;

            card.SetSummonSickness(false);
        }
    }

    void ClearEnemySummonSickness()
    {
        if(enemyBattleArea == null)
            return;

        for(int i = 0; i < enemyBattleArea.childCount; i++)
        {
            CardController card =
                enemyBattleArea.GetChild(i)
                .GetComponent<CardController>();

            if(card == null)
                continue;

            card.SetSummonSickness(false);
        }

        Debug.Log("敵召喚酔い解除");
    }

    public void StartBattleEndResult() { StartBattleEndResult(false); }

    void StartBattleEndResult(bool playerDefeated)
    {
        if (IsBattleEnded) return;
        IsBattleEnded = true;
        CloseEnemyHandChoice();
        if (handDealer != null) handDealer.CancelHandLimitForBattleEnd();
        CloseHandLimitChoice();
        DismissPlayerDecision();
        resultPlayerDefeated = playerDefeated;
        PrepareResultChoicePanel();
        if (resultPanel != null) resultPanel.SetActive(false);
        // Cancel the whole turn chain, including the parent enemy-turn coroutine.
        StopAllCoroutines();
        ClearDiscardArrivals();
        battleIconsEnded = true;
        actionGlowTurn = 0;
        enemyBattleIconsActive = false;
        HideAllCardIcons();
        //Debug.LogError("★★ StartBattleEndResult 呼ばれた ★★");

        isPlayerTurnActive = false;
        isPlayerMainPhase = false;
        isBattlePhase = false;
        isEndingTurn = true;
        SetEndTurnButton(false);
        HideAttackArrow();
        HideNoBlockButton();
        if (jokerEffectPanel != null) jokerEffectPanel.SetActive(false);

        FreezeBattleAtResult();
        if (handDealer != null)
        {
            if (playerDefeated) handDealer.StartDefeatSequence();
            else handDealer.StartVictorySequence();
        }

        StartCoroutine(
            BattleEndResultRoutine()
        );
    }

    void SetEndTurnButton(bool value)
    {
        value = value && !IsBattleEnded;
        if(endTurnButton == null)
            return;

        isPlayerTurnActive = value;
        SyncEndTurnButtonVisibility();
    }

    public bool IsResolvingActCard => CardPlayPresentation.IsActPlaying ||
        isSelectingDestroyTarget || pendingDestroySelfCard != null || pendingJokerEffectCard != null ||
        (CardEffectManager.I != null && CardEffectManager.I.IsResolvingNine) ||
        HasPendingAct(playerBattleArea) || HasPendingAct(enemyBattleArea);

    static bool HasPendingAct(Transform area)
    {
        if (area == null) return false;
        foreach (Transform child in area)
        {
            var card = child.GetComponent<CardController>();
            if (child.gameObject.activeInHierarchy && card != null && BattleAreaLayout.IsSpell(card.data)) return true;
        }
        return false;
    }

    void SyncEndTurnButtonVisibility()
    {
        if(endTurnButton == null)
            return;

        bool shouldShow = isPlayerTurnActive && !isEndingTurn && (handDealer == null || !handDealer.IsWallPlacementRunning);
        GameObject target = endTurnButtonRoot != null
            ? endTurnButtonRoot
            : endTurnButton.gameObject;

        if(target.activeSelf != shouldShow)
            target.SetActive(shouldShow);

        endTurnButton.interactable = shouldShow && CanBeginPlayerTurnEnd();
    }

IEnumerator BattleEndResultRoutine()
{
    Debug.Log("BattleEndResultRoutine 開始");

    yield return new WaitForSecondsRealtime(Mathf.Max(0f, resultWaitTime));
    while(PresentationSequenceLock.IsLocked) yield return null;

    HideAttackArrow();
    HideNoBlockButton();
    HideAllCardIcons();

    if(playerTurnLogo != null)
        playerTurnLogo.SetActive(false);

    if(enemyTurnLogo != null)
        enemyTurnLogo.SetActive(false);

    if(gameStartLogo != null)
        gameStartLogo.SetActive(false);

    Debug.Log("UI表示直前");

    if(resultPanel != null)
    {
        resultPanel.SetActive(true);

        CanvasGroup cg =
            resultPanel.GetComponent<CanvasGroup>();

        if(cg != null)
        {
            cg.alpha = 1f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
        }

        resultPanel.transform.SetAsLastSibling();
    }

    if(retryButton != null)
        retryButton.SetActive(true);

    if(exitButton != null)
        exitButton.SetActive(true);

    resultChoiceVisible = true;
    Debug.Log("戦闘終了UI表示");
}

bool IsResultUi(Transform target)
{
    return (resultPanel != null && target.IsChildOf(resultPanel.transform)) ||
        (retryButton != null && target.IsChildOf(retryButton.transform)) ||
        (exitButton != null && target.IsChildOf(exitButton.transform)) ||
        (handDealer != null && handDealer.defeatLogo != null && target.IsChildOf(handDealer.defeatLogo.transform)) ||
        (handDealer != null && handDealer.victoryLogo != null && target.IsChildOf(handDealer.victoryLogo.transform));
}

void FreezeBattleAtResult()
{
    battleFrozen = true;
    timeScaleBeforeResult = Time.timeScale;
    // Stop gameplay coroutines even when they use unscaled time or WaitUntil.
    foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
    {
        if (behaviour == null || behaviour == this || behaviour.gameObject.scene != gameObject.scene ||
            behaviour.GetType().Assembly != typeof(TurnManager).Assembly || IsResultUi(behaviour.transform)) continue;
        behaviour.StopAllCoroutines();
    }
    List<Tween> playing = DOTween.PlayingTweens();
    if (playing != null)
    {
        foreach (Tween tween in playing)
        {
            // Existing board tweens may use unscaled time. Result UI starts separately.
            if (tween.target is Component target && IsResultUi(target.transform)) continue;
            tween.Pause();
            frozenTweens.Add(tween);
        }
    }
    foreach (Animator animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
    {
        if (!animator.enabled || animator.gameObject.scene != gameObject.scene || IsResultUi(animator.transform)) continue;
        animator.enabled = false;
        frozenAnimators.Add(animator);
    }
    foreach (ParticleSystem particles in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
    {
        if (!particles.isPlaying || particles.gameObject.scene != gameObject.scene || IsResultUi(particles.transform)) continue;
        particles.Pause(false);
        frozenParticles.Add(particles);
    }
    foreach (CardController card in FindObjectsByType<CardController>(FindObjectsSortMode.None))
    {
        if (card.gameObject.scene != gameObject.scene) continue;
        CanvasGroup group = card.GetComponent<CanvasGroup>();
        if (group == null) group = card.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
    }
    Time.timeScale = 0f;
}

void OnDestroy()
{
    CloseEnemyHandChoice();
    if (enemyHandChoiceOverlay != null) Destroy(enemyHandChoiceOverlay.gameObject);
    if (handLimitChoiceOverlay != null) Destroy(handLimitChoiceOverlay.gameObject);
    if (playerDecisionOverlay != null) Destroy(playerDecisionOverlay.gameObject);
        if (decisionTimerPanel != null) Destroy(decisionTimerPanel.gameObject);
    if (!battleFrozen) return;
    // A scene reload/retry must not inherit the frozen clock.
    Time.timeScale = timeScaleBeforeResult;
    foreach (Tween tween in frozenTweens)
        if (tween != null && tween.IsActive()) tween.Play();
    foreach (Animator animator in frozenAnimators)
        if (animator != null) animator.enabled = true;
    foreach (ParticleSystem particles in frozenParticles)
        if (particles != null) particles.Play(false);
}

void ClearArea(Transform area)
{
    if(area == null)
        return;
    WallAreaLayout wallLayout = area.GetComponent<WallAreaLayout>();
    if (wallLayout != null) { wallLayout.ClearWalls(false); return; }

    for(
        int i=area.childCount-1;
        i>=0;
        i--
    )
    {
        Destroy(
            area.GetChild(i).gameObject
        );
    }
}

public void RequestPlayerExtraTurn()
{
    playerExtraTurnRequested = true;

    Debug.Log("Joker効果：エクストラターン予約");
}

public void ShowJokerEffectSelectPanel(CardController jokerCard)
{
    if(jokerCard == null)
        return;

    if(ResolveCommittedJokerChoice(jokerCard))return;
    pendingJokerEffectCard = jokerCard; ShowModernJokerChoice(jokerCard);

    if(jokerEffectPanel != null)
        jokerEffectPanel.SetActive(true);

    if(jokerClearButton != null)
    {
        jokerClearButton.onClick.RemoveAllListeners();
        jokerClearButton.onClick.AddListener(OnSelectJokerClear);
    }

    if(jokerExtraTurnButton != null)
    {
        jokerExtraTurnButton.onClick.RemoveAllListeners();
        jokerExtraTurnButton.onClick.AddListener(OnSelectJokerExtraTurn);
    }

    Debug.Log("JOKER効果選択パネル表示");
}

void OnSelectJokerClear()
{
    if(pendingJokerEffectCard==null)return;
    if (RequestJokerEffectConfirmation("joker-clear", "Use Joker to clear all cards from the field?", OnSelectJokerClear)) return;
    if(CommitPendingJokerHandChoice(true))return;
    if(jokerEffectPanel != null)
        jokerEffectPanel.SetActive(false);

    if(pendingJokerEffectCard != null)
    {
        Debug.Log("JOKER効果選択：バトルエリア一掃");
        var group=pendingJokerEffectCard.GetComponent<CanvasGroup>();if(group!=null)group.alpha=1; JokerClearBattleArea(pendingJokerEffectCard);
    }

    pendingJokerEffectCard = null;
}

    public void OnSelectJokerExtraTurn()
    {
        if(pendingJokerEffectCard==null)return;
        if (RequestJokerEffectConfirmation("joker-extra", "Use Joker to take an extra turn?", OnSelectJokerExtraTurn)) return;
        if(CommitPendingJokerHandChoice(false))return;
        if(jokerEffectPanel != null)
            jokerEffectPanel.SetActive(false);

        var joker=pendingJokerEffectCard;pendingJokerEffectCard=null;
        ResolveJokerExtraTurn(joker,false);
    }

    public void RequestEnemyExtraTurn()
    {
        Debug.Log("敵エクストラターン予約");
        enemyExtraTurnRequested = true;
    }

    bool CanPlayerSummonAnything()
    {
        if (isBattlePhase) return false; // Playing from hand ends when attacks begin.
        // Missing rule/input references must never silently skip the player's turn.
        if (handDealer == null || handDealer.handArea == null || playerBattleArea == null)
            return true;
        BattleDropZone zone = playerBattleArea.GetComponent<BattleDropZone>();
        if (zone == null)
        {
            foreach (var candidate in FindObjectsByType<BattleDropZone>(FindObjectsSortMode.None))
                if (candidate.battleArea == playerBattleArea) { zone = candidate; break; }
        }
        if (zone == null || zone.battleArea != playerBattleArea)
            return true;
        if (zone.useCostCheck && FindFirstObjectByType<ResourceManager>() == null)
            return true;

        foreach (Transform child in handDealer.handArea)
        {
            if (!child.gameObject.activeInHierarchy) continue;
            CardController card = child.GetComponent<CardController>();
            if (card == null || card.data == null) continue;
            // Do not use CanHighlightCard: phase transitions temporarily disable dragging.
            // Covers spells, field capacity, free-play mode and discounted K summons.
            if (zone.CanPlayCardByRules(card)) return true;
        }
        return false;
    }

    bool CanPlayerAttackAnything()
    {
        if (playerBattleArea == null) return true;
        foreach (Transform child in playerBattleArea)
            if (child.gameObject.activeInHierarchy &&
                CardActionIcon.CanAttack(child.GetComponent<CardController>())) return true;
        return false;
    }
    void ClearAttackableCards()
    {
        if(playerBattleArea == null)
            return;

        for(int i = 0; i < playerBattleArea.childCount; i++)
        {
            CardController card =
                playerBattleArea.GetChild(i)
                .GetComponent<CardController>();

            if(card != null)
            {
                card.SetAttackable(false);
            }
        }
    }
    void StackEnemyKingBase(
        CardController kCard,
        CardController baseCard
    )
    {
        if (
            kCard == null ||
            baseCard == null
        )
        {
            return;
        }

        StackedCard stacked =
            kCard.GetComponent<StackedCard>();

        if (stacked == null)
        {
            stacked =
                kCard.gameObject
                    .AddComponent<StackedCard>();
        }

        stacked.baseCard =
            baseCard.gameObject;

        CanvasGroup kCg =
            kCard.GetComponent<CanvasGroup>();

        if (kCg == null)
        {
            kCg =
                kCard.gameObject
                    .AddComponent<CanvasGroup>();
        }

        kCg.alpha = 1f;
        kCg.blocksRaycasts = true;
        kCg.interactable = true;

        baseCard.SetAttackable(false);
        baseCard.Untap();

        // Stop the field placement tween before the card becomes part of the stack.
        baseCard.transform.DOKill();
        CCP.Card proBase = baseCard.GetComponent<CCP.Card>();
        if (proBase != null)
        {
            proBase.enabled = false;
            if (proBase.parentCardGroup != null)
                proBase.parentCardGroup.RemoveCard(proBase);
            proBase.isBeingMovedManually = true;
        }

        baseCard.transform.SetParent(
            kCard.transform,
            false
        );

        // CCP's Front must remain above the base card.
        baseCard.transform.SetAsFirstSibling();

        RectTransform baseRt =
            baseCard.GetComponent<RectTransform>();

        if (baseRt != null)
        {
            baseRt.anchorMin =
                new Vector2(0.5f, 0.5f);

            baseRt.anchorMax =
                new Vector2(0.5f, 0.5f);

            baseRt.pivot =
                new Vector2(0.5f, 0.5f);

            baseRt.anchoredPosition =
                new Vector2(0f, -12f);

            baseRt.localScale =
                Vector3.one * 0.95f;
            baseRt.localRotation = Quaternion.identity;
        }

        CanvasGroup cg =
            baseCard.GetComponent<CanvasGroup>();

        if (cg == null)
        {
            cg =
                baseCard.gameObject
                    .AddComponent<CanvasGroup>();
        }

        cg.alpha = 1f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        CardDrag drag =
            baseCard.GetComponent<CardDrag>();

        if (drag != null)
            drag.enabled = false;

        // CardDrag.OnDisable restores raycasts; a stacked base must stay inert.
        cg.blocksRaycasts = false;
        cg.interactable = false;

        BattleCardClick click =
            baseCard.GetComponent<BattleCardClick>();

        if (click != null)
            click.enabled = false;

        CardActionIcon icon =
            baseCard.GetComponent<CardActionIcon>();

        if (icon != null)
            icon.HideAll();

        Debug.Log(
            "K特殊召喚：" +
            "土台カードを重ねた → " +
            baseCard.data.name
        );
    }
    void SyncBattleActionIcons()
    {
        bool playerAttack = !battleIconsEnded && isBattlePhase && isPlayerTurnActive && !isEndingTurn;
        bool enemyAttack = !battleIconsEnded && enemyBattleIconsActive;
        CardActionIcon template = cardPrefab != null ? cardPrefab.GetComponent<CardActionIcon>() : null;
        SyncFieldActionIcons(playerBattleArea, playerAttack, enemyAttack, template, !IsBattleEnded && actionGlowTurn == 1, !IsBattleEnded && actionGlowTurn == 2);
        SyncFieldActionIcons(enemyBattleArea, enemyAttack, playerAttack, template, !IsBattleEnded && actionGlowTurn == 2, !IsBattleEnded && actionGlowTurn == 1);
    }

    void SyncFieldActionIcons(Transform area, bool attackMode, bool defenseMode, CardActionIcon template, bool glowAttackMode, bool glowDefenseMode)
    {
        if(area == null) return;
        foreach(Transform child in area)
        {
            if(!child.TryGetComponent<CardController>(out var controller)) continue;
            child.TryGetComponent<CardActionIcon>(out var icon);
            bool attack = child.gameObject.activeInHierarchy && attackMode && CardActionIcon.CanAttack(controller);
            bool block = child.gameObject.activeInHierarchy && defenseMode && CardActionIcon.CanBlock(controller);
            // Aura eligibility spans the complete turn, independently of battle-only action icons.
            bool glowAttack = child.gameObject.activeInHierarchy && glowAttackMode && CardActionIcon.CanAttack(controller);
            bool glowBlock = child.gameObject.activeInHierarchy && glowDefenseMode && CardActionIcon.CanBlock(controller);
            child.TryGetComponent<CardActionGlow>(out var glow);
            if (glow == null && (glowAttack || glowBlock)) glow = child.gameObject.AddComponent<CardActionGlow>();
            if (glow != null) glow.SetAvailability(area, glowAttack, glowBlock);
            if(icon == null && (attack || block)) icon = child.gameObject.AddComponent<CardActionIcon>();
            if(icon == null) continue;
            if(attack || block) icon.EnsureIcons(template);
            icon.SetAvailability(attack, block);
        }
    }
}

[System.Serializable]
public class InactivityTimerRule
{
    // Legacy serialized value; durations are now fixed by the turn/sub timer rules.
    [HideInInspector] public float seconds;
    [Tooltip("タイマーを表示する位置。未設定なら対象のエリア／パネルを使います。")]
    public RectTransform anchor;
    public Vector2 offset = new Vector2(0f, 64f);
    public InactivityTimerRule(float duration) { seconds = duration; }
}

// Pure countdown state: only a new decision or actual input resets inactivity.
public sealed class DecisionCountdown
{
    public string Context { get; private set; }
    public float Remaining { get; private set; }
    public float Duration { get; private set; }
    public float DelayRemaining { get; private set; }
    float displayDelay;
    bool expired;
    public void Reset() { Context = null; Remaining = Duration = DelayRemaining = displayDelay = 0f; expired = false; }
    public bool Advance(string context, float seconds, float delta, bool activity, bool paused, float delay = 0f)
    {
        if (string.IsNullOrEmpty(context) || seconds <= 0f) { Reset(); return false; }
        delay = System.Math.Max(0f, delay);
        if (Context != context || Duration != seconds || displayDelay != delay)
        {
            Context = context; Duration = Remaining = seconds; expired = false;
            displayDelay = DelayRemaining = delay;
            return false;
        }
        if (expired || paused) return false;
        if (activity) { Remaining = Duration; DelayRemaining = displayDelay; return false; }
        delta = System.Math.Max(0f, delta);
        if (DelayRemaining > 0f)
        {
            float consumed = System.Math.Min(DelayRemaining, delta);
            DelayRemaining -= consumed;
            delta -= consumed;
        }
        Remaining = System.Math.Max(0f, Remaining - delta);
        if (Remaining > 0f) return false;
        expired = true;
        return true;
    }
}

public partial class TurnManager
{
    [Header("Timer anchors (main: 25/30 seconds; sub: 10 seconds)")]
    [SerializeField] bool inactivityTimersEnabled = true;
    [SerializeField] InactivityTimerRule confirmationTimer = new InactivityTimerRule(15f) { offset = new Vector2(0f, -360f) };
    [SerializeField] InactivityTimerRule openingTimer = new InactivityTimerRule(30f);
    [SerializeField] InactivityTimerRule resourceTimer = new InactivityTimerRule(20f);
    [SerializeField] InactivityTimerRule mainTimer = new InactivityTimerRule(45f);
    [SerializeField] InactivityTimerRule battleTimer = new InactivityTimerRule(30f);
    [SerializeField] InactivityTimerRule attackTargetTimer = new InactivityTimerRule(15f);
    [SerializeField] InactivityTimerRule blockTimer = new InactivityTimerRule(15f);
    [SerializeField] InactivityTimerRule shieldTimer = new InactivityTimerRule(15f);
    [SerializeField] InactivityTimerRule effectTimer = new InactivityTimerRule(20f);
    [SerializeField] InactivityTimerRule discardTimer = new InactivityTimerRule(25f);

    readonly DecisionCountdown decisionCountdown = new DecisionCountdown();
    readonly DecisionCountdown mainTurnCountdown = new DecisionCountdown();

    public void NotifyPlayerActionCommitted()
    {
        if (!isPlayerTurnActive || isEndingTurn || IsBattleEnded) return;
        ObserveEarlyTurnHand();
        mainTurnCountdown.Reset();
        mainTurnCountdown.Advance("player-turn", 30f, 0f, false, false);
    }
    RectTransform decisionTimerPanel;
    HourglassTimerView decisionTimerView;
    Canvas decisionTimerCanvas;
    Vector3 previousDecisionPointer;
    float nextDragRefresh;
    CardDrag[] decisionDrags = new CardDrag[0];

    enum TimedDecision { EnemyHand, Confirmation, Opening, Resource, Main, Battle, Attack, Block, Shield, Destroy, Joker, Discard }
    struct PendingDecision
    {
        public TimedDecision kind;
        public InactivityTimerRule rule;
        public Transform anchor;
        public string key;
        public string label;
        public PendingDecision(TimedDecision value, InactivityTimerRule settings, Transform position, string identity, string title)
        { kind = value; rule = settings; anchor = position; key = identity; label = title; }
    }

    bool TryGetTimedDecision(out PendingDecision decision)
    {
        decision = default;
        if (IsChoosingEnemyHand)
        {
            if (!enemyHandReady) return false;
            decision = new PendingDecision(TimedDecision.EnemyHand, enemyHandChoiceTimer, enemyHandChoiceBody,
                "enemy-hand:" + enemyHandChoiceRevision, "CHOOSE HAND");
            return true;
        }
        if (IsPlayerDecisionOpen)
        {
            decision = new PendingDecision(TimedDecision.Confirmation, confirmationTimer, playerDecisionBody,
                "confirmation:" + playerDecisionRevision, "CONFIRM / CANCEL");
            return true;
        }
        if (handDealer != null && handDealer.IsHandLimitSelecting && handDealer.IsHandLimitDecisionReady)
        {
            decision = new PendingDecision(TimedDecision.Discard, discardTimer,
                handDealer.HandLimitDrawnCardObject != null ? handDealer.HandLimitDrawnCardObject.transform : handDealer.handArea,
                "discard:" + handDealer.HandLimitChoiceRevision, "DISCARD");
            return true;
        }
        ReverseChoiceManager reverse = ReverseChoiceManager.I;
        if (reverse != null && reverse.IsChoosing)
        {
            decision = new PendingDecision(TimedDecision.Shield, shieldTimer, reverse.TimerAnchor,
                "shield:" + reverse.ChoiceRevision, "CARD CHECK");
            return true;
        }
        if (handDealer != null && handDealer.IsHandLimitSelecting) return false;
        if (handDealer != null && handDealer.IsOpeningDecisionReady)
        {
            decision = new PendingDecision(TimedDecision.Opening, openingTimer, handDealer.handArea, "opening", "CONFIRM HAND");
            return true;
        }
        if (isSelectingDestroyTarget)
        {
            // CPU selections are automatic and must not be timed as player decisions.
            if (pendingDestroySelfCard == null || playerBattleArea == null ||
                !pendingDestroySelfCard.transform.IsChildOf(playerBattleArea)) return false;
            decision = new PendingDecision(TimedDecision.Destroy, effectTimer, enemyBattleArea,
                "effect:" + pendingDestroySelfCard.GetInstanceID(), "EFFECT TARGET");
            return true;
        }
        if (jokerEffectPanel != null && jokerEffectPanel.activeInHierarchy && pendingJokerEffectCard != null &&
            (pendingJokerHandCommit != null || (playerBattleArea != null && pendingJokerEffectCard.transform.IsChildOf(playerBattleArea))))
        {
            decision = new PendingDecision(TimedDecision.Joker, effectTimer, jokerEffectPanel.transform,
                "joker:" + pendingJokerEffectCard.GetInstanceID(), "JOKER CHOICE");
            return true;
        }
        if (waitingBlockSelect && !resolvingEnemyBlock)
        {
            decision = new PendingDecision(TimedDecision.Block, blockTimer, playerBattleArea,
                "block:" + (pendingEnemyAttacker != null ? pendingEnemyAttacker.GetInstanceID() : 0), "BLOCK / PASS");
            return true;
        }
        if (!isPlayerTurnActive || isEndingTurn || isFirstTurnStarting || resolvingEnemyBlock || resolvingPlayerCardAttack ||
            (handDealer != null && (HandDealer.IsRedrawSelecting || handDealer.IsTurnDrawAnimating ||
                handDealer.IsHandLimitSelecting || handDealer.IsWallPlacementRunning || handDealer.IsResolvingWallAttack)) ||
            (CardEffectManager.I != null && (CardEffectManager.I.IsResolvingNine || CardEffectManager.I.IsResolvingSummon))) return false;
        // Do not time out in the middle of a committed summon or resource effect.
        if (PresentationSequenceLock.IsLocked || AttackMotionPresentation.IsPlaying || CardPlayPresentation.IsPlaying) return false;
        if (resourcePhaseManager != null && resourcePhaseManager.IsResolvingCharge) return false;
        RefreshDecisionDrags();
        foreach (CardDrag drag in decisionDrags)
            if (drag != null && drag.IsDropSnapPlaying) return false;
        if (selectingTarget)
        {
            decision = new PendingDecision(TimedDecision.Attack, attackTargetTimer,
                enemyWallArea != null ? enemyWallArea : enemyBattleArea,
                "attack:" + (currentAttacker != null ? currentAttacker.GetInstanceID() : 0), "ATTACK TARGET");
            return true;
        }
        if (resourcePhaseManager != null && resourcePhaseManager.IsRunning())
        {
            decision = new PendingDecision(TimedDecision.Resource, resourceTimer, resourcePhaseManager.resourceArea,
                "resource:" + turnCount, "RESOURCE / SKIP");
            return true;
        }
        if (isBattlePhase || isPlayerMainPhase)
        {
            decision = new PendingDecision(isBattlePhase ? TimedDecision.Battle : TimedDecision.Main,
                isBattlePhase ? battleTimer : mainTimer, playerBattleArea,
                (isBattlePhase ? "battle:" : "main:") + turnCount, isBattlePhase ? "BATTLE / END TURN" : "MAIN / NEXT PHASE");
            return true;
        }
        return false;
    }

    void RefreshDecisionDrags()
    {
        if (Time.unscaledTime < nextDragRefresh) return;
        nextDragRefresh = Time.unscaledTime + 0.25f;
        decisionDrags = FindObjectsByType<CardDrag>(FindObjectsSortMode.None);
    }

    bool HasDecisionInput()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        Vector3 pointer = Input.mousePosition;
        bool movingDrag = Input.GetMouseButton(0) && (pointer - previousDecisionPointer).sqrMagnitude > 4f;
        previousDecisionPointer = pointer;
        return Input.anyKeyDown || Input.GetMouseButtonUp(0) || movingDrag;
#elif ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        var touch = UnityEngine.InputSystem.Touchscreen.current;
        return (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame ||
            (mouse.leftButton.isPressed && mouse.delta.ReadValue().sqrMagnitude > 4f))) ||
            (keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
            (touch != null && (touch.primaryTouch.press.wasPressedThisFrame || touch.primaryTouch.press.wasReleasedThisFrame ||
                (touch.primaryTouch.press.isPressed && touch.primaryTouch.delta.ReadValue().sqrMagnitude > 4f)));
#else
        return false;
#endif
    }

    void TickDecisionTimer()
    {
        if (!inactivityTimersEnabled || IsBattleEnded || Time.timeScale <= 0f)
        {
            if (decisionTimerPanel != null) decisionTimerPanel.gameObject.SetActive(false);
            if (!inactivityTimersEnabled || IsBattleEnded) { decisionCountdown.Reset(); mainTurnCountdown.Reset(); }
            return;
        }
#if UNITY_EDITOR
        if (DecisionTimersPausedInEditor)
        {
            if (decisionTimerPanel != null) decisionTimerPanel.gameObject.SetActive(false);
            return;
        }
#endif
        bool hasDecision = TryGetTimedDecision(out PendingDecision decision);
        bool sub = hasDecision && decision.kind != TimedDecision.Resource &&
            decision.kind != TimedDecision.Main && decision.kind != TimedDecision.Battle;
        // A countdown is never allowed to override a protected/late turn or a manual confirmation.
        bool mainRunning = isPlayerTurnActive && !isEndingTurn && turnCount <= EarlyAutoEndLastTurn &&
            !earlyTurnAutoEndSuppressed && hasDecision && !sub;
        // Main expires first, including when both clocks reach zero in one frame.
        if (mainRunning && mainTurnCountdown.Advance("player-turn",
            mainTurnCountdown.Context == null ? 25f : mainTurnCountdown.Duration,
            Time.unscaledDeltaTime, false, false))
        {
            TryAutoEndEarlyTurn();
            mainTurnCountdown.Reset();
            return;
        }
        bool timeout = false;
        if (sub) timeout = decisionCountdown.Advance(decision.key, 10f, Time.unscaledDeltaTime, false, false);
        else decisionCountdown.Reset();
        if (decisionTimerPanel != null) decisionTimerPanel.gameObject.SetActive(false);
        if (sub && HourglassTimerView.ShouldShow(decisionCountdown.Remaining, decisionCountdown.Duration)) ShowDecisionTimer(decision);
        else if (mainRunning && HourglassTimerView.ShouldShow(mainTurnCountdown.Remaining, mainTurnCountdown.Duration))
            ShowDecisionTimer(new PendingDecision(TimedDecision.Main, mainTimer, playerBattleArea,
                "player-turn", "TURN"), mainTurnCountdown);
        if (!timeout) return;
        ReturnTimedDrags();
        RunAutomaticDecision(() => ResolveDecisionTimeout(decision.kind));
        decisionCountdown.Reset();
        if (decisionTimerPanel != null) decisionTimerPanel.gameObject.SetActive(false);
    }

#if UNITY_EDITOR
    const string PauseDecisionTimersMenu = "Tools/T-card/Pause Game Timers (Editor)";
    static string pauseDecisionTimersKey;
    static string PauseDecisionTimersKey => pauseDecisionTimersKey ??= "T-card.PauseDecisionTimers:" + Application.dataPath;
    static bool DecisionTimersPausedInEditor => UnityEditor.EditorPrefs.GetBool(PauseDecisionTimersKey, false);

    [UnityEditor.MenuItem(PauseDecisionTimersMenu)]
    static void ToggleDecisionTimerPause()
    {
        bool paused = !DecisionTimersPausedInEditor;
        UnityEditor.EditorPrefs.SetBool(PauseDecisionTimersKey, paused);
        UnityEditor.Menu.SetChecked(PauseDecisionTimersMenu, paused);
    }

    [UnityEditor.MenuItem(PauseDecisionTimersMenu, true)]
    static bool UpdateDecisionTimerPauseCheck()
    {
        UnityEditor.Menu.SetChecked(PauseDecisionTimersMenu, DecisionTimersPausedInEditor);
        return true;
    }
#endif

    void ReturnTimedDrags()
    {
        decisionDrags = FindObjectsByType<CardDrag>(FindObjectsSortMode.None);
        foreach (CardDrag drag in decisionDrags)
            if (drag != null && drag.IsDragging) drag.OnEndDrag(null);
    }

    void ResolveActTargetTimeout()
    {
        var source = pendingDestroySelfCard;
        if (source == null || !isSelectingDestroyTarget) return;
        bool enemy = enemyBattleArea != null && source.transform.IsChildOf(enemyBattleArea);
        Transform opponents = enemy ? playerBattleArea : enemyBattleArea;
        CardController strongest = null;
        foreach (var card in TCardAIUnityBridge.GetCards(opponents))
            if (card != null && card.data != null && (strongest == null || card.data.power > strongest.data.power)) strongest = card;
        if (strongest != null)
        {
            RunAutomaticDecision(() => TrySelectDestroyTarget(strongest));
            return;
        }
        isSelectingDestroyTarget = false;
        pendingDestroySelfCard = null;
        if (aceSelectionEffect != null) Destroy(aceSelectionEffect.gameObject);
        SendCardToOwnGraveyard(source);
    }

    void ResolveDecisionTimeout(TimedDecision kind)
    {
        if (IsBattleEnded) return;
        switch (kind)
        {
            case TimedDecision.EnemyHand: ChooseEnemyHandCard(0); break;
            case TimedDecision.Confirmation:
                bool choosingActTarget = isSelectingDestroyTarget && pendingDestroySelfCard != null;
                RejectPlayerDecision();
                if (choosingActTarget) ResolveActTargetTimeout();
                break;
            case TimedDecision.Opening: handDealer.ConfirmHand(); break;
            case TimedDecision.Resource: resourcePhaseManager.CompleteResourcePhase(); break;
            case TimedDecision.Main: StartPlayerBattlePhase(); break;
            case TimedDecision.Block: OnNoBlockButtonClicked(); break;
            case TimedDecision.Shield:
                if (ReverseChoiceManager.I != null) ReverseChoiceManager.I.ResolveInactivity();
                break;
            case TimedDecision.Discard: handDealer.ResolveHandLimitInactivity(); break;
            case TimedDecision.Destroy:
                ResolveActTargetTimeout();
                break;
            case TimedDecision.Joker:
                if(pendingJokerHandCancel!=null){CancelJokerChoice();break;}
                jokerEffectPanel.SetActive(false);
                CardController joker = pendingJokerEffectCard;
                pendingJokerEffectCard = null;
                if (joker != null) SendCardToOwnGraveyard(joker);
                break;
            case TimedDecision.Attack:
                CancelTimedAttackSelection();
                break;
            case TimedDecision.Battle:
                TryAutoEndEarlyTurn();
                break;
        }
    }

    void CancelTimedAttackSelection()
    {
        ClearPendingAttackConfirmation();
        selectingTarget = false;
        pendingWallTargets.Clear();
        wallBreakCount = 0;
        maxWallBreakCount = 1;
        currentAttacker = null;
        SetEnemyWallClickable(false);
        HideAttackArrow();
        // Only cancel this target choice; the battle phase gets its own timer.
        if (isBattlePhase) ShowAttackableCards();
    }

    void EnsureDecisionTimerUi()
    {
        if (decisionTimerPanel != null) return;
        Canvas source = handDealer != null && handDealer.handArea != null
            ? handDealer.handArea.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
        if (source == null) source = FindFirstObjectByType<Canvas>();
        if (source == null) return;
        source = source.rootCanvas;
        var panel = new GameObject("Decision Timer - AE hourglass", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        panel.layer = source.gameObject.layer;
        decisionTimerPanel = panel.GetComponent<RectTransform>();
        decisionTimerPanel.SetParent(source.transform, false);
        decisionTimerCanvas = panel.GetComponent<Canvas>();
        decisionTimerCanvas.overrideSorting = true;
        decisionTimerCanvas.sortingLayerID = source.sortingLayerID;
        decisionTimerCanvas.sortingOrder = source.sortingOrder + 150;
        decisionTimerView = panel.AddComponent<HourglassTimerView>();
        decisionTimerView.Initialize();
    }

    void ShowDecisionTimer(PendingDecision decision, DecisionCountdown countdown = null)
    {
        countdown = countdown ?? decisionCountdown;
        EnsureDecisionTimerUi();
        if (decisionTimerPanel == null) return;
        decisionTimerPanel.gameObject.SetActive(true);
        bool choiceOverlay = decision.kind == TimedDecision.EnemyHand || decision.kind == TimedDecision.Discard;
        decisionTimerCanvas.sortingOrder = decisionTimerCanvas.rootCanvas.sortingOrder + (choiceOverlay ? 250 : 150);
        decisionTimerPanel.SetAsLastSibling();
        decisionTimerView.Present(countdown.Remaining, countdown.Duration, countdown.Context);
    }

}

public partial class TurnManager
{
    bool resultPlayerDefeated;
    [Header("Result choice panel size")]
    [SerializeField, Min(0.5f)] float resultChoiceScale = 2f;
    bool resultChoiceVisible;
    ConfirmationWindow resultWindow;
    bool resultSceneReloadRequested;

    GameObject FindResultObject(string objectName)
    {
        foreach (RectTransform rect in FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rect.gameObject.scene == gameObject.scene && rect.gameObject.name == objectName) return rect.gameObject;
        return null;
    }

    void PrepareResultChoicePanel()
    {
        Canvas source = handDealer != null && handDealer.handArea != null
            ? handDealer.handArea.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
        if (source == null) source = FindFirstObjectByType<Canvas>();
        if (source == null) { Debug.LogError("Result panel needs a Canvas"); return; }
        source = source.rootCanvas;
        if (resultPanel == null) resultPanel = FindResultObject("ResultPanel");
        if (retryButton == null) retryButton = FindResultObject("RetryButton");
        if (exitButton == null) exitButton = FindResultObject("ExitButton");
        if (resultPanel == null) resultPanel = new GameObject("ResultPanel", typeof(RectTransform));
        resultPanel.SetActive(false);
        resultPanel.layer = source.gameObject.layer;
        RectTransform overlay = resultPanel.GetComponent<RectTransform>();
        overlay.SetParent(source.transform, false);
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.localScale = Vector3.one;
        Canvas canvas = resultPanel.GetComponent<Canvas>();
        if (canvas == null) canvas = resultPanel.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = source.sortingLayerID;
        canvas.sortingOrder = source.sortingOrder + 300;
        if (resultPanel.GetComponent<GraphicRaycaster>() == null) resultPanel.AddComponent<GraphicRaycaster>();
        Image shade = resultPanel.GetComponent<Image>();
        if (shade == null) shade = resultPanel.AddComponent<Image>();
        shade.sprite = null;
        shade.color = ConfirmationTheme.Load().StrengthenLowlight(new Color(0f, 0f, 0f, 0.32f));
        shade.raycastTarget = true;
        CanvasGroup group = resultPanel.GetComponent<CanvasGroup>();
        if (group == null) group = resultPanel.AddComponent<CanvasGroup>();
        group.alpha = 1f; group.interactable = group.blocksRaycasts = true; group.ignoreParentGroups = true;

        if (retryButton != null) retryButton.SetActive(false);
        if (exitButton != null) exitButton.SetActive(false);
        resultWindow = new ConfirmationWindow(overlay, "Result Choices", resultPlayerDefeated ? "Defeat" : "Victory",
            "ExitButton", "Main Menu", ReturnToTitle, "RetryButton", "Rematch", RetryMatchFromBeginning);
        resultWindow.Message.text = "Play another match?";
        PositionResultChoice();
        retryButton = resultWindow.Accept.gameObject;
        exitButton = resultWindow.Back.gameObject;
    }

    void PositionResultChoice()
    {
        var overlay = (RectTransform)resultWindow.Rect.parent;
        var canvas = overlay.GetComponentInParent<Canvas>().rootCanvas;
        var theme = ConfirmationTheme.Load();
        float units = Screen.width / 720f * Mathf.Max(.5f, resultChoiceScale) / 2f;
        resultWindow.Rect.sizeDelta = Vector2.Min(theme.WindowSize * units, Screen.safeArea.size) / canvas.scaleFactor;
        ConfirmationWindow.PositionOnScreen(resultWindow.Rect, overlay, overlay.TransformPoint(overlay.rect.center),
            resultPlayerDefeated ? theme.defeatOffset : theme.victoryOffset);
        resultWindow.Layout();
    }

    Text CreateResultLabel(Transform parent, string name, string text, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        GameObject label = new GameObject(name, typeof(RectTransform), typeof(Text));
        label.layer = parent.gameObject.layer;
        label.transform.SetParent(parent, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        Text value = label.GetComponent<Text>();
        value.font = ConfirmationWindow.WindowFont; value.text = text; value.fontSize = fontSize;
        value.alignment = TextAnchor.MiddleCenter; value.color = color;
        value.resizeTextForBestFit = true;
        value.resizeTextMaxSize = fontSize;
        value.resizeTextMinSize = Mathf.RoundToInt(fontSize * .68f);
        value.raycastTarget = false;UILocalization.Bind(value);
        return value;
    }

    public void RetryMatchFromBeginning() { ReloadAfterResult(true); }
    public void ReturnToTitle() { ReloadAfterResult(false); }

    void ReloadAfterResult(bool rematch)
    {
        if (!IsBattleEnded || !resultChoiceVisible || resultSceneReloadRequested) return;
        resultSceneReloadRequested = true;
        if (retryButton != null) retryButton.GetComponent<Button>().interactable = false;
        if (exitButton != null) exitButton.GetComponent<Button>().interactable = false;
        GameFlowManager flow = FindFirstObjectByType<GameFlowManager>();
        TitleManager.SetResultDestination(rematch, flow != null ? flow.selectedDifficulty : GameFlowManager.Difficulty.Normal);
        // Retire frozen animations; do not resume the old match during scene teardown.
        foreach (Tween tween in frozenTweens)
            if (tween != null && tween.IsActive()) tween.Kill(false);
        frozenTweens.Clear(); frozenAnimators.Clear(); frozenParticles.Clear();
        battleFrozen = false;
        Time.timeScale = 1f;
        HandDealer.IsRedrawSelecting = false;
        UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.path);
    }
}

public partial class TurnManager
{
    int CompareBattleCards(CardController attacker, CardController defender)
    {
        if (attacker == null || defender == null || attacker.data == null || defender.data == null) return -1;
        attacker.data.SetPowerFromName(); defender.data.SetPowerFromName();
        if (HasSpecialWin(attacker, defender)) return 1;
        if (HasSpecialWin(defender, attacker)) return -1;
        int attack = attacker.data.power;
        int defense = defender.data.power;
        if (GameSettings.IsAdvancedRule)
        {
            attack += GetSuitBattleBonus(attacker.data.suit, defender.data.suit);
            defense += GetSuitBattleBonus(defender.data.suit, attacker.data.suit);
        }
        return attack.CompareTo(defense);
    }

    CardController GetEnemyRestedAttackTarget(CardController attacker)
    {
        if(enemyAIBrain!=null&&enemyAIBrain.Difficulty==CpuDifficulty.King)
            return enemyAIBrain.SelectRestedAttackTarget(attacker,TCardAIUnityBridge.GetCards(enemyBattleArea),TCardAIUnityBridge.GetCards(playerBattleArea),GetAliveEnemyWallCount(),GetAlivePlayerWallCount());
        // Keep an available direct finishing attack; otherwise consider a rested unit.
        if (playerBattleArea == null || GetAlivePlayerWallCount() == 0) return null;
        CardController best = null;
        int bestValue = int.MinValue;
        foreach (CardController candidate in TCardAIUnityBridge.GetCards(playerBattleArea))
        {
            if (candidate == null || candidate.data == null || !candidate.isTapped ||
                !candidate.gameObject.activeInHierarchy || CompareBattleCards(attacker, candidate) <= 0) continue;
            int value = candidate.data.power + (IsMonarchCard(candidate.data) ? 20 : 0);
            if (value > bestValue) { bestValue = value; best = candidate; }
        }
        return best;
    }

    IEnumerator EnemyAttackRestedCardRoutine(CardController attacker, CardController target)
    {
        if (attacker == null || target == null) yield break;
        pendingEnemyAttacker = attacker;
        pendingEnemyRestedTarget = target;
        pendingEnemyTargetWall = null;
        pendingEnemyWallTargets.Clear();
        enemyAttackBlocked = false;
        attacker.Tap();
        if (attackArrowManager != null)
            attackArrowManager.ShowEnemyArrow(attacker.GetComponent<RectTransform>(), target.GetComponent<RectTransform>());
        yield return ShowIncomingSwordPreview();
        if (!IsBattleEnded&&HasUntappedPlayerBlocker())
        {
            waitingBlockSelect = true;
            ShowBlockableCards();
            ShowNoBlockButton(attacker.GetComponent<RectTransform>());
            while (waitingBlockSelect || resolvingEnemyBlock) yield return null;
        }
        HideNoBlockButton();
        HideAllCardIcons();
        HideAttackArrow();
        if (!enemyAttackBlocked && !IsBattleEnded && attacker != null && target != null &&
            attacker.transform.IsChildOf(enemyBattleArea) && target.transform.IsChildOf(playerBattleArea))
        {
            yield return PlayAttackBattleMotion(attacker,target);
            if (attacker != null && target != null) ResolveCardBattle(attacker, target);
        }
        pendingEnemyAttacker = null;
        pendingEnemyRestedTarget = null;
        pendingEnemyTargetWall = null;
        waitingBlockSelect = false;
        enemyAttackBlocked = false;
        yield return new WaitForSeconds(0.4f);
    }
}

public partial class TurnManager
{
    [Header("Player decision panel")]
    [SerializeField, Min(0.5f)] float playerDecisionPanelScale = 2f;
    RectTransform playerDecisionOverlay;
    RectTransform playerDecisionBody;
    RectTransform playerDecisionBoard;
    ConfirmationWindow playerDecisionWindow;
    AttackSelectionGraphic playerDecisionFocus;
    CardController playerDecisionCard, playerDecisionSecondCard;
    Color playerDecisionGlowColor;
    float playerDecisionGlowStrength;
    readonly Vector4[] playerDecisionBoxes = new Vector4[32], playerDecisionColors = new Vector4[32],
        playerDecisionFlags = new Vector4[32];
    readonly Vector3[] playerDecisionCorners = new Vector3[4];
    System.Action pendingPlayerDecision;
    System.Action pendingPlayerCancellation;
    string pendingPlayerDecisionKey;
    string approvedPlayerDecisionKey;
    int automaticDecisionDepth;
    int playerDecisionRevision;
    public bool IsPlayerDecisionOpen => pendingPlayerDecision != null;

    // Returns true when the caller must defer. Only the exact approved action may pass.
    public bool RequestPlayerDecision(string key, string message, System.Action accept, System.Action cancel = null,
        System.Action opened = null, CardController focusCard = null, CardController secondFocusCard = null,
        Color? focusColor = null, float focusStrength = 1f)
    {
        if (IsBattleEnded || IsChoosingEnemyHand || (handDealer != null && handDealer.IsHandLimitDecisionReady)) return true;
#if UNITY_EDITOR
        if (TitleManager.SkipActionConfirmations) return false;
#endif
        if (automaticDecisionDepth > 0 || approvedPlayerDecisionKey == key) return false;
        if (IsPlayerDecisionOpen) return true;
        EnsurePlayerDecisionUi();
        if (playerDecisionOverlay == null) return true;
        pendingPlayerDecisionKey = key;
        pendingPlayerDecision = accept;
        pendingPlayerCancellation = cancel;
        playerDecisionCard = focusCard;
        playerDecisionSecondCard = secondFocusCard;
        playerDecisionGlowColor = focusColor ?? AttackSelectionSettings.Load().normalTargetColor;
        playerDecisionGlowStrength = focusStrength;
        playerDecisionRevision++;
        playerDecisionWindow.Message.font = UILocalization.Font(ConfirmationWindow.WindowFont);
        playerDecisionWindow.Message.text = message;
        playerDecisionOverlay.gameObject.SetActive(true);
        PositionPlayerDecisionPanel();
        decisionCountdown.Reset();
        opened?.Invoke();
        return true;
    }

    public void RunAutomaticDecision(System.Action action)
    {
        automaticDecisionDepth++;
        try { action?.Invoke(); }
        finally { automaticDecisionDepth--; }
    }

    void AcceptPlayerDecision()
    {
        if (!IsPlayerDecisionOpen || IsBattleEnded) return;
        System.Action action = pendingPlayerDecision;
        string key = pendingPlayerDecisionKey;
        DismissPlayerDecision(cancel: false);
        string previous = approvedPlayerDecisionKey;
        approvedPlayerDecisionKey = key;
        try { action?.Invoke(); }
        finally { approvedPlayerDecisionKey = previous; }
    }

    void RejectPlayerDecision()
    {
        if (!IsPlayerDecisionOpen) return;
        DismissPlayerDecision();
    }

    void DismissPlayerDecision(bool cancel = true)
    {
        System.Action cancellation = pendingPlayerCancellation;
        pendingPlayerDecision = pendingPlayerCancellation = null;
        pendingPlayerDecisionKey = null;
        playerDecisionCard = playerDecisionSecondCard = null;
        if (playerDecisionOverlay != null) playerDecisionOverlay.gameObject.SetActive(false);
        decisionCountdown.Reset();
        if (cancel) cancellation?.Invoke();
    }

    void EnsurePlayerDecisionUi()
    {
        if (playerDecisionOverlay != null) return;
        Canvas source = handDealer != null && handDealer.handArea != null
            ? handDealer.handArea.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
        if (source == null) source = FindFirstObjectByType<Canvas>();
        if (source == null) { Debug.LogError("Player decisions need a Canvas"); return; }
        source = source.rootCanvas;
        TitleManager titleManager = FindFirstObjectByType<TitleManager>();
        playerDecisionBoard = titleManager != null && titleManager.gameScreen != null
            ? titleManager.gameScreen.transform as RectTransform : null;
        GameObject overlay = new GameObject("Player Decision Panel", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image), typeof(CanvasGroup));
        overlay.layer = source.gameObject.layer;
        playerDecisionOverlay = overlay.GetComponent<RectTransform>();
        playerDecisionOverlay.SetParent(source.transform, false);
        playerDecisionOverlay.anchorMin = Vector2.zero; playerDecisionOverlay.anchorMax = Vector2.one;
        playerDecisionOverlay.offsetMin = playerDecisionOverlay.offsetMax = Vector2.zero;
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.overrideSorting = true; canvas.sortingLayerID = source.sortingLayerID;
        canvas.sortingOrder = source.sortingOrder + 220;
        Image shade = overlay.GetComponent<Image>();
        shade.color = ConfirmationTheme.Load().StrengthenLowlight(new Color(0f, 0f, 0f, 0.18f)); shade.raycastTarget = true;
        var outsideCancel=overlay.AddComponent<Button>();
        outsideCancel.transition=Selectable.Transition.None;
        outsideCancel.onClick.AddListener(()=>{if(IsJokerEffectConfirmation)RejectPlayerDecision();});
        CanvasGroup group = overlay.GetComponent<CanvasGroup>();
        group.ignoreParentGroups = true; group.interactable = group.blocksRaycasts = true;
        var focus = new GameObject("Decision lowlight and card glows", typeof(RectTransform), typeof(AttackSelectionGraphic));
        focus.layer = overlay.layer;
        playerDecisionFocus = focus.GetComponent<AttackSelectionGraphic>();
        var focusRect = playerDecisionFocus.rectTransform;
        focusRect.SetParent(playerDecisionOverlay, false);
        focusRect.anchorMin = Vector2.zero;
        focusRect.anchorMax = Vector2.one;
        focusRect.offsetMin = focusRect.offsetMax = Vector2.zero;
        playerDecisionWindow = new ConfirmationWindow(playerDecisionOverlay, "Decision Content", "Confirm Action",
            "Cancel Action", "Back", RejectPlayerDecision, "Confirm Action", "Confirm", AcceptPlayerDecision);
        playerDecisionBody = playerDecisionWindow.Rect;
        // Consume body taps so only the actual backdrop cancels the Joker confirmation.
        playerDecisionBody.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        overlay.SetActive(false);
    }

    void PositionPlayerDecisionPanel()
    {
        if (playerDecisionBody == null || !IsPlayerDecisionOpen) return;
        var canvas = playerDecisionOverlay.GetComponentInParent<Canvas>().rootCanvas;
        RefreshPlayerDecisionFocus(canvas);
        float unit = Screen.width / 720f * Mathf.Max(.5f, playerDecisionPanelScale) / 2f;
        if(IsJokerEffectConfirmation)unit*=1.3f;
        var theme = ConfirmationTheme.Load();
        Vector2 size = Vector2.Min(theme.WindowSize * unit, Screen.safeArea.size*(IsJokerEffectConfirmation?.94f:1f));
        RectTransform board = playerDecisionBoard != null ? playerDecisionBoard : playerDecisionOverlay;
        playerDecisionBody.sizeDelta = size / canvas.scaleFactor;
        bool aceChoice = pendingPlayerDecisionKey != null && pendingPlayerDecisionKey.StartsWith("destroy-target:", System.StringComparison.Ordinal);
        var canvasRect = (RectTransform)canvas.transform;
        Vector3 anchor = aceChoice ? canvasRect.TransformPoint(canvasRect.rect.center) : board.TransformPoint(board.rect.center);
        Vector2 offset = aceChoice ? AttackSelectionSettings.Load().confirmationOffset + theme.AttackOffset(AttackConfirmationKind.Field) : theme.ActionOffset(pendingPlayerDecisionKey);
        ConfirmationWindow.PositionOnScreen(playerDecisionBody, playerDecisionOverlay, anchor, offset);
        playerDecisionWindow.Layout();
        playerDecisionOverlay.SetAsLastSibling();
    }

    void RefreshPlayerDecisionFocus(Canvas canvas)
    {
        var settings = AttackSelectionSettings.Load();
        float phase = Time.unscaledTime * 2f * Mathf.PI / Mathf.Max(.2f, settings.pulsePeriod);
        float pulse = Mathf.Lerp(settings.minimumPulse, 1f, .5f - .5f * Mathf.Cos(phase));
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        int count = 0;
        if (playerDecisionCard == null || playerDecisionCard.GetComponent<CardDrag>()?.IsAwaitingPlayConfirmation != true)
            AddFocus(playerDecisionCard, playerDecisionGlowStrength);
        AddFocus(playerDecisionSecondCard, 1f);
        var shade = new Color(0f, 0f, 0f, .18f);
        playerDecisionFocus.enabled = count > 0;
        playerDecisionOverlay.GetComponent<Image>().color = count > 0 ? Color.clear : ConfirmationTheme.Load().StrengthenLowlight(shade);
        if (count > 0)
            playerDecisionFocus.Configure(this, settings, playerDecisionBoxes, playerDecisionColors,
                playerDecisionFlags, count, 1f, captureInput: false, confirmation: 1f, lowlight: shade);

        void AddFocus(CardController card, float strength)
        {
            if (card == null || !card.gameObject.activeInHierarchy || card.artworkImage == null) return;
            (aceSelectionEffect != null ? aceSelectionEffect.FocusArtwork(card) : card.artworkImage.rectTransform).GetWorldCorners(playerDecisionCorners);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (Vector3 corner in playerDecisionCorners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            Vector2 center = (min + max) * .5f;
            Vector2 size = max - min;
            playerDecisionBoxes[count] = new Vector4(center.x, center.y, size.x, size.y);
            Color tint = playerDecisionGlowColor;
            playerDecisionColors[count] = new Vector4(tint.r, tint.g, tint.b, tint.a * pulse * strength);
            playerDecisionFlags[count] = new Vector4(1f, 0f, 0f, 0f);
            count++;
        }
    }
}

public partial class TurnManager
{
    IEnumerator PlayerDirectAttackWithGuard(CardController attacker)
    {
        if (attacker == null || IsBattleEnded) yield break;
        resolvingPlayerCardAttack = true;
        try
        {
            CardController blocker = SelectEnemyBlocker(attacker);
            if (blocker != null)
            {
                if (attackArrowManager != null)
                    attackArrowManager.ShowPlayerArrow(attacker.GetComponent<RectTransform>(), blocker.GetComponent<RectTransform>());
                yield return PlayAttackBattleMotion(attacker,blocker,true);
                if (!IsBattleEnded && attacker != null && blocker != null) ResolveCardBattle(attacker, blocker);
            }
            else {yield return PlayAttackMotion(attacker,new List<CardController>(),new List<CardController>(),null);if(!IsBattleEnded)StartBattleEndResult();}
        }
        finally
        {
            resolvingPlayerCardAttack = false;
            HideAttackArrow();
            if (!IsBattleEnded) ShowAttackableCards();
        }
    }
}


public partial class TurnManager
{
    RectTransform enemyHandChoiceOverlay;
    RectTransform enemyHandChoiceBody;
    CanvasGroup enemyHandSource;
    float enemyHandSourceAlpha, enemyHandOpen;
    bool enemyHandReady;
    int enemyHandChoiceRevision, enemyDiscardIndex;
    CardData enemyDiscardCard;
    bool enemyDiscardSourceIsEnemy;
    CardController playerDiscardTarget;
    readonly List<CardController> playerDiscardHand = new List<CardController>();
    readonly List<Button> enemyHandOptions = new List<Button>();
    readonly List<Vector2> enemyHandOriginCenters = new List<Vector2>();
    readonly List<Vector2> enemyHandOriginSizes = new List<Vector2>();
    public bool IsChoosingEnemyHand { get; private set; }
    readonly InactivityTimerRule enemyHandChoiceTimer = new InactivityTimerRule(10f);

    public void BeginEnemyHandChoice()
    {
        if (IsBattleEnded || IsChoosingEnemyHand || handDealer == null ||
            handDealer.enemyHandCards == null || handDealer.enemyHandCards.Count == 0) return;
        int index = UnityEngine.Random.Range(0, handDealer.enemyHandCards.Count);
        StartCoroutine(ShowEnemyHandDiscard(index, handDealer.enemyHandCards[index]));
    }

    internal IEnumerator ShowEnemyHandDiscard(int index, CardData discarded, bool sourceIsEnemy = false,
        CardController playerTarget = null)
    {
        if (IsBattleEnded || IsChoosingEnemyHand || handDealer == null || discarded == null) yield break;
        enemyDiscardSourceIsEnemy = sourceIsEnemy;
        playerDiscardTarget = playerTarget;
        playerDiscardHand.Clear();
        if (sourceIsEnemy) playerDiscardHand.AddRange(TCardAIUnityBridge.GetCards(handDealer.handArea));
        int count = sourceIsEnemy ? playerDiscardHand.Count : handDealer.enemyHandCards.Count;
        if (count == 0) yield break;
        if (sourceIsEnemy && !playerDiscardHand.Contains(playerTarget)) yield break;
        EnsurePlayerDecisionUi();
        if (playerDecisionOverlay == null || handDealer.cardBackSprite == null)
        {
            CommitEnemyHandDiscard(index, discarded);
            yield break;
        }

        if (enemyHandChoiceOverlay != null) Destroy(enemyHandChoiceOverlay.gameObject);
        var source = playerDecisionOverlay.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = new GameObject("Enemy Hand Choice", typeof(RectTransform), typeof(Canvas),
            typeof(GraphicRaycaster), typeof(Image));
        overlay.layer = source.gameObject.layer;
        enemyHandChoiceOverlay = (RectTransform)overlay.transform;
        enemyHandChoiceOverlay.SetParent(source.transform, false);
        enemyHandChoiceOverlay.anchorMin = Vector2.zero;
        enemyHandChoiceOverlay.anchorMax = Vector2.one;
        enemyHandChoiceOverlay.offsetMin = enemyHandChoiceOverlay.offsetMax = Vector2.zero;
        var canvas = overlay.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = source.sortingLayerID;
        canvas.sortingOrder = source.sortingOrder + 230;
        overlay.GetComponent<Image>().color = Color.clear;

        enemyHandChoiceBody = NewEnemyHandRect(enemyHandChoiceOverlay, "Opponent hand fan");
        var prompt = NewEnemyHandRect(enemyHandChoiceBody, "Prompt");
        var promptBackground = prompt.gameObject.AddComponent<Image>();
        promptBackground.color = new Color(.06f, .08f, .115f, .9f);
        promptBackground.raycastTarget = false;
        var label = CreateResultLabel(prompt, "Prompt text", sourceIsEnemy ? "Opponent chooses a card" : "Choose a card", Vector2.zero,
            new Vector2(275f, 42f), 36, new Color(1f, .96f, .85f));
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(10f, 2f);
        labelRect.offsetMax = new Vector2(-10f, -2f);
        label.raycastTarget = false;
        prompt.gameObject.SetActive(false);
        enemyHandOptions.Clear();
        enemyHandOriginCenters.Clear();
        enemyHandOriginSizes.Clear();
        CacheEnemyHandOrigins();
        for (int i = 0; i < count; i++)
        {
            var rect = NewEnemyHandRect(enemyHandChoiceBody, "Hand selection card " + (i + 1));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sourceIsEnemy ? playerDiscardHand[i].data.artwork : handDealer.cardBackSprite;
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.04f, .03f, .055f, .85f);
            shadow.effectDistance = new Vector2(1.5f, -4f);
            var edge = rect.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, .87f, .63f, .84f);
            edge.effectDistance = new Vector2(1f, -1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.interactable = false;
            int slot = i;
            button.onClick.AddListener(() => ChooseEnemyHandCard(slot));
            enemyHandOptions.Add(button);
        }

        enemyDiscardIndex = index;
        enemyDiscardCard = discarded;
        int revision = ++enemyHandChoiceRevision;
        IsChoosingEnemyHand = true;
        enemyHandReady = false;
        enemyHandOpen = 0f;
        decisionCountdown.Reset();
        try
        {
            var shade = overlay.GetComponent<Image>();
            const float openingDuration = .28f;
            for (float elapsed = 0f; elapsed < openingDuration; elapsed += Time.unscaledDeltaTime)
            {
                if (!IsChoosingEnemyHand || IsBattleEnded) yield break;
                enemyHandOpen = Mathf.Clamp01(elapsed / openingDuration);
                shade.color = new Color(0f, 0f, 0f, .38f * enemyHandOpen);
                PositionEnemyHandChoice();
                yield return null;
            }
            if (!IsChoosingEnemyHand || IsBattleEnded) yield break;
            shade.color = new Color(0f, 0f, 0f, .38f);
            enemyHandOpen = 1f;
            PositionEnemyHandChoice();
            prompt.gameObject.SetActive(true);
            foreach (var button in enemyHandOptions) button.interactable = !sourceIsEnemy;
            enemyHandReady = true;
            decisionCountdown.Reset();
            if (sourceIsEnemy)
            {
                yield return new WaitForSecondsRealtime(.34f);
                if (IsChoosingEnemyHand && !IsBattleEnded && revision == enemyHandChoiceRevision)
                    ChooseEnemyHandCard(playerDiscardHand.IndexOf(playerTarget));
            }
            while (IsChoosingEnemyHand && !IsBattleEnded && revision == enemyHandChoiceRevision)
                yield return null;
        }
        finally
        {
            if (IsChoosingEnemyHand && revision == enemyHandChoiceRevision) CloseEnemyHandChoice();
        }
    }

    static RectTransform NewEnemyHandRect(RectTransform parent, string objectName)
    {
        var obj = new GameObject(objectName, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        return rect;
    }

    void CacheEnemyHandOrigins()
    {
        var hand = enemyDiscardSourceIsEnemy ? handDealer.handArea : handDealer.enemyHandArea;
        if (hand == null) return;
        Canvas.ForceUpdateCanvases();
        foreach (Transform child in hand)
        {
            if (!child.gameObject.activeInHierarchy || !(child is RectTransform rect)) continue;
            enemyHandOriginCenters.Add(enemyHandChoiceOverlay.InverseTransformPoint(rect.TransformPoint(rect.rect.center)));
            enemyHandOriginSizes.Add(new Vector2(
                enemyHandChoiceOverlay.InverseTransformVector(rect.TransformVector(Vector3.right * rect.rect.width)).magnitude,
                enemyHandChoiceOverlay.InverseTransformVector(rect.TransformVector(Vector3.up * rect.rect.height)).magnitude));
        }
        enemyHandSource = hand.GetComponent<CanvasGroup>();
        if (enemyHandSource == null) enemyHandSource = hand.gameObject.AddComponent<CanvasGroup>();
        enemyHandSourceAlpha = enemyHandSource.alpha;
        enemyHandSource.alpha = 0f;
    }

    void ChooseEnemyHandCard(int slot)
    {
        if (!IsChoosingEnemyHand || !enemyHandReady || IsBattleEnded || slot < 0 || slot >= enemyHandOptions.Count) return;
        enemyHandReady = false;
        foreach (var button in enemyHandOptions) button.interactable = false;
        decisionCountdown.Reset();
        StartCoroutine(AnimateEnemyHandDiscard(slot, enemyHandChoiceRevision));
    }

    IEnumerator AnimateEnemyHandDiscard(int slot, int revision)
    {
        var card = (RectTransform)enemyHandOptions[slot].transform;
        var origin = (Vector2)enemyHandChoiceOverlay.InverseTransformPoint(card.position);
        Vector2 startSize = card.sizeDelta;
        float startAngle = card.localEulerAngles.z;
        float bodyScale = enemyHandChoiceBody.localScale.x;
        startSize *= bodyScale;
        card.SetParent(enemyHandChoiceOverlay, false);
        card.localRotation = Quaternion.Euler(0f, 0f, startAngle);
        card.anchoredPosition = origin;
        card.sizeDelta = startSize;
        card.GetComponent<Outline>().effectColor = new Color(1f, .96f, .81f);
        var shade = enemyHandChoiceOverlay.GetComponent<Image>();
        enemyHandChoiceBody.GetChild(0).gameObject.SetActive(false);

        const float hold = .07f, travel = .27f;
        try
        {
            for (float elapsed = 0f; elapsed < hold + travel; elapsed += Time.unscaledDeltaTime)
            {
                if (IsBattleEnded || !IsChoosingEnemyHand) yield break;
                float t = Mathf.Clamp01((elapsed - hold) / travel);
                float path = 1f - Mathf.Pow(1f - t, 2.5f);
                if ((enemyDiscardSourceIsEnemy ? playerGraveyard : enemyGraveyard) is RectTransform pile)
                {
                    var destination = (Vector2)enemyHandChoiceOverlay.InverseTransformPoint(pile.TransformPoint(pile.rect.center));
                    Vector2 size = GetDiscardCardSize(pile);
                    Vector2 converted = new Vector2(
                        enemyHandChoiceOverlay.InverseTransformVector(pile.TransformVector(Vector3.right * size.x)).magnitude,
                        enemyHandChoiceOverlay.InverseTransformVector(pile.TransformVector(Vector3.up * size.y)).magnitude);
                    card.anchoredPosition = Vector2.Lerp(origin, destination, path) +
                        Vector2.up * (Mathf.Sin(path * Mathf.PI) * Mathf.Min(110f, enemyHandChoiceOverlay.rect.height * .075f));
                    card.sizeDelta = Vector2.Lerp(startSize, converted, path);
                    card.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startAngle, 0f, path));
                }
                else
                {
                    card.anchoredPosition = origin + Vector2.up * (startSize.y * path);
                    card.sizeDelta = startSize * (1f - .7f * path);
                }
                enemyHandOpen = 1f - Mathf.SmoothStep(0f, 1f, t);
                shade.color = new Color(0f, 0f, 0f, .38f * enemyHandOpen);
                PositionEnemyHandChoice();
                yield return null;
            }
            if (!IsBattleEnded && IsChoosingEnemyHand && revision == enemyHandChoiceRevision)
                CommitEnemyHandDiscard(enemyDiscardIndex, enemyDiscardCard);
        }
        finally
        {
            if (revision == enemyHandChoiceRevision) CloseEnemyHandChoice();
        }
    }

    void CommitEnemyHandDiscard(int index, CardData discarded)
    {
        if (enemyDiscardSourceIsEnemy)
        {
            if (playerDiscardTarget != null && handDealer != null &&
                playerDiscardTarget.transform.parent == handDealer.handArea)
            {
                DiscardPlayerHandCard(playerDiscardTarget);
                handDealer.handController?.RefreshProLayout();
            }
            return;
        }
        var cards = handDealer != null ? handDealer.enemyHandCards : null;
        if (cards == null || discarded == null) return;
        if (index < 0 || index >= cards.Count || cards[index] != discarded) index = cards.IndexOf(discarded);
        if (index >= 0) handDealer.DiscardEnemyHandAt(index);
    }

    internal void RecordEnemyHandDiscard(CardData data)
    {
        var prefab = handDealer != null && handDealer.cardPrefab != null ? handDealer.cardPrefab : cardPrefab;
        if (enemyGraveyard == null || prefab == null) return;
        var instance = Instantiate(prefab, transform);
        if (!instance.TryGetComponent<CardController>(out var card))
        {
            Destroy(instance);
            return;
        }
        card.SetData(data);
        SendToGraveyard(instance, enemyGraveyard);
    }

    void CloseEnemyHandChoice()
    {
        IsChoosingEnemyHand = enemyHandReady = false;
        if (enemyHandSource != null) enemyHandSource.alpha = enemyHandSourceAlpha;
        enemyHandSource = null;
        enemyDiscardCard = null;
        playerDiscardTarget = null;
        if (enemyHandChoiceOverlay != null) enemyHandChoiceOverlay.gameObject.SetActive(false);
        decisionCountdown.Reset();
    }

    void PositionEnemyHandChoice()
    {
        if (!IsChoosingEnemyHand || enemyHandChoiceBody == null) return;
        var overlay = enemyHandChoiceOverlay;
        var canvas = overlay.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Rect safe = Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, safe.min, camera, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, safe.max, camera, out var max);
        Vector2 available = max - min;
        float fanWidth = Mathf.Max(1f, Mathf.Min(available.x * .86f, available.y * .82f));
        enemyHandChoiceBody.localScale = Vector3.one;
        float direction = enemyDiscardSourceIsEnemy ? -1f : 1f;
        enemyHandChoiceBody.anchoredPosition = (min + max) * .5f + Vector2.up * (available.y * .15f * direction);
        float width = Mathf.Max(1f, Mathf.Min(fanWidth * .22f, available.y * .157f));
        float height = width / .704f;
        int count = enemyHandOptions.Count;
        float pitch = Mathf.Min(width * .65f, (fanWidth - width * 1.25f) / Mathf.Max(1, count - 1));
        float center = (count - 1) * .5f;
        for (int i = 0; i < count; i++)
        {
            var rect = (RectTransform)enemyHandOptions[i].transform;
            if (rect.parent != enemyHandChoiceBody) continue;
            float offset = i - center;
            float edge = offset / Mathf.Max(1f, center);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((enemyHandOpen - .075f * Mathf.Abs(edge)) / .925f));
            var end = new Vector2(offset * pitch, direction * edge * edge * height * .12f);
            var start = i < enemyHandOriginCenters.Count ? enemyHandOriginCenters[i] - enemyHandChoiceBody.anchoredPosition
                : new Vector2(offset * width * .38f, direction * available.y * .50f);
            var startSize = i < enemyHandOriginSizes.Count ? enemyHandOriginSizes[i] : new Vector2(width, height) * .65f;
            rect.anchoredPosition = Vector2.Lerp(start, end, t);
            rect.sizeDelta = Vector2.Lerp(startSize, new Vector2(width, height), t);
            rect.localRotation = Quaternion.Euler(0f, 0f, direction * edge * 17f * t);
        }
        var prompt = (RectTransform)enemyHandChoiceBody.GetChild(0);
        prompt.anchoredPosition = new Vector2(0f, -height * .95f);
        prompt.sizeDelta = new Vector2(fanWidth * .50f, Mathf.Max(22f, width * .45f));
    }
}

public partial class TurnManager
{
    RectTransform handLimitChoiceOverlay;
    RectTransform handLimitChoiceBody;
    Button handLimitConfirmButton;
    Text handLimitSelectionCount;
    CanvasGroup handLimitHandVisibility;
    bool handLimitHandHidden;
    float handLimitSavedHandAlpha;
    readonly Dictionary<GameObject, Outline> handLimitChoiceOutlines = new Dictionary<GameObject, Outline>();
    readonly Dictionary<GameObject, RectTransform> handLimitCardPreviews = new Dictionary<GameObject, RectTransform>();
    readonly Dictionary<GameObject, Vector2> handLimitPreviewPositions = new Dictionary<GameObject, Vector2>();
    readonly HashSet<GameObject> handLimitIncomingPreviews = new HashSet<GameObject>();

    public void ShowHandLimitChoice(List<CardController> cards)
    {
        if (IsBattleEnded || handDealer == null || cards == null || cards.Count == 0) return;
        EnsurePlayerDecisionUi();
        if (playerDecisionOverlay == null) return;
        if (handLimitChoiceOverlay != null) Destroy(handLimitChoiceOverlay.gameObject);
        handLimitChoiceOutlines.Clear(); handLimitCardPreviews.Clear(); handLimitPreviewPositions.Clear(); handLimitIncomingPreviews.Clear();
        Canvas source = playerDecisionOverlay.GetComponentInParent<Canvas>().rootCanvas;
        var overlay = new GameObject("Hand Limit Choice", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image), typeof(CanvasGroup));
        overlay.layer = source.gameObject.layer;
        handLimitChoiceOverlay = (RectTransform)overlay.transform;
        handLimitChoiceOverlay.SetParent(source.transform, false);
        handLimitChoiceOverlay.anchorMin = Vector2.zero; handLimitChoiceOverlay.anchorMax = Vector2.one;
        handLimitChoiceOverlay.offsetMin = handLimitChoiceOverlay.offsetMax = Vector2.zero;
        var canvas = overlay.GetComponent<Canvas>(); canvas.overrideSorting = true;
        canvas.sortingLayerID = source.sortingLayerID; canvas.sortingOrder = source.sortingOrder + 235;
        overlay.GetComponent<Image>().color = new Color(0, 0, 0, .57f);
        var group = overlay.GetComponent<CanvasGroup>(); group.ignoreParentGroups = true;
        group.interactable = group.blocksRaycasts = true;
        var body = new GameObject("Discard Content", typeof(RectTransform)); body.layer = overlay.layer;
        handLimitChoiceBody = (RectTransform)body.transform;
        handLimitChoiceBody.SetParent(overlay.transform, false);
        handLimitChoiceBody.anchorMin = handLimitChoiceBody.anchorMax = new Vector2(.5f, .5f);
        // The root includes both the window and the incoming cards for safe-area placement.
        handLimitChoiceBody.sizeDelta = new Vector2(660, 900);
        var surface = new GameObject("Hand Limit Window", typeof(RectTransform)); surface.layer = body.layer;
        var surfaceRect = (RectTransform)surface.transform; surfaceRect.SetParent(body.transform, false);
        ConfirmationWindow.SetRect(surfaceRect, new Vector2(0, 115), new Vector2(660, 670));
        ConfirmationWindow.AddSurface(surfaceRect);
        int required = handDealer.RequiredHandLimitDiscards;
        CreateResultLabel(body.transform, "Title", "Hand Limit", new Vector2(0, 410), new Vector2(600, 44), 32, Color.white);
        CreateResultLabel(body.transform, "Instruction", $"Select {required} card{(required == 1 ? "" : "s")} to keep your hand at {handDealer.maxHandSize}.",
            new Vector2(0, 350), new Vector2(620, 34), 21, new Color(.87f, .89f, .94f));
        var incoming = new List<CardController>(); var existing = new List<CardController>();
        foreach (var original in cards)
        {
            bool added = false;
            foreach (var item in handDealer.HandLimitIncomingCards) if (item == original.gameObject) { added = true; break; }
            if (added) incoming.Add(original); else existing.Add(original);
        }
        // Keep the usual 9-10 existing cards inside; recover sensibly if additions were not recorded.
        while (incoming.Count > 2 && existing.Count < handDealer.maxHandSize) { existing.Add(incoming[0]); incoming.RemoveAt(0); }
        while (existing.Count > handDealer.maxHandSize) { incoming.Insert(0, existing[existing.Count - 1]); existing.RemoveAt(existing.Count - 1); }
        for (int i = 0; i < existing.Count; i++)
        {
            int row = i / 5, rowCount = Mathf.Min(5, existing.Count - row * 5);
            CreateHandLimitCandidate(existing[i], new Vector2((i % 5 - (rowCount - 1) * .5f) * 118, 210 - row * 180), false);
        }
        for (int i = 0; i < incoming.Count; i++)
        {
            int row = i / 5, rowCount = Mathf.Min(5, incoming.Count - row * 5);
            CreateHandLimitCandidate(incoming[i], new Vector2((i % 5 - (rowCount - 1) * .5f) * 164, -348 - row * 225), true);
        }
        handLimitSelectionCount = CreateResultLabel(body.transform, "Selection Count", $"0 / {required} selected", new Vector2(0, -96),
            new Vector2(600, 30), 20, new Color(.95f, .88f, .69f));
        var clear = ConfirmationWindow.CreateChoice(handLimitChoiceBody, "Clear Selection", "Clear Selection", false, handDealer.CancelHandLimitDiscardSelection);
        handLimitConfirmButton = ConfirmationWindow.CreateChoice(handLimitChoiceBody, "Discard", "Discard", true, handDealer.ConfirmHandLimitDiscard);
        ConfirmationWindow.SetRect((RectTransform)clear.transform, new Vector2(-140, -167), new Vector2(238, 54));
        ConfirmationWindow.SetRect((RectTransform)handLimitConfirmButton.transform, new Vector2(140, -167), new Vector2(238, 54));
        handLimitConfirmButton.interactable = false;
        if (!handLimitHandHidden && handDealer.handArea != null)
        {
            handLimitHandVisibility = handDealer.handArea.GetComponent<CanvasGroup>();
            if (handLimitHandVisibility == null) handLimitHandVisibility = handDealer.handArea.gameObject.AddComponent<CanvasGroup>();
            handLimitSavedHandAlpha = handLimitHandVisibility.alpha;
            handLimitHandVisibility.alpha = 0;
            handLimitHandHidden = true;
        }
        decisionCountdown.Reset(); PositionHandLimitChoice();
    }

    void CreateHandLimitCandidate(CardController original, Vector2 position, bool incoming)
    {
        var preview = new GameObject(incoming ? "Incoming Card" : "Existing Hand Card", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        preview.layer = handLimitChoiceBody.gameObject.layer;
        var rect = (RectTransform)preview.transform; rect.SetParent(handLimitChoiceBody, false);
        ConfirmationWindow.SetRect(rect, position, incoming ? new Vector2(132, 202) : new Vector2(98, 150));
        var image = preview.GetComponent<Image>(); image.sprite = original.data.artwork; image.preserveAspect = true;
        image.color = image.sprite != null ? Color.white : new Color(.3f, .27f, .21f, 1);
        var outline = preview.GetComponent<Outline>(); outline.effectColor = new Color(1, .88f, .52f, 1);
        outline.effectDistance = new Vector2(3, -3); outline.enabled = false;
        handLimitChoiceOutlines.Add(original.gameObject, outline);
        handLimitCardPreviews.Add(original.gameObject, rect); handLimitPreviewPositions.Add(original.gameObject, position);
        if (incoming) handLimitIncomingPreviews.Add(original.gameObject);
        var button = preview.GetComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => handDealer.SelectHandLimitDiscardCard(original.gameObject));
        if (image.sprite == null) CreateResultLabel(rect, "Card Name", original.data.cardName, Vector2.zero, rect.sizeDelta, 18, Color.white);
    }

    public void UpdateHandLimitChoiceSelection()
    {
        foreach (var choice in handLimitChoiceOutlines)
        {
            bool selected = handDealer != null && handDealer.IsHandLimitDiscardSelected(choice.Key);
            if (choice.Value != null) choice.Value.enabled = selected;
            if (handLimitCardPreviews.TryGetValue(choice.Key, out var rect) && rect != null)
                rect.anchoredPosition = handLimitPreviewPositions[choice.Key] + (selected ? new Vector2(0, 7) : Vector2.zero);
        }
        int count = handDealer != null ? handDealer.SelectedHandLimitDiscardCards.Count : 0;
        int required = handDealer != null ? handDealer.RequiredHandLimitDiscards : 0;
        if (handLimitSelectionCount != null) handLimitSelectionCount.text = $"{count} / {required} selected";
        if (handLimitConfirmButton != null) handLimitConfirmButton.interactable = required > 0 && count == required;
    }

    public IEnumerator AnimateHandLimitDiscards(List<GameObject> discarded, System.Action commit)
    {
        if (handLimitChoiceOverlay == null || !handLimitChoiceOverlay.gameObject.activeSelf) { commit?.Invoke(); yield break; }
        var group = handLimitChoiceOverlay.GetComponent<CanvasGroup>(); group.interactable = false;
        decisionCountdown.Reset();
        var previews = new List<RectTransform>(); var starts = new List<Vector3>();
        foreach (var card in discarded)
            if (handLimitCardPreviews.TryGetValue(card, out var rect) && rect != null)
            {
                previews.Add(rect); starts.Add(rect.position);
                if (rect.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
                rect.SetAsLastSibling();
            }
        var graveRect = playerGraveyard as RectTransform;
        Vector3 target = graveRect != null ? graveRect.TransformPoint(graveRect.rect.center) :
            playerGraveyard != null ? playerGraveyard.position : handLimitChoiceBody.TransformPoint(new Vector3(-280, -420));
        float elapsed = 0;
        while (elapsed < .36f && !IsBattleEnded)
        {
            elapsed += Time.unscaledDeltaTime; float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .36f));
            for (int i = 0; i < previews.Count; i++) if (previews[i] != null)
            {
                previews[i].position = Vector3.Lerp(starts[i], target, t);
                previews[i].localScale = Vector3.one * Mathf.Lerp(1, .25f, t);
                previews[i].GetComponent<Image>().color = new Color(1, 1, 1, 1 - Mathf.Clamp01((t - .8f) / .2f));
            }
            yield return null;
        }
        if (IsBattleEnded) yield break;
        commit?.Invoke();
        // A layout frame settles the actual hand after its selected cards are removed.
        yield return null;
        var joins = new List<RectTransform>(); var joinStarts = new List<Vector3>(); var destinations = new List<RectTransform>();
        foreach (var card in handLimitIncomingPreviews)
        {
            if (card == null || card.transform.parent != handDealer.handArea || !handLimitCardPreviews.TryGetValue(card, out var rect) || rect == null) continue;
            var controller = card.GetComponent<CardController>();
            joins.Add(rect); joinStarts.Add(rect.position);
            destinations.Add(controller != null && controller.artworkImage != null ? controller.artworkImage.rectTransform : (RectTransform)card.transform);
        }
        elapsed = 0;
        while (elapsed < .24f && !IsBattleEnded)
        {
            elapsed += Time.unscaledDeltaTime; float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .24f));
            for (int i = 0; i < joins.Count; i++) if (joins[i] != null && destinations[i] != null)
            {
                joins[i].position = Vector3.Lerp(joinStarts[i], destinations[i].TransformPoint(destinations[i].rect.center), t);
                joins[i].GetComponent<Image>().color = new Color(1, 1, 1, 1 - t);
            }
            if (group != null) group.alpha = 1 - t;
            yield return null;
        }
    }

    public void CloseHandLimitChoice()
    {
        if (handLimitHandHidden && handLimitHandVisibility != null) handLimitHandVisibility.alpha = handLimitSavedHandAlpha;
        handLimitHandHidden = false;
        if (handLimitChoiceOverlay != null) handLimitChoiceOverlay.gameObject.SetActive(false);
        handLimitChoiceOutlines.Clear(); handLimitCardPreviews.Clear(); handLimitPreviewPositions.Clear(); handLimitIncomingPreviews.Clear();
        if (handLimitConfirmButton != null) handLimitConfirmButton.interactable = false;
        decisionCountdown.Reset();
    }

    void PositionHandLimitChoice()
    {
        if (handLimitChoiceBody == null || handLimitChoiceOverlay == null || !handLimitChoiceOverlay.gameObject.activeSelf) return;
        RectTransform board = playerDecisionBoard != null ? playerDecisionBoard : handLimitChoiceOverlay;
        Vector2 size = board.rect.size;
        float scale = Mathf.Min(Mathf.Max(.5f, playerDecisionPanelScale), Mathf.Min(size.x / 720f, size.y / 1040f));
        handLimitChoiceBody.localScale = Vector3.one * Mathf.Max(.1f, scale);
        ConfirmationWindow.PositionOnScreen(handLimitChoiceBody, handLimitChoiceOverlay, board.TransformPoint(board.rect.center), ConfirmationTheme.Load().handLimitOffset);
        handLimitChoiceOverlay.SetAsLastSibling();
    }
}
