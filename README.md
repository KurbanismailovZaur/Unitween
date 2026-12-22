# Unitween

Runtime animation for Unity 6 built on [UniTask](https://github.com/Cysharp/UniTask). Animate values and Unity components, follow moving targets, and nest sequences. Add clips to Timeline for visual authoring.

**Create, configure, then call `Play()`.** A new tween stays idle. A sequence owns its children, so play only the outer sequence.

![Jump, shake and glitch in the Unity Game view](https://raw.githubusercontent.com/KurbanismailovZaur/Unitween/v2.0.0/Documentation~/Images/Effects.gif)

## Documentation

[Unitween in Notion](https://app.notion.com/p/mashabela/Unitween-43eb35befbee80759404cb2b042d162d) · [Version 2.0.0](https://app.notion.com/p/2-0-0-43eb35befbee81a6affce93255fe80e9)

| Notion | Extension methods | Performance | Public guide |
| --- | --- | --- | --- |
| [English](https://app.notion.com/p/Unitween-English-43eb35befbee81f8a193c72e83d1cc0f) | [API reference](https://app.notion.com/p/7-1-All-extension-methods-43eb35befbee8147819adecfa6d9df4b) | [Unitween vs DOTween](https://app.notion.com/p/6-1-Unitween-vs-DOTween-performance-43eb35befbee81938031dfc1ba5bf925) | [Read in English](https://github.com/KurbanismailovZaur/Unitween/blob/v2.0.0/Documentation~/Guide.en.md) |
| [Русский](https://app.notion.com/p/Unitween-43eb35befbee81d1bc15ffc1683d67ba) | [Справочник API](https://app.notion.com/p/7-1-43eb35befbee817cb170f8399cddc1f6) | [Сравнение с DOTween](https://app.notion.com/p/6-1-Unitween-DOTween-43eb35befbee8188bcc4dd5db08007a2) | [Читать на русском](https://github.com/KurbanismailovZaur/Unitween/blob/v2.0.0/Documentation~/Guide.ru.md) |

## Installation

From your project root with the [OpenUPM CLI](https://openupm.com/packages/com.codomaster.unitween/), run

```sh
openupm add com.cysharp.unitask@2.5.11 com.codomaster.unitween@2.0.0
```

In Unity Package Manager, add the scopes `com.cysharp.unitask` and `com.codomaster.unitween` to the scoped registry `https://package.openupm.com` and install `com.codomaster.unitween` by name. For Git installation, resolve UniTask first, then install `https://github.com/KurbanismailovZaur/Unitween.git#v2.0.0`.

Reference `Unitween` and `UniTask` in your assembly definition. With uGUI installed, reference `Unitween.UI` for Graphic, Image, Slider and ScrollRect extensions.

## First animation

Attach this script to a Cube at the origin. The first movement ends at X = 1. The second reads its starting position then, moves to X = 2 and changes the scale at the same time.

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unitween;

public sealed class TwoMoves : MonoBehaviour
{
    private void Start() => MoveAsync().Forget();

    private async UniTask MoveAsync()
    {
        var route = Tween.Sequence()
            .Append(transform.DoPositionX(1f, 0.3f).SetEase(Ease.Linear))
            .Append(transform.DoPositionX(2f, 0.3f).SetEase(Ease.Linear))
            .Join(transform.DoLocalScale(1.2f, 0.3f).SetEase(Ease.OutBack));

        route.Play();
        await route.WaitAsync(destroyCancellationToken);
    }
}
```

## Moving from 1.0

- Property extensions begin with `Do`. Use `DoPosition`, `DoLocalPosition`, `DoEulerAngles`, `DoLocalScale`, `DoColor` and `DoAlpha`. Pass a quaternion to `DoRotation` or `DoLocalRotation` for shortest-arc rotation.
- `DoJump`, `DoShake`, `DoGlitch` and four punch effects return a `Sequence`. Add children before playback. Start each independent tween, delay or sequence with `Play()`.
- `WaitAsync()` and `WaitForStopAsync()` observe playback. Replace `PlayAsync(token)` with `Play().WaitAsync(token)`. For a backwards start, subscribe before `Play()` to observe synchronous errors.
- `From` defers its first write unless you pass `applyImmediately: true`. `Restart()` resets and pauses. Use `Restart().Play()` to repeat and `curve.Create(duration, setter).Play()` to animate a curve.
- `Kill()` cancels a pending `WaitAsync()`. Use `WaitForStopAsync()` to continue on completion or an external kill. A reusable tween needs `SetAutoKill(false)` and an explicit `Kill()` when its owner is finished. Dispose of an unplayed tween through its handle.

Import **Quick Start** in Package Manager for a moving target example. Use the main thread for playback control. Sources for waits are pooled, so await each returned UniTask once.

## Timeline and Unity Sequences

Install `com.unity.timeline` 1.8 or newer. Add a **Unitween Track**, bind a Transform, and add a **Unitween Clip**. Set the channel, endpoints and easing in the Inspector, then drag the playhead. The track evaluates local clip time in both directions. It can also be added to a Unity Sequences shot.

![Position and scale clips in Unity Timeline](https://raw.githubusercontent.com/KurbanismailovZaur/Unitween/v2.0.0/Documentation~/Images/TimelineWindow.png)

Tested with Timeline 6.7.0 on Unity 6000.7.0f1 and with Sequences 2.1.3 plus Timeline 1.8.10 on Unity 6000.0.71f1. Use Timeline alone on 6000.7 because Sequences 2.1.3 references removed editor APIs.

## Measured performance

[Workloads and reproduction steps](https://github.com/KurbanismailovZaur/Unitween/tree/v2.0.0/Benchmarks~) · [All tables and CSVs](https://github.com/KurbanismailovZaur/Unitween/tree/v2.0.0/Benchmarks~/Results)

Unity 6000.7.0f1, Windows x64 Mono player, Threadripper 3990X. The main profile uses DOTween Safe Mode with recycling disabled. Each row is the median of 75 samples across three player runs.

| Operation | Unitween 2.0.0 | DOTween 1.3.045 |
| --- | ---: | ---: |
| Create and start 2,048 Transform movements | 0.2780 ms | 1.5415 ms |
| Update 2,048 Transform positions | 0.1611 ms | 0.1947 ms |
| Update 2,048 CanvasGroup fades | 0.1445 ms | 0.1908 ms |
| Update 256 chains of 8 values | 0.0213 ms | 0.0438 ms |
| Update 256 parallel groups of 8 values | 0.0586 ms | 0.1599 ms |
| Cancel 2,048 waits via a shared token | 0.4900 ms | 0.7706 ms |

The ratio of DOTween to Unitween steady update times ranged from **1.18× to 3.57×** across eleven workloads in this profile. The cancellation interval includes all continuations and reading the task results. Both engines recorded zero main-thread GC.Alloc events during warmed steady updates. Token registration, cancellation wrappers and capturing lambdas can allocate.

With recycling enabled, DOTween created cached numeric tweens, sequential chains and simple awaited tweens faster. Unitween had a lower median total for creation including `Play()`, first tick, 64 updates and completion in all 33 workload and profile combinations. Re-run the benchmarks on your target devices for mobile estimates.

## Tests

Add `com.codomaster.unitween` to the project's `testables` in `Packages/manifest.json`. Run the `Unitween.Tests` filter in Play Mode and, with Timeline installed, in Edit Mode. The tests own the global Unitween clocks. Run them in a dedicated test project.

## License

[MIT](https://github.com/KurbanismailovZaur/Unitween/blob/v2.0.0/LICENSE.md) · Zaur Kurbanismailov (Codomaster)
