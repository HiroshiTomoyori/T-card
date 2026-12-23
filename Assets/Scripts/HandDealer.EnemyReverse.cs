using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class HandDealer
{
    bool resolvingEnemyReverseBatch;
    public IEnumerator DamageEnemyWallsAndWait(IEnumerable<GameObject> requested)
    {
        while(resolvingEnemyReverseBatch)yield return null;
        var walls=new List<GameObject>();var cards=new List<CardData>();
        foreach(var wall in requested){if(wall==null||walls.Contains(wall)||wall.transform.parent!=enemyWallArea||!wall.activeInHierarchy)continue;
            var cg=wall.GetComponent<CanvasGroup>();var c=wall.GetComponentInChildren<CardController>();
            if((cg!=null&&cg.alpha<=.01f)||c==null||c.data==null)continue;walls.Add(wall);cards.Add(c.data);if(walls.Count==2)break;}
        if(walls.Count==0)yield break;
        resolvingEnemyReverseBatch=true;
        try{
            var slash=new List<Coroutine>();foreach(var wall in walls)slash.Add(StartCoroutine(PlayWallSlash(wall)));
            foreach(var animation in slash)yield return animation;
            yield return WallDestructionPresentation.Play(this,walls);
            foreach(var wall in walls){if(wall==null)continue;var cg=wall.GetComponent<CanvasGroup>();if(cg==null)cg=wall.AddComponent<CanvasGroup>();cg.alpha=0;cg.blocksRaycasts=cg.interactable=false;}
            enemyWallAliveCount=Mathf.Max(0,enemyWallAliveCount-walls.Count);
            if(turnManager==null)turnManager=FindFirstObjectByType<TurnManager>();
            var brain=turnManager!=null?turnManager.enemyAIBrain:TCardEnemyAIBrain.I;
            if(brain!=null)brain.MaximumResourceForAI=turnManager!=null&&turnManager.enemyResourceManager!=null?turnManager.enemyResourceManager.maxResource:0;
            int[] order=brain!=null&&turnManager!=null?brain.SelectReverseOrder(cards,enemyWallAliveCount,turnManager.PlayerWallCountForAI,
                TCardAIUnityBridge.GetCards(turnManager.playerBattleArea),TCardAIUnityBridge.GetCards(turnManager.enemyBattleArea),
                turnManager.enemyBattleArea!=null&&turnManager.enemyBattleArea.GetComponent<BattleAreaLayout>()!=null?turnManager.enemyBattleArea.GetComponent<BattleAreaLayout>().maxCards:6,
                EnemyKingRecoveryRemaining,TCardAIUnityBridge.GetCards(handArea).Count):Array.Empty<int>();
            var selected=new HashSet<int>(order);
            for(int i=0;i<cards.Count;i++)if(!selected.Contains(i))AddBrokenEnemyWallToHand(cards[i],brain);
            foreach(int i in order){if(turnManager!=null&&turnManager.IsBattleEnded)yield break;if(i<0||i>=cards.Count)continue;yield return ResolveBrokenEnemyReverse(cards[i],brain);}
            if(enemyWallAliveCount==0&&enableClimaxBgm){if(bgmSource!=null)bgmSource.Stop();yield return new WaitForSeconds(.5f);var voice=GetWarningVoiceByDifficulty();if(seSource!=null&&voice!=null)seSource.PlayOneShot(voice);yield return new WaitForSeconds(1);ChangeDangerBGM();}
        }finally{resolvingEnemyReverseBatch=false;}
    }
    void AddBrokenEnemyWallToHand(CardData data,TCardEnemyAIBrain brain)
    {
        enemyHandCards.Add(data);enemyHandCount=enemyHandCards.Count;
        while(enemyHandCards.Count>Mathf.Max(0,maxHandSize)){
            int least=0;for(int i=1;i<enemyHandCards.Count;i++)if((brain!=null?brain.GetCardValue(enemyHandCards[i]):enemyHandCards[i].power)<(brain!=null?brain.GetCardValue(enemyHandCards[least]):enemyHandCards[least].power))least=i;
            DiscardEnemyHandAt(least);
        }
        RefreshEnemyHandVisual();UpdateEnemyHandCountText();
    }
    IEnumerator ResolveBrokenEnemyReverse(CardData data,TCardEnemyAIBrain brain)
    {
        var area=turnManager!=null?turnManager.enemyBattleArea:null;
        if(area==null||cardPrefab==null||data==null||data.effectTypes==null||Array.IndexOf(data.effectTypes,EffectType.ShieldTrigger)<0||(!BattleAreaLayout.IsSpell(data)&&!BattleAreaLayout.CanAccept(area)))
        {if(data!=null)AddBrokenEnemyWallToHand(data,brain);yield break;}
        yield return CardPlayPresentation.Play(data,area,isEnemy:true,isReverse:true);
        if(turnManager.IsBattleEnded)yield break;
        var obj=Instantiate(cardPrefab,area);obj.name="EnemyReverse_"+data.cardName;
        // The prefab is only a layout template (its root height can be 1).
        // Initialize the same portrait geometry as player Reverse before field layout.
        SetupCardSize(obj,handCardSize);
        var card=obj.GetComponent<CardController>();if(card==null){Destroy(obj);AddBrokenEnemyWallToHand(data,brain);yield break;}
        card.SetData(data);card.MarkPlayedFromReverse();card.SetAttackable(false);
        if(obj.TryGetComponent<CardDrag>(out var drag))drag.enabled=false;
        if(obj.GetComponent<EnemyBattleCardTargetClick>()==null)obj.AddComponent<EnemyBattleCardTargetClick>();
        if(BattleAreaLayout.IsSpell(data))ActCardPresentation.HideOnField(card);
        var layout=area.GetComponent<BattleAreaLayout>();if(layout!=null){layout.Refresh();layout.PlaceImmediately(card);}
        if(CardEffectManager.I!=null)yield return CardEffectManager.I.ActivateOnSummonRoutine(card,true,true);
        while(turnManager!=null&&!turnManager.IsBattleEnded&&(turnManager.IsSelectingDestroyTarget()||IsWallPlacementRunning||PresentationSequenceLock.IsLocked))yield return null;
        if(card!=null&&BattleAreaLayout.IsSpell(data)&&card.transform.IsChildOf(area))turnManager.SendCardToOwnGraveyard(card);
    }
}
