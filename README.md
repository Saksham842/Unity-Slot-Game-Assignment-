# CyberSlots — Cyberpunk Slot Machine

A 3-reel, single-payline slot machine game built with Unity. It features smooth spinning animations, random outcomes (RNG), visual feedback (particles, bloom, camera shake), audio, auto-spin functionality, a win history tracker, and unit tests.

## Features

- **Grid Layout**: 3x3 display with a single middle payline.
- **Symbol Multipliers**: Cherry (x2), Lemon (x3), Bell (x5), Diamond (x10), Seven (x15), Wild (substitutes all).
- **Jackpot Mode**: Triggered by landing 3 Wilds on the payline.
- **Free Spins**: Landing 2 Wilds awards 5 free spins.
- **Auto-Spin**: Automatically run 10, 25, or 50 spins. Stops if balance runs out.
- **Win History**: Displays the history of the last 10 spins.
- **Paytable**: Overlay displaying symbol multipliers and rules.
- **Juice & Polish**: Camera shake, coin particles, neon highlights, and audio cues.

## How to Play

1. Adjust your bet using the arrows.
2. Click **SPIN** to spin the reels.
3. Use the **x10**, **x25**, or **x50** buttons to queue auto-spins. Click **STOP** to cancel auto-spin.
4. Open the **PAYTABLE** (top-right) to view symbol details.
5. Review previous spins in the scrollable **Win History** panel.

## Project Structure

- **Assets/Scripts/**: Game logic files (Manager, Reels, UI, Audio, Particles, Constants, Win Evaluator).
- **Assets/Tests/**: EditMode unit tests for logic validation.
- **Assets/ScriptableObjects/**: Configurations for each Symbol.
- **Assets/Sprites/**: Sprite sheets and textures (symbols, UI elements, particles).
- **Assets/Prefabs/**: Reusable UI elements, reel cells, and coin particles.
- **Assets/Scenes/**: Main scene (`SlotMachine.unity`).

## Setup and Scene Wiring

If setting up the scene from scratch, ensure the following components are wired in the Inspector:

### SlotMachine.cs
- `reels`: Assign the 3 Reel components.
- `spinButton`, `betDownButton`, `betUpButton`, `autoSpinButton`, `stopAutoSpinButton`, `paytableButton`, `paytableCloseButton`.

### UIManager.cs
- Text components: `balanceText`, `betText`, `winText`, `freeSpinsText`, `winStreakText`, `autoSpinCountText`, `insufficientFundsText`.
- `winTextContainer` (RectTransform).
- `paylineHighlightImage` (Image).
- Panels: `paytablePanel`, `winHistoryContent`, `winHistoryEntryPrefab`.
- Paytable Symbol mapping arrays.

### AudioManager.cs
- Assign SFX clips and the `spinLoopSource` AudioSource.

### ParticleManager.cs
- `coinParticlePrefab`, `coinSpawnParent`, `coinOrigin` (Transform).
- Particle systems: `jackpotExplosionPS`, `winBurstPS`, `ambientSystems`.

### CameraShake.cs
- Attach to the Main Camera.

## How to Run Unit Tests

To run the logic tests:
1. Open **Window > General > Test Runner**.
2. Select the **EditMode** tab.
3. Click **Run All**.

The tests cover the payline evaluation logic, wild substitution, jackpot, free spins, zero-bet handling, and empty/null symbols.

## WebGL Build

The game is optimized for WebGL. To build:
1. Go to **File > Build Settings**.
2. Select **WebGL** and click **Switch Platform**.
3. Click **Build** and choose `Build/WebGL` as the output directory.

To run the WebGL build locally, use a local server:
```bash
cd Build/WebGL
python -m http.server 8080
```
Then navigate to `http://localhost:8080` in your browser.
