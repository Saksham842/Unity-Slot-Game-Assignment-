using UnityEngine;

// Checks the payline and computes payouts.
public static class PaylineEvaluator
{
    public struct SpinResult
    {
        public bool IsWin;
        public int Payout;
        public int WinMultiplier;
        public int WildCount;
        public bool IsJackpot;
        public bool AwardsFreeSpins;
        public Symbol WinningSymbol;
    }

    public static SpinResult Evaluate(Symbol[] reelSymbols, int bet)
    {
        if (reelSymbols == null || reelSymbols.Length != GameConstants.REEL_COUNT)
        {
            Debug.LogError("[PaylineEvaluator] reelSymbols must have exactly REEL_COUNT entries.");
            return default;
        }

        SpinResult result = default;

        // Count wilds
        int wildCount = 0;
        foreach (Symbol s in reelSymbols)
            if (s != null && s.IsWild) wildCount++;

        result.WildCount = wildCount;

        // Jackpot: all three are WILD
        if (wildCount == GameConstants.WILDS_FOR_JACKPOT)
        {
            result.IsWin = true;
            result.IsJackpot = true;
            result.AwardsFreeSpins = true;

            Symbol wildSymbol = FindWild(reelSymbols);
            result.WinMultiplier = wildSymbol != null ? wildSymbol.Multiplier : 1;
            result.WinningSymbol = wildSymbol;
            result.Payout = bet * result.WinMultiplier;
            return result;
        }

        // Free-spin trigger (2 Wilds, not jackpot)
        if (wildCount >= GameConstants.WILDS_FOR_FREE_SPINS)
            result.AwardsFreeSpins = true;

        // Standard 3-of-a-kind check with wild substitution
        Symbol resolvedSymbol = null;
        bool hasNull = false;
        foreach (Symbol s in reelSymbols)
        {
            if (s == null)
            {
                hasNull = true;
                continue;
            }
            if (!s.IsWild)
            {
                if (resolvedSymbol == null)
                    resolvedSymbol = s;          // first non-wild is the reference
                else if (s != resolvedSymbol)
                    return result;               // different non-wild symbols -> no win
            }
        }

        // If matching (or wilds substitute)
        if (resolvedSymbol != null && !hasNull)
        {
            result.IsWin = true;
            result.WinningSymbol = resolvedSymbol;
            result.WinMultiplier = resolvedSymbol.Multiplier;
            result.Payout = bet * result.WinMultiplier;
        }

        return result;
    }

    private static Symbol FindWild(Symbol[] symbols)
    {
        foreach (Symbol s in symbols)
            if (s != null && s.IsWild) return s;
        return null;
    }
}
