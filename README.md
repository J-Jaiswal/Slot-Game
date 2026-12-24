# 2D Slot Machine (Unity)

A small 2D slot machine made in Unity 6000.3.6f1, using C#, TextMeshPro and the new Input System.

**You can play it directly here :** https://jjvinco.itch.io/slot-game

## My approach

I kept the game logic separate from the Unity code, so the RNG, payouts and wallet are easy to read and check on their own. Each result is picked before the reels move, which means the animation can't affect the outcome. Symbols and payouts live in ScriptableObjects, so I can balance the game without touching code.
## How to play

You start with 1000 credits. Choose a bet (10, 50 or 100) from the menu on the right, and the lever gets pulled and the reels spin. You can also press Space to repeat your last bet (it's 10 if you haven't picked one yet).

Only the middle row counts. Get 3 matching symbols there and you win your bet times that symbol's multiplier.


## Symbols and payouts

| Symbol | Weight | Payout |
|---|---|---|
| Cherry | 6 | x10 |
| Bell | 5 | x15 |
| Bar | 3 | x40 |
| 7 | 2 | x150 (Jackpot) |

If you want to tweak the weights, multipliers, starting credits or bet options, they're all in the `PaytableData` and `SymbolData` ScriptableObjects under `Assets/Scripts/Data/SO/`.

## How it works

The bet is taken from your credits first. Then `OutcomeGenerator` does a weighted random pick for each reel separately. The result is decided before anything moves on screen, so the animation is only there to show it.

Each `Reel` runs a coroutine that scrolls its UI images down inside a `RectMask2D`. It winds up a little, spins, slows down, does a small bounce and snaps into place. The reels stop one by one from left to right.

After that, `PayoutEvaluator` checks whether the three middle symbols match. If they do, you get paid, and the UI and audio are updated through C# events.

## Project layout

Everything is in `Assets/Scripts/`:

- `Core/`: plain C# game logic with no Unity types (`IRandomProvider`, `SystemRandomProvider`, `OutcomeGenerator`, `PayoutEvaluator`, `Wallet`)
- `Data/`: the `SymbolData` and `PaytableData` ScriptableObject classes, with the assets in `Data/SO/`
- `Animation/`: `Reel` and `SlotMachine`, which moves between Idle, Spinning, Evaluating and Presenting
- `UI/`: `SlotUI`, `WinPresenter` (counts up your winnings) and `LeverAnimator` (flips the lever up and down)
- `Audio/`: `AudioManager` for the button click, spin loop, win and big win sounds. If a clip is missing, it's just skipped.

## Bonus features

- A lever that moves when you spin
- A 7 jackpot paying x150 and have jackpot sound effect.
- Sound effects for clicks, spins and wins.