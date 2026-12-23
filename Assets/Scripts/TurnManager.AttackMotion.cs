using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public partial class TurnManager
{
    AttackMotionPresentation attackMotion;
    public IEnumerator PlayAttackBattleMotion(CardController attacker,CardController defender,bool guardIntercept=false)
    {
        if(attacker==null||defender==null)yield break;
        using(attacker.HoldAttackPresentation())
        using(defender.HoldAttackPresentation())
        {
        int outcome=CompareBattleCards(attacker,defender);
        var victims=new List<CardController>();if(outcome<=0)victims.Add(attacker);if(outcome>=0)victims.Add(defender);
        if(guardIntercept && GuardInterceptPresentation.CanPresent(defender))
            yield return GuardInterceptPresentation.Play(defender,this,()=>PlayAttackMotion(attacker,new List<CardController>{defender},victims,null,focusAlreadyVisible:true));
        else yield return PlayAttackMotion(attacker,new List<CardController>{defender},victims,null);
        }
    }
    public IEnumerator PlayAttackMotion(CardController attacker,IList<CardController> related,IList<CardController> victims,Transform zone,bool preserveWallFocus=false,bool focusAlreadyVisible=false)
    {
        if(attacker==null||IsBattleEnded)yield break;
        if(attackMotion==null)attackMotion=gameObject.AddComponent<AttackMotionPresentation>();
        bool enemy=enemyBattleArea!=null&&attacker.transform.IsChildOf(enemyBattleArea);
        yield return attackMotion.Play(this,attacker,related,victims,zone,enemy,IsMonarchCard(attacker.data),()=>{if(seSource!=null&&slashSE!=null)seSource.PlayOneShot(slashSE);},preserveWallFocus,focusAlreadyVisible);
    }
    IEnumerator PlayerWallAttackMotion(CardController attacker,List<GameObject> walls,CardController guard)
    {
        if(attacker==null)yield break;
        using(attacker.HoldAttackPresentation())
        {
        attacker.Tap();attacker.SetAttackable(false);
        resolvingPlayerCardAttack=true;
        try{
            if(guard!=null){yield return PlayAttackBattleMotion(attacker,guard,true);if(!IsBattleEnded&&attacker!=null&&guard!=null)ResolveCardBattle(attacker,guard);yield break;}
            var targets=new List<CardController>();foreach(var wall in walls)if(wall!=null)targets.Add(wall.GetComponent<CardController>());
            yield return PlayAttackMotion(attacker,targets,targets,handDealer.enemyWallArea,true);
            if(IsBattleEnded||attacker==null)yield break;
            handDealer.SuppressAttackWallSlash=true;
            try{yield return handDealer.DamageEnemyWallsAndWait(walls);}
            finally{handDealer.SuppressAttackWallSlash=false;}
        }finally{if(attackMotion!=null)attackMotion.ClearWallDestructionFocus();resolvingPlayerCardAttack=false;}
        }
    }
    IEnumerator EnemyWallAttackMotion(CardController attacker,List<GameObject> walls)
    {
        if(attacker==null)yield break;
        using(attacker.HoldAttackPresentation())
        {
        attacker.Tap();
        var targets=new List<CardController>();foreach(var wall in walls)if(wall!=null)targets.Add(wall.GetComponent<CardController>());
        try
        {
            yield return PlayAttackMotion(attacker,targets,targets,handDealer.wallArea,true);
            if(IsBattleEnded||attacker==null)yield break;
            handDealer.SuppressAttackWallSlash=true;
            try{yield return handDealer.DamagePlayerWallsAndWait(walls);}finally{handDealer.SuppressAttackWallSlash=false;}
        }
        finally{if(attackMotion!=null)attackMotion.ClearWallDestructionFocus();}
        }
    }
}
