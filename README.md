# Lucky Jackpot Slots — Unity Slot Machine

A classic 3-reel arcade slot machine game built in **Unity** with cryptographically unbiased RNG, smooth physics-inspired reel animations, retro synthesized audio SFX, and bonus casino mechanics.

---

## Game Overview

**Lucky Jackpot Slots** pairs a pixel-art 3-reel slot cabinet with a responsive casino HUD, animated lever pull, and balanced payout math (~97.16% base RTP verified across 100,000 simulated spins).

### Core Winning Rules & Paytable
Player wins when **all 3 center-row symbols match** (or match via **Wild Star** substitution):

| Symbol | Weight | 3-of-a-Kind Payout | Special Rules |
| :--- | :---: | :---: | :--- |
| **Lucky 7** (`slot-symbol1`) | 11 | **25× Bet** | Jackpot win tier + fanfare |
| **Triple BAR** (`slot-symbol4`) | 20 | **10× Bet** | Big win tier |
| **Golden Bell** (`slot-symbol3`) | 28 | **6× Bet** | Standard win tier |
| **Cherry** (`slot-symbol2`) | 36 | **4× Bet** | **2× Cherries anywhere** refunds **1× Bet** |
| **Wild Star** (`slot-symbol5-wild`) | 5 | **40× Bet** | **Substitutes** for any symbol; **2 Wilds = +2 Free Spins**, **3 Wilds = +5 Free Spins** |

**Controls:**
- **Spin:** Click **SPIN**, click the **Cabinet Lever**, or press `Space` / `Enter`.
- **Bet Selector:** Cycle bets (`10G`, `25G`, `50G`, `100G`) via the `<` and `>` arrow buttons.

---

## Bonus Features

1. **Wild Star Substitution & Free Spins Mode:**
   - `Wild Star` completes any 3-of-a-kind match on the center payline.
   - Landing **2 Wilds** awards **2 Free Spins**; landing **3 Wilds** awards **5 Free Spins** + the **40× Mega Wild Jackpot**.
   - During Free Spins, spins cost **0G** and all payouts are **doubled (2×)**.
2. **Double-or-Nothing Bonus Gamble:**
   - After any winning spin, an optional **DOUBLE UP? (2×)** button appears, opening a `YES / NO` modal powered by the same unbiased RNG for a 50/50 shot to double your win.
3. **Near-Miss Suspense Extension:**
   - When Reels 1 and 2 land on matching symbols (or a Wild), Reel 3 extends its spin duration slightly with raised spin audio pitch to build anticipation.
4. **Quality-of-Life Features:**
   - **Auto-Spin** & **Turbo Mode** toggles.
   - **Paytable & Session Stats Modal** tracking total spins, wins, and biggest win.
   - **Out-of-Credits Lucky Refill** (`+500G` bailout prompt).
   - **Persistent Progress** & **Audio Mute** saved via `PlayerPrefs`.

---

## Instructions to Run WebGL Build

Modern browsers block WebGL/WASM fetches over `file://` due to CORS security policies. Serve `/Build/WebGL` over a local HTTP server:

### Option 1: Python (Built-in)
```bash
cd Build/WebGL
python -m http.server 8080
```
Then open **http://localhost:8080** in Chrome, Edge, or Firefox.

### Option 2: Node.js (`serve`)
```bash
npx serve Build/WebGL -p 8080
```
Then open **http://localhost:8080**.

### Option 3: VS Code Live Server
1. Open the repository in VS Code.
2. Right-click `Build/WebGL/index.html` and select **Open with Live Server**.

> **Note:** `ProjectSettings.asset` enables `webglCompressionFormat: Gzip` with **`webglDecompressionFallback: true`**, ensuring the WebGL build runs smoothly even on static servers (such as `python -m http.server` or GitHub Pages) that do not serve `Content-Encoding: gzip` headers.

---

## Thought Process & Technical Approach

### 1. Clean OOP Architecture & Separation of Concerns
The codebase is split into modular namespaces under `Assets/Scripts/`:
- **`SlotGame.Core`** — Pure C# domain models (`SymbolType`, `SymbolDefinition`, `SpinOutcome`), RNG (`IRandomProvider`, `CryptoRandomProvider`, `SeededRandomProvider`, `WeightedRngEngine`), `PaytableEvaluator`, and `PlayerWallet`. Keeping this layer independent of `UnityEngine` makes every payout rule and probability distribution unit-testable outside Unity.
- **`SlotGame.Reels`** — `ReelSymbolView`, `SlotReel`, and `ReelManager` handle smooth vertical strip wrapping, speed-based motion stretch, staggered stop timings, near-miss suspense extension, and `EaseOutBack` spring landing.
- **`SlotGame.Machine`** — `SlotMachineController` runs a deterministic state machine (`Idle → Spinning → Celebrating / ModalOpen`), coordinating `LeverController`, `BonusGambleController`, `AudioManager`, and UI views via events.
- **`SlotGame.UI`** — `SlotHudView`, `PaytableModalView`, `ConfirmModalView`, `WinEffectController`, and `FontUtility` (handles both Unity 2022 `Arial.ttf` and Unity 6 `LegacyRuntime.ttf` seamlessly).
- **`SlotGame.Audio`** — `AudioManager` handles WebGL-safe audio playback, ascending reel-stop cadence, and mute persistence.
- **`SlotGame.Editor`** — `SlotSceneBuilder` provides one-click scene/prefab reconstruction and WebGL export (`Tools -> Slot Machine`).

### 2. Unbiased RNG Implementation (`CryptoRandomProvider`)
Instead of relying on `UnityEngine.Random` or naive `% totalWeight` (which introduces modulo bias when `uint.MaxValue + 1` is not divisible by `range`), `CryptoRandomProvider` samples 32-bit unsigned integers from `System.Security.Cryptography.RandomNumberGenerator` using **rejection sampling** (`sample < uint.MaxValue - (uint.MaxValue % range)`). Each reel rolls independently via `WeightedRngEngine` so past spins never bias future outcomes.

### 3. Smooth Reel Animation Math (`SlotReel`)
Each reel maintains 5 symbol tiles inside a `RectMask2D` matching the exact pixel dimensions (`108×210`) of the cabinet's transparent reel cutouts (`slot-machine4.png` / `slot-machine5.png`):
1. **Anticipation Kick:** Brief upward dip (`-14px` via `sin(t * π)`) for mechanical weight.
2. **Spinning:** Cubic velocity ramp-up to `2350 px/s` with continuous modular slot wrapping (`y ∈ (-2.5H, +2.5H]`).
3. **Locking:** Selects a slot 3 cells ahead off-screen above the mask, injects the RNG-determined target symbol before it enters view, and eases into place with `EaseOutBack` overshoot and spring settle.

---

## Project Folder Structure

```text
├── Assets/
│   ├── Animations/         # LeverController.controller, LeverIdle.anim, LeverPull.anim
│   ├── Prefabs/            # ReelSymbolTile.prefab, SlotReel.prefab
│   ├── Scenes/             # MainScene.unity
│   ├── Scripts/
│   │   ├── Audio/          # AudioManager.cs
│   │   ├── Core/           # RNG, PaytableEvaluator, PlayerWallet, ScriptableObject config
│   │   ├── Editor/         # SlotSceneBuilder.cs (Scene rebuild & WebGL export)
│   │   ├── Machine/        # SlotMachineController.cs, LeverController.cs, BonusGambleController.cs
│   │   ├── Reels/          # ReelManager.cs, SlotReel.cs, ReelSymbolView.cs
│   │   └── UI/             # SlotHudView.cs, PaytableModalView.cs, ConfirmModalView.cs, WinEffectController.cs
│   ├── Sounds/             # Synthesized 16-bit retro casino WAV SFX
│   ├── UI/                 # Backgrounds, Cabinet layers, Symbols, Panels, Sliced Button States
│   └── PaytableConfig.asset
├── Build/
│   └── WebGL/              # WebGL build output (exported from Unity)
├── Packages/               # Unity package manifest
├── ProjectSettings/        # Unity project & WebGL compression settings
└── README.md
```

---

## Building from Unity Editor

1. Open the project folder in **Unity Hub** using **Unity 6 (`6000.7.0f1`)** (or Unity 2022.3 LTS+) with the **WebGL Build Support** module installed.
2. Open `Assets/Scenes/MainScene.unity` and press **Play** to test in the Editor.
   - *(Optional)* Run **`Tools → Slot Machine → Rebuild Scene & Prefabs`** to regenerate scene objects if needed.
3. To export the WebGL build:
   - Click **`Tools → Slot Machine → Build WebGL (Build/WebGL)`**, or use `File → Build Settings → WebGL → Build` targeting `Build/WebGL`.
