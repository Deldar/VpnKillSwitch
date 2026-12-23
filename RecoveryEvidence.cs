namespace VpnKillSwitch;

internal static class RecoveryEvidence
{
    internal static int Advance(int streak, bool requiresFreshEgress, long currentGeneration, ref long lastCountedGeneration)
    {
        if (requiresFreshEgress && currentGeneration == lastCountedGeneration)
            return streak;

        lastCountedGeneration = currentGeneration;
        return streak == int.MaxValue ? streak : streak + 1;
    }
}
