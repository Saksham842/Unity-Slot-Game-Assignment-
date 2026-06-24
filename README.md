# 🎰 CyberSlots — Neon Cyberpunk Slot Machine

<p align="center">
  <img src="docs/banner.png" alt="CyberSlots Banner" width="800"/>
</p>

<p align="center">
  <img alt="Unity Version" src="https://img.shields.io/badge/Unity-2022.3%2B-black?logo=unity&logoColor=white"/>
  <img alt="Language" src="https://img.shields.io/badge/C%23-12-purple?logo=csharp"/>
  <img alt="Build" src="https://img.shields.io/badge/WebGL-Build%20Included-brightgreen?logo=google-chrome"/>
  <img alt="License" src="https://img.shields.io/badge/license-MIT-blue"/>
</p>

---

## 📖 Game Overview

**CyberSlots** is a 3-reel, single-payline slot machine set in a neon-drenched cyberpunk world.
The player spins three reels and wins when all three payline symbols match.
Wild symbols substitute for any other symbol, a jackpot fires when all three are Wild,
and landing two Wilds awards free spins — giving every session a dynamic risk/reward curve.

| Feature | Details |
|---|---|
| **Grid** | 3 × 3 display · single centre payline |
| **Symbols** | 🍒 Cherry ×2 · 🍋 Lemon ×3 · 🔔 Bell ×5 · 💎 Diamond ×10 · 7️⃣ Seven ×15 · ⭐ Wild (substitutes all) |
| **Economy** | Start 1 000 🪙 · Bets: 10 / 25 / 50 / 100 |
| **Bonus** | 3 Wilds → **JACKPOT** 🎉 · 2 Wilds → **5 Free Spins** |
| **Auto-Spin** | Queue 10 / 25 / 50 automatic spins with a live Stop button |
| **Win History** | Scrollable panel — last 10 results |
| **Paytable** | Full animated overlay with all symbol payouts |
| **Feedback** | Camera shake · coin particle bursts · neon payline sweep |

---

## ▶️ How to Run the WebGL Build

### Option A — Play directly in browser (recommended)

1. Clone or download this repository.
2. Open the folder **`Build/WebGL/`** in your file explorer.
3. You need a local web server to serve WebGL builds (browsers block `file://` cross-origin requests).

   **Quickest method (Python):**
   ```bash
   cd Build/WebGL
   python -m http.server 8080
   ```
   Then open **http://localhost:8080** in Chrome or Firefox.

   **Alternative — VS Code Live Server:**
   Install the *Live Server* extension → right-click `index.html` → **Open with Live Server**.

### Option B — Open in Unity Editor

1. Install **Unity 2022.3 LTS** (URP template).
2. Open Unity Hub → **Add project from disk** → select the repo root.
3. Open `Assets/Scenes/SlotMachine.unity`.
4. Press **▶ Play**.

> **Note**: TextMeshPro and the Universal Render Pipeline are already configured in `ProjectSettings/`.
> No additional packages need to be installed.

---

## 🎮 How to Play

| Action | Control |
|---|---|
| Spin | Click the large **SPIN** button |
| Adjust bet | **◀ / ▶** arrows beside the BET display |
| Auto-spin | Click **×10**, **×25**, or **×50** to queue automatic spins |
| Stop auto-spin | Click the **STOP** button that appears during auto-spin |
| View paytable | Click the **PAYTABLE** button (top-right) |
| Win history | Always visible in the side panel |

---

## ⭐ Bonus Features

These features go beyond the core "match-3" requirement and were added to demonstrate
creativity and real-world slot-game depth:

| Bonus | Description |
|---|---|
| **JACKPOT mode** | Triggered by 3 Wilds: massive camera shake, full-screen particle explosion, and jackpot audio |
| **Free Spins** | 2 Wilds award 5 free spins — no coin deduction during free play |
| **Auto-Spin system** | Queues 10/25/50 spins; auto-stops gracefully if the balance runs out |
| **Wild card substitution** | 1 or 2 Wilds fill in any payline gap, rewarding near-misses |
| **Win streak counter** | Tracks consecutive wins with a 🔥 pulse animation |
| **Win history panel** | Scrollable log of the last 10 spins with symbol name and payout |
| **Animated paytable** | Full overlay listing every symbol and its multiplier |
| **Camera shake** | Scales with win size — subtle for small wins, violent for jackpots |
| **Pooled coin particles** | 40 pre-instantiated UI coins burst from the balance display on wins |
| **Payline sweep VFX** | A neon bar sweeps across the winning row, tinted to the winning symbol's glow colour |
| **Insufficient-funds toast** | Red fade-in/out message when the player cannot afford the current bet |
| **Spin button idle cycle** | The SPIN button pulses cyan → pink → cyan when ready, giving the UI life |
| **Balance count-up animation** | Coins "tick up" with audio as the balance rises after a win |

---

## 🧠 Thought Process & Approach

### Architecture decisions

**ScriptableObject per symbol** — Each of the six symbols (Cherry, Lemon, Bell, Diamond, Seven, Wild)
is a `Symbol` ScriptableObject. This keeps data out of code: artists can adjust multipliers,
rarity weights, and glow colours directly in the Inspector without touching a single script.

**GameConstants.cs — zero magic numbers** — Every tunable value (spin timing, economy figures,
shake magnitudes, pool sizes) lives in one static class. Reviewers can audit balance
or tweak feel parameters in a single file.

**Singleton + C# Events for loose coupling** — `SlotMachine`, `UIManager`, `AudioManager`,
`ParticleManager`, and `CameraShake` each expose a static `Instance`. Communication between
systems uses `System.Action` events (`OnSpinComplete`, `OnWin`, `OnJackpot`, `OnFreeSpinsAwarded`)
so no system holds a direct reference to another — this is the same pattern used in large
production slot codebases.

**Object pooling for particles and audio** — Instantiating 40 coin GameObjects or 8 AudioSources
per win would cause GC spikes. Both managers pre-warm their pools at `Awake()` and recycle
entries round-robin, keeping frame times flat during win feedback.

**Weighted reel strip** — The `Reel` class builds a `Symbol[]` array at start-up whose length
equals the total of all rarity weights. Picking a random index gives statistically correct,
O(1) symbol selection without any floating-point probability tables.

**Pure-logic evaluator** — `PaylineEvaluator` is a static class with no `MonoBehaviour`
dependency. It can be exercised by Unity Test Framework (Edit Mode) without launching a scene,
enabling fast CI-style regression testing.

### Spin animation pipeline

```
StartSpin()
  Phase 1 — Acceleration  (EaseInQuad, 0.35 s)
  Phase 2 — Fast spin     (constant speed until RequestStop() is called + min duration)
  Phase 3 — Deceleration  (EaseOutQuad, 0.55 s)
  ApplyFinalSymbols()     ← outcome is written here, never before
  Phase 4 — Bounce settle (small overshoot + snap-back for mechanical "clunk")
OnReelStopped event → SlotMachine evaluates when all 3 reels confirm stopped
```

Reels are staggered by 0.4 s (`REEL_STOP_STAGGER`) so they land left → centre → right,
which is the standard visual cadence of real cabinet machines.

---

## 🗂 Project Structure

```
CyberSlots/
├── Assets/
│   ├── Scripts/
│   │   ├── GameConstants.cs        ← all tunable constants (zero magic numbers)
│   │   ├── Symbol.cs               ← ScriptableObject per symbol
│   │   ├── PaylineEvaluator.cs     ← pure-logic win checker (unit-testable)
│   │   ├── Reel.cs                 ← per-reel animation + logic
│   │   ├── SlotMachine.cs          ← central GameManager / economy
│   │   ├── UIManager.cs            ← all UI animations & displays
│   │   ├── AudioManager.cs         ← pooled audio playback
│   │   ├── ParticleManager.cs      ← coin pool + win explosions
│   │   └── CameraShake.cs          ← coroutine-based camera shake
│   ├── Tests/
│   │   └── PaylineEvaluatorTests.cs ← Edit-Mode unit tests
│   ├── ScriptableObjects/          ← Symbol .asset files (Cherry, Lemon, …, Wild)
│   ├── Sprites/
│   │   ├── Symbols/                ← normal + blurred versions of each symbol
│   │   ├── UI/                     ← button glows, frame panels, payline bar
│   │   └── Particles/              ← coin particle sprite sheet
│   ├── Prefabs/                    ← CoinParticle, WinHistoryEntry, ReelCell prefabs
│   ├── Animations/                 ← any Unity Animator clips (idle glows, etc.)
│   ├── UI/                         ← UI-specific art and layout assets
│   ├── Sounds/                     ← spin_loop, reel_stop, win, jackpot, etc.
│   └── Scenes/
│       └── SlotMachine.unity       ← main scene
├── Build/
│   └── WebGL/                      ← playable browser build
├── Packages/
│   └── manifest.json
├── ProjectSettings/
├── docs/
│   └── banner.png
├── .gitignore
└── README.md
```

---

## 🛠 Prerequisites

| Tool | Minimum Version |
|---|---|
| Unity Editor | 2022.3 LTS (URP template) |
| TextMeshPro | bundled with Unity |
| Universal Render Pipeline | 14.x |
| Post Processing (Bloom) | via URP Global Volume |

---

## 🔌 Scene Wiring Checklist

After opening the scene, confirm every `[SerializeField]` is filled in the Inspector:

### SlotMachine.cs
- `reels[0–2]` → Reel_Left / Reel_Center / Reel_Right
- `spinButton`, `betDownButton`, `betUpButton`
- `autoSpin10/25/50Button`
- `paytableButton`, `paytableCloseButton`

### UIManager.cs
- All TMP labels: `balanceText`, `betText`, `winText`, `freeSpinsText`, `winStreakText`, `autoSpinCountText`
- `insufficientFundsText` → small TMP label, default hidden
- `stopAutoSpinButton` → "STOP" button, default hidden
- `winTextContainer` → RectTransform wrapping win text
- `paylineHighlightImage` → thin horizontal neon bar
- `paytablePanel`, `winHistoryContent`, `winHistoryEntryPrefab`
- `paytableSymbols[0–5]`, `paytableSymbolImages[0–5]`, `paytableMultiplierTexts[0–5]`
- `spinButtonIdleGradient` → cyan → pink → cyan

### AudioManager.cs
- All `AudioClip` slots + `spinLoopSource` (dedicated AudioSource)

### ParticleManager.cs
- `coinParticlePrefab`, `coinSpawnParent`, `coinOrigin`
- `jackpotExplosionPS`, `winBurstPS`, `ambientSystems[0–1]`

---

## 💡 URP Bloom Setup (neon glow)

1. **Window → Rendering → Universal Render Pipeline Asset** → enable Post Processing.
2. Add a **Global Volume** to the scene → **Add Override → Bloom**:
   - Threshold: `0.8` · Intensity: `3.5` · Scatter: `0.7`
3. On any UI Image you want to glow: set its colour's **HDR** value above 1.0.

---

## 📐 GameConstants Quick Reference

```
STARTING_COINS          = 1 000
BET_OPTIONS             = { 10, 25, 50, 100 }
SPIN_ACCEL_DURATION     = 0.35 s
SPIN_FAST_DURATION      = 1.20 s
SPIN_DECEL_DURATION     = 0.55 s
REEL_STOP_STAGGER       = 0.40 s   (left → centre → right)
SNAP_OVERSHOOT          = 18 UI units
WILDS_FOR_FREE_SPINS    = 2
FREE_SPIN_COUNT         = 5
WILDS_FOR_JACKPOT       = 3
BIG_WIN_MULTIPLIER_THRESHOLD = 5
COIN_POOL_SIZE          = 40
WIN_HISTORY_MAX         = 10
AUDIO_POOL_SIZE         = 8
```

---

## 🧪 Running Unit Tests

```
Window → General → Test Runner → Edit Mode → Run All
```

`PaylineEvaluatorTests.cs` covers:
- ✅ 3-of-a-kind win with correct payout
- ✅ Wild substitution (1 wild, 2 wilds)
- ✅ Jackpot (3 wilds) — payout, flags, free spins
- ✅ Free-spin trigger (2 wilds, non-jackpot)
- ✅ No-win scenarios (mixed symbols)
- ✅ Zero-bet edge case
- ✅ Null symbol graceful handling

---

## 🗺 Roadmap

- [ ] Progressive jackpot accumulator
- [ ] Mobile touch + haptics
- [ ] Firebase leaderboard
- [ ] Diagonal paylines
- [ ] Animated symbol intro on big wins (Spine 2D)

---

## 📄 License

MIT © 2026 — free to use, remix, and ship.
