namespace SlotGame.Core
{
    /// <summary>
    /// Identifies every slot symbol available on each reel strip.
    /// </summary>
    public enum SymbolType
    {
        Cherry = 0,
        Bell = 1,
        TripleBar = 2,
        Seven = 3,
        WildStar = 4
    }

    /// <summary>
    /// Classifies the magnitude of a spin outcome for UI feedback and audio selection.
    /// </summary>
    public enum WinTier
    {
        None = 0,
        Consolation = 1,
        Standard = 2,
        BigWin = 3,
        Jackpot = 4
    }
}
