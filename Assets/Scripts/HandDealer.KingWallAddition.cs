using System.Collections;
using UnityEngine;

public partial class HandDealer
{
    public IEnumerator PlayKingWallAddition(bool enemy)
    {
        var layout = GetWallLayout(enemy ? enemyWallArea : wallArea);
        if (layout == null) yield break;
        layout.ConfigureKingDeal(enemy ? enemyDeckPosition : deckPosition, openingShuffleSettings);
        if (!RecoverWallFromDeck(enemy, true)) yield break;
        while (layout != null && layout.IsAnimating) yield return null;
    }
}
