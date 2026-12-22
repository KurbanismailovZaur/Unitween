# Unitween

Runtime animation for Unity 6 built on [UniTask](https://github.com/Cysharp/UniTask). Animate values, follow moving targets and compose timelines with one clock per active PlayerLoop phase. Author and preview clips with the optional Unity Timeline integration.

## Documentation

[Unitween in Notion](https://app.notion.com/p/mashabela/Unitween-43eb35befbee80759404cb2b042d162d) · [Version 1.0.0](https://app.notion.com/p/1-0-0-43eb35befbee8101a22ad4933ede1940)

| Language | Notion workspace | Public guide |
| --- | --- | --- |
| English | [Unitween (English)](https://app.notion.com/p/Unitween-English-43eb35befbee810193cbf95a0b68daf5) | [Read in English](https://github.com/KurbanismailovZaur/Unitween/blob/v1.0.0/Documentation~/Guide.en.md) |
| Русский | [Unitween (Русский)](https://app.notion.com/p/Unitween-43eb35befbee81c588a0d0a4e08b874c) | [Читать на русском](https://github.com/KurbanismailovZaur/Unitween/blob/v1.0.0/Documentation~/Guide.ru.md) |

## Installation

From the project root, use the [OpenUPM CLI](https://openupm.com/packages/com.codomaster.unitween/).

```sh
openupm add com.cysharp.unitask@2.5.11 com.codomaster.unitween@1.0.0
```

Alternatively, add the scopes `com.cysharp.unitask` and `com.codomaster.unitween` to the scoped registry `https://package.openupm.com` and install `com.codomaster.unitween` by name. For Git installation, resolve UniTask first, then install `https://github.com/KurbanismailovZaur/Unitween.git#v1.0.0`.

Reference `Unitween` and `UniTask` in your assembly definition. With uGUI installed, reference `Unitween.UI` for Graphic, Image, Slider and ScrollRect extensions.

## First animation

Attach this script to a Cube. Two prebuilt movements pick up their starting values at the beginning of each leg.

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unitween;

public sealed class TwoMoves : MonoBehaviour
{
    private void Start() => MoveAsync().Forget();

    private async UniTask MoveAsync()
    {
        await Tween.Sequence()
            .Append(transform.MoveXTo(1f, 0.3f).SetEase(Ease.Linear))
            .Append(transform.MoveXTo(2f, 0.3f).SetEase(Ease.Linear))
            .Join(transform.ScaleTo(1.2f, 0.3f).SetEase(Ease.OutBack))
            .WaitAsync(destroyCancellationToken);
    }
}
```

The sequence starts automatically. `Complete(true)` applies the endpoint and fires remaining markers. `Kill()` cancels a pending `WaitAsync()`. Use `WaitForStopAsync()` to continue on either completion or an external kill. A reusable tween needs `SetAutoKill(false)` and an explicit `Kill()` when its owner is finished.

Import **Quick Start** in Package Manager for a moving target example. Use the main thread for playback control. Sources for waits are pooled, so await each returned UniTask once.

## Timeline and Unity Sequences

Install `com.unity.timeline` 1.8 or newer. Add a **Unitween Track**, bind a Transform, and add a **Unitween Clip**. Choose the channel, set endpoints and ease in the Inspector, then drag the playhead. The track evaluates local clip time in both directions. It can also be added to a Unity Sequences shot.

Tested with Timeline 6.7.0 on Unity 6000.7.0f1 and with Sequences 2.1.3 plus Timeline 1.8.10 on Unity 6000.0.71f1. Use Timeline alone on 6000.7 because Sequences 2.1.3 references removed editor APIs.

![Timeline and runtime animation at three points in time](https://raw.githubusercontent.com/KurbanismailovZaur/Unitween/v1.0.0/Documentation~/Images/Preview.png)

The top row shows an anchored position clip. The bottom row uses the same timing in code with a joined rotation and color tween. Each column shows a Unity frame at 0.125, 0.5 or 0.875 seconds.

## Measured performance

[Workloads and reproduction steps](https://github.com/KurbanismailovZaur/Unitween/tree/v1.0.0/Benchmarks~) · [All tables and CSVs](https://github.com/KurbanismailovZaur/Unitween/tree/v1.0.0/Benchmarks~/Results)

Unity 6000.7.0f1, Windows x64 Mono player, Threadripper 3990X. The main profile uses DOTween 1.3.045 with Safe Mode enabled and recycling disabled. Each row is the median of 75 samples across three player runs.

| Operation | Unitween 1.0.0 | DOTween 1.3.045 |
| --- | ---: | ---: |
| Update 2,048 Transform positions | 0.1597 ms | 0.1963 ms |
| Update 2,048 CanvasGroup fades | 0.1426 ms | 0.1888 ms |
| Update 256 chains of 8 values | 0.0212 ms | 0.0437 ms |
| Update 256 parallel groups of 8 values | 0.0583 ms | 0.1594 ms |
| Cancel 2,048 waits via a shared token | 0.4971 ms | 0.7991 ms |

Steady update times were **1.20–3.58× faster** across eleven workloads in this profile. Both engines recorded zero main-thread GC.Alloc events during warmed steady updates. Token registration, cancellation wrappers and capturing lambdas can allocate.

With recycling enabled, DOTween created cached numeric tweens, sequences and simple awaited tweens faster. Unitween had a lower median total for creation, first tick, 64 updates and completion in all 33 workload/profile combinations. Check your own device for mobile performance.

## Tests

Add `com.codomaster.unitween` to the project's `testables` in `Packages/manifest.json`. Run the `Unitween.Tests` filter in Play Mode and, with Timeline installed, in Edit Mode. The tests own the global Unitween clocks. Run them in a dedicated test project.

## License

[MIT](https://github.com/KurbanismailovZaur/Unitween/blob/v1.0.0/LICENSE.md) · Zaur Kurbanismailov (Codomaster)
