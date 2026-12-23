using System;
using System.Collections.Generic;
using UnityEngine;

public partial class TCardEnemyAIBrain
{
    // The caller supplies only walls already broken and revealed to this CPU.
    // Search retain/use choices and both orders of a double break, without deck peeking.
    public int[] SelectReverseOrder(IReadOnlyList<CardData> revealed, int ownWalls, int foeWalls,
        IReadOnlyList<CardController> playerField, IReadOnlyList<CardController> enemyField,
        int slots = 6, int kingRecoveries = 0, int opponentHandCount = 0)
    {
        BeginEvaluation();
        if (revealed == null || revealed.Count == 0) return Array.Empty<int>();
        var held = new List<CardData>();
        for (int i = 0; i < revealed.Count; i++) held.Add(revealed[i]);
        var initial = ReadStrategicState(held, 0, ownWalls, foeWalls, playerField, enemyField, slots);
        initial.kingRecoveries = Mathf.Max(0, kingRecoveries);
        var context = new StrategicSearch();
        float best = ReversePosition(initial, context);
        var bestOrder = new List<int>();
        SearchReverseOrders(initial, held, new List<int>(), context, opponentHandCount, ref best, bestOrder);
        if (showDecisionLog) Debug.Log("[AI Reverse] " + (bestOrder.Count == 0 ? "retain" : string.Join(",", bestOrder)) + " score=" + best);
        return bestOrder.ToArray();
    }

    void SearchReverseOrders(StrategicState state, List<CardData> revealed, List<int> order,
        StrategicSearch context, int opponentHandCount, ref float best, List<int> bestOrder)
    {
        if (order.Count >= 2) return;
        for (int i = 0; i < revealed.Count; i++)
        {
            if (state.used[i] || !HasEffect(revealed[i], EffectType.ShieldTrigger)) continue;
            foreach (var next in ReverseSuccessors(state, revealed[i], i, opponentHandCount))
            {
                order.Add(i);
                float value = ReversePosition(next, context);
                if (value > best + 1f) { best = value; bestOrder.Clear(); bestOrder.AddRange(order); }
                SearchReverseOrders(next, revealed, order, context, opponentHandCount, ref best, bestOrder);
                order.RemoveAt(order.Count - 1);
            }
        }
    }

    IEnumerable<StrategicState> ReverseSuccessors(StrategicState state, CardData data, int index, int opponentHandCount)
    {
        if (data == null) yield break;
        data.SetPowerFromName(); data.SetCostFromName();
        if (!IsSpell(data) && state.own.Count >= state.slots) yield break;
        var next = state.Copy(); next.used[index] = true;
        next.handValue -= state.retainedValues[index];
        if (HasEffect(data, EffectType.DestroyOneEnemyBattle))
        {
            // Preserve an Ace when there is no legal opposing target.
            for (int target = 0; target < next.foe.Count; target++)
            {
                var removed = next.Copy(); removed.foe.RemoveAt(target); yield return removed;
            }
            yield break;
        }
        if (HasEffect(data, EffectType.TapAllEnemyBattle))
        {
            bool useful = false;
            foreach (var unit in next.foe)
                if (!unit.tapped && !unit.data.IgnoresNine) { unit.tapped = true; useful = true; }
            if (useful) yield return next;
            yield break;
        }
        // Reverse Joker has mandatory clear; Extra Turn is a hand-play choice only.
        if (HasEffect(data, EffectType.JokerClearBattleArea)) { next.foe.Clear(); next.own.Clear(); }
        // Free normal placement: never Raise, pay mana, or acquire summon sickness.
        next.own.Add(new StrategicUnit { data = data, sick = false, tapped = false });
        if (HasEffect(data, EffectType.Draw1)) next.handValue += 650f;
        if (HasEffect(data, EffectType.ChargeTopDeck)) next.effectValue += 900f;
        if (HasEffect(data, EffectType.DiscardEnemyHand) && opponentHandCount > 0) next.effectValue += 500f;
        if (HasEffect(data, EffectType.RecoverWall) && next.ownWalls < 6 && next.kingRecoveries > 0)
        { next.ownWalls++; next.kingRecoveries--; }
        yield return next;
    }

    float ReversePosition(StrategicState state, StrategicSearch context)
    {
        // Survive the remaining attacks before assessing next turn's untap/counterattack.
        float danger = Pressure(state.foe, state.own, state.ownWalls, context);
        var counter = state.Copy();
        foreach (var unit in counter.own) { unit.tapped = false; unit.sick = false; }
        float pressure = Pressure(counter.own, counter.foe, counter.foeWalls, context);
        float score = state.handValue + state.effectValue + state.ownWalls * 1100f * profile.Walls;
        foreach (var unit in state.own) score += GetCardValue(unit.data) * profile.Material;
        foreach (var unit in state.foe) score -= GetCardValue(unit.data) * .9f;
        score += GuardCoverage(state.own, state.foe) * profile.Guard;
        score += Mathf.Min(pressure, 12000f) * .8f * profile.Attack;
        if (pressure >= 900000f) score += 3000000f;
        score -= danger >= 900000f ? 12000000f : danger * 1.1f * profile.Risk;
        return score;
    }
}
