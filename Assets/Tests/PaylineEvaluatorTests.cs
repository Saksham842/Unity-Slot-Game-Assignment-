using NUnit.Framework;
using UnityEngine;

/// <summary>
/// PaylineEvaluatorTests.cs
/// Edit-Mode unit tests for the PaylineEvaluator static class.
///
/// To run:
///   Window → General → Test Runner → Edit Mode → Run All
///
/// PaylineEvaluator has no MonoBehaviour dependency, so no scene setup is needed.
/// Each test creates temporary Symbol ScriptableObjects in memory and disposes them.
/// </summary>
[TestFixture]
public class PaylineEvaluatorTests
{
    // ──────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a non-wild Symbol ScriptableObject with the given multiplier.
    /// Caller is responsible for destroying it after the test.
    /// </summary>
    private Symbol MakeSymbol(string name, int multiplier, bool isWild = false, int rarity = 5)
    {
        Symbol s = ScriptableObject.CreateInstance<Symbol>();
        // Use SerializedObject to set private fields (or expose a test-init method).
        // Since Symbol only exposes properties, we use reflection for white-box testing.
        typeof(Symbol).GetField("symbolName",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(s, name);
        typeof(Symbol).GetField("multiplier",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(s, multiplier);
        typeof(Symbol).GetField("isWild",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(s, isWild);
        typeof(Symbol).GetField("rarity",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(s, rarity);
        return s;
    }

    // ──────────────────────────────────────────────────────────────
    //  Win Scenarios
    // ──────────────────────────────────────────────────────────────

    [Test]
    [Description("Three identical non-wild symbols on the payline must produce a win.")]
    public void ThreeMatchingSymbols_ReturnsWin()
    {
        Symbol cherry = MakeSymbol("Cherry", multiplier: 2);
        Symbol[] payline = { cherry, cherry, cherry };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 10);

        Assert.IsTrue(result.IsWin,          "Expected IsWin = true for 3-of-a-kind.");
        Assert.AreEqual(20, result.Payout,   "Payout should be bet(10) × multiplier(2) = 20.");
        Assert.AreEqual(2,  result.WinMultiplier);
        Assert.IsFalse(result.IsJackpot);

        Object.DestroyImmediate(cherry);
    }

    [Test]
    [Description("Two matching symbols and one wild must be treated as 3-of-a-kind.")]
    public void TwoMatchingPlusOneWild_ReturnsWin()
    {
        Symbol bell = MakeSymbol("Bell", multiplier: 5);
        Symbol wild = MakeSymbol("Wild", multiplier: 20, isWild: true);
        Symbol[] payline = { bell, wild, bell };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 25);

        Assert.IsTrue(result.IsWin,           "Wild should substitute for third symbol.");
        Assert.AreEqual(125, result.Payout,   "Payout = bet(25) × Bell multiplier(5) = 125.");
        Assert.AreEqual(1,   result.WildCount);

        Object.DestroyImmediate(bell);
        Object.DestroyImmediate(wild);
    }

    [Test]
    [Description("One matching symbol and two wilds must be treated as 3-of-a-kind.")]
    public void OneMatchingPlusTwoWilds_ReturnsWin()
    {
        Symbol diamond = MakeSymbol("Diamond", multiplier: 10);
        Symbol wild    = MakeSymbol("Wild", multiplier: 20, isWild: true);
        Symbol[] payline = { wild, diamond, wild };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 50);

        Assert.IsTrue(result.IsWin);
        Assert.AreEqual(500, result.Payout,   "Payout = bet(50) × Diamond(10) = 500.");
        Assert.AreEqual(2,   result.WildCount);
        // Two wilds also triggers free spins
        Assert.IsTrue(result.AwardsFreeSpins, "2 wilds should award free spins.");
        Assert.IsFalse(result.IsJackpot,      "Jackpot requires all 3 wilds.");

        Object.DestroyImmediate(diamond);
        Object.DestroyImmediate(wild);
    }

    // ──────────────────────────────────────────────────────────────
    //  Jackpot
    // ──────────────────────────────────────────────────────────────

    [Test]
    [Description("Three wilds on the payline must trigger jackpot and free spins.")]
    public void ThreeWilds_ReturnsJackpot()
    {
        Symbol wild = MakeSymbol("Wild", multiplier: 20, isWild: true);
        Symbol[] payline = { wild, wild, wild };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 100);

        Assert.IsTrue(result.IsWin);
        Assert.IsTrue(result.IsJackpot,        "Three wilds must flag IsJackpot.");
        Assert.IsTrue(result.AwardsFreeSpins,  "Jackpot always awards free spins.");
        Assert.AreEqual(3, result.WildCount);
        Assert.AreEqual(2000, result.Payout,   "Payout = bet(100) × Wild multiplier(20) = 2000.");

        Object.DestroyImmediate(wild);
    }

    // ──────────────────────────────────────────────────────────────
    //  Free Spins (non-jackpot)
    // ──────────────────────────────────────────────────────────────

    [Test]
    [Description("Two wilds with one non-wild must award free spins but not trigger jackpot.")]
    public void TwoWildsOneNonWild_AwardsFreeSpinsNotJackpot()
    {
        Symbol lemon = MakeSymbol("Lemon", multiplier: 3);
        Symbol wild  = MakeSymbol("Wild", multiplier: 20, isWild: true);
        Symbol[] payline = { wild, wild, lemon };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 10);

        // With two wilds + lemon: the payline resolves to 3 lemons → win.
        Assert.IsTrue(result.IsWin,           "Two wilds substitute for lemon → 3-of-a-kind.");
        Assert.IsTrue(result.AwardsFreeSpins, "2 wilds should trigger free spins.");
        Assert.IsFalse(result.IsJackpot);
        Assert.AreEqual(2, result.WildCount);

        Object.DestroyImmediate(lemon);
        Object.DestroyImmediate(wild);
    }

    // ──────────────────────────────────────────────────────────────
    //  Loss Scenarios
    // ──────────────────────────────────────────────────────────────

    [Test]
    [Description("Two different non-wild symbols must result in no win.")]
    public void TwoDifferentNonWilds_ReturnsNoWin()
    {
        Symbol cherry = MakeSymbol("Cherry", multiplier: 2);
        Symbol lemon  = MakeSymbol("Lemon",  multiplier: 3);
        Symbol[] payline = { cherry, cherry, lemon };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 10);

        Assert.IsFalse(result.IsWin,    "Mixed non-wild symbols must not win.");
        Assert.AreEqual(0, result.Payout);
        Assert.IsFalse(result.IsJackpot);

        Object.DestroyImmediate(cherry);
        Object.DestroyImmediate(lemon);
    }

    [Test]
    [Description("Three completely different non-wild symbols must not win.")]
    public void ThreeDifferentSymbols_ReturnsNoWin()
    {
        Symbol cherry  = MakeSymbol("Cherry",  multiplier: 2);
        Symbol lemon   = MakeSymbol("Lemon",   multiplier: 3);
        Symbol bell    = MakeSymbol("Bell",    multiplier: 5);
        Symbol[] payline = { cherry, lemon, bell };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 50);

        Assert.IsFalse(result.IsWin);
        Assert.AreEqual(0, result.Payout);

        Object.DestroyImmediate(cherry);
        Object.DestroyImmediate(lemon);
        Object.DestroyImmediate(bell);
    }

    // ──────────────────────────────────────────────────────────────
    //  Edge Cases
    // ──────────────────────────────────────────────────────────────

    [Test]
    [Description("A bet of zero should produce zero payout regardless of win condition.")]
    public void ZeroBet_WinningLine_ProducesZeroPayout()
    {
        Symbol seven = MakeSymbol("Seven", multiplier: 15);
        Symbol[] payline = { seven, seven, seven };

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(payline, bet: 0);

        Assert.IsTrue(result.IsWin,         "Line is still a win.");
        Assert.AreEqual(0, result.Payout,   "Zero bet must produce zero payout.");

        Object.DestroyImmediate(seven);
    }

    [Test]
    [Description("Passing null in the symbol array must not throw; it should return a default (no-win) result.")]
    public void NullSymbolInArray_DoesNotThrow()
    {
        // PaylineEvaluator should handle null entries gracefully.
        Symbol cherry = MakeSymbol("Cherry", multiplier: 2);
        Symbol[] payline = { cherry, null, cherry };

        // Expect no exception; the null is treated as a non-matching symbol.
        PaylineEvaluator.SpinResult result = default;
        Assert.DoesNotThrow(() => result = PaylineEvaluator.Evaluate(payline, bet: 10));
        // A null entry breaks the 3-of-a-kind so it must not be a win.
        Assert.IsFalse(result.IsWin);

        Object.DestroyImmediate(cherry);
    }
}
