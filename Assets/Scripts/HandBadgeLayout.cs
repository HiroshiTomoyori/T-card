using UnityEngine;

// Slots are based on card effects, so asynchronous fades cannot reorder badges.
internal static class HandBadgeLayout
{
    internal enum Kind { Swift, Act }

    internal static Vector2 Offset(CardData data, Kind kind, float cardWidth, CardActionGlowSettings settings)
    {
        int slot = CardActionIcon.IsGuard(data) ? 1 : 0;
        if (kind == Kind.Act && CardSwiftBadge.IsSwift(data)) slot++;
        return Vector2.up * (slot * cardWidth * settings.IdleGuardBadgeSize * 1.08f);
    }
}
