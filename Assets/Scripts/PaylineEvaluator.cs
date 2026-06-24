using UnityEngine;

/// <summary>
/// PaylineEvaluator.cs
/// Pure-logic helper that checks the middle payline and computes payout.
/// Has no MonoBehaviour dependency so it can be unit-tested standalone.
/// </summary>
public static class PaylineEvaluator
{
    // ──────────────────────────────────────────────────────────────
    //  Result type
    // ──────────────────────────────────────────────────────────────

    /// <summary>Everything the caller needs to know about a spin result.</summary>
    public struct SpinResult
    {
        /// <summary>True when at least one payline is a winner.</summary>
        public bool IsWin;

        /// <summary>Total coins won (0 when IsWin is false).</summary>
        public int Payout;

        /// <summary>The multiplier of the winning symbol (0 when no win).</summary>
        public int WinMultiplier;

        /// <summary>Number of WILD symbols on the payline (0–3).</summary>
        public int WildCount;

        /// <summary>True when all three payline symbols are WILD (jackpot condition).</summary>
        public bool IsJackpot;

        /// <summary>True when WildCount >= GameConstants.WILDS_FOR_FREE_SPINS.</summary>
        public bool AwardsFreeSpins;

        /// <summary>The resolved (non-wild) symbol that determined the win, or null.</summary>
        public Symbol WinningSymbol;
    }

    // ──────────────────────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Evaluates the middle payline across three reel results and
    /// returns a fully-populated <see cref="SpinResult"/>.
    /// </summary>
    /// <param name="reelSymbols">
    ///   Array of exactly 3 Symbol references representing the middle-row
    ///   symbol on each reel (left → right).
    /// </param>
    /// <param name="bet">The player's current bet amount in coins.</param>
    /// <returns>A <see cref="SpinResult"/> with full win/payout information.</returns>
    public static SpinResult Evaluate(Symbol[] reelSymbols, int bet)
    {
        if (reelSymbols == null || reelSymbols.Length != GameConstants.REEL_COUNT)
        {
            Debug.LogError("[PaylineEvaluator] reelSymbols must have exactly REEL_COUNT entries.");
            return default;
        }

        SpinResult result = default;

        // ── Count wilds ──────────────────────────────────────────
        int wildCount = 0;
        foreach (Symbol s in reelSymbols)
            if (s != null && s.IsWild) wildCount++;

        result.WildCount = wildCount;

        // ── Jackpot: all three are WILD ──────────────────────────
        if (wildCount == GameConstants.WILDS_FOR_JACKPOT)
        {
            result.IsWin = true;
            result.IsJackpot = true;
            result.AwardsFreeSpins = true;

            // Find the WILD symbol SO to grab its multiplier
            Symbol wildSymbol = FindWild(reelSymbols);
            result.WinMultiplier = wildSymbol != null ? wildSymbol.Multiplier : 1;
            result.WinningSymbol = wildSymbol;
            result.Payout = bet * result.WinMultiplier;
            return result;
        }

        // ── Free-spin trigger (2 Wilds, not jackpot) ────────────
        if (wildCount >= GameConstants.WILDS_FOR_FREE_SPINS)
            result.AwardsFreeSpins = true;

        // ── Standard 3-of-a-kind check with wild substitution ───
        // Collect non-wild symbols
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
                    resolvedSymbol = s;          // first non-wild becomes the reference
                else if (s != resolvedSymbol)
                    return result;               // two different non-wild symbols → no win
            }
        }

        // If all three are non-wild and match (or wilds substitute)
        if (resolvedSymbol != null && !hasNull)
        {
            result.IsWin = true;
            result.WinningSymbol = resolvedSymbol;
            result.WinMultiplier = resolvedSymbol.Multiplier;
            result.Payout = bet * result.WinMultiplier;
        }
        // Edge-case: only wilds remain but < 3 (e.g., one wild two empties) → no win

        return result;
    }

    // ──────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>Returns the first WILD symbol found in the array, or null.</summary>
    private static Symbol FindWild(Symbol[] symbols)
    {
        foreach (Symbol s in symbols)
            if (s != null && s.IsWild) return s;
        return null;
    }
}
