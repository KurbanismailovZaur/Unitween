# Unitween (English)

Start with installation and your first animation. The examples use Unity 6, UniTask 2.5.11 and the `Unitween` namespace. Each numbered page builds on the previous one.

[Notion](https://app.notion.com/p/Unitween-English-43eb35befbee810193cbf95a0b68daf5) · [README](../README.md)

## Theory and installation

### Why Unitween?

A coin flies to the wallet. The wallet moves as its counter grows. The player can close the screen at any moment. A complete animation needs a value, a clock and a rule for stopping.

`Tween` represents one running animation. You choose a value to change and its duration. `Sequence` puts several tweens on the same clock. `UniTask` lets the calling code resume after playback or handle cancellation.

```csharp
Tween flight = Tween.Follow(
    () => coin.position,
    p => coin.position = p,
    () => wallet.position,
    0.4f
).SetEase(Ease.InQuad);

await flight.WaitAsync(cancellationToken);
```

Here `coin` and `wallet` are Transforms in the same world space. Unitween reads the initial position once and the destination every step. Move the wallet during flight and the coin still lands on it. If the screen owns the flight, pass its lifetime token.

For a reusable cinematic, add a Unitween track to Unity Timeline. A clip reads the playhead directly, so you can preview the result without entering Play Mode.

### Installation through OpenUPM

Use Unity 6.0 or later. Unitween depends on UniTask 2.5.11. If UniTask is already embedded or pinned to a Git URL, keep a single compatible installation.

#### Package Manager

1. Open **Edit → Project Settings → Package Manager → Scoped Registries**.
2. Add the registry `OpenUPM` with URL `https://package.openupm.com` or edit its existing entry.
3. Add both scopes below. Keep all existing scopes.

```text
com.codomaster.unitween
com.cysharp.unitask
```

4. Open **Window → Package Management → Package Manager**, choose **Install package by name** and enter `com.codomaster.unitween` with version `1.0.0`. In Unity 6.0 the window is under **Window → Package Manager**.

#### Command line

If you use the OpenUPM CLI, run this from the project root.

```bash
openupm add com.cysharp.unitask@2.5.11 com.codomaster.unitween@1.0.0
```

#### Assemblies

With assembly definitions, reference `Unitween` and `UniTask`. Add `Unitween.UI` for Graphic, Image, Slider and ScrollRect extensions. Install `com.unity.ugui` for that assembly. The optional `Unitween.Timeline` assembly appears when `com.unity.timeline` 1.8 or newer is installed.

Verify that Package Manager lists Unitween and UniTask, then compile the script on the next page. There is no setup window or required scene component.

### Your first animation

Create a Cube at the origin. Add a script called `FirstMove.cs` and attach it to the Cube.

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unitween;

public sealed class FirstMove : MonoBehaviour
{
    private void Start() => MoveAsync().Forget();

    private async UniTask MoveAsync()
    {
        var move = transform.MoveXTo(3f, 0.6f)
            .SetEase(Ease.OutCubic);

        await move.WaitAsync(destroyCancellationToken);
        Debug.Log("Arrived");
    }
}
```

Press Play. The cube reaches world X = 3 in 0.6 seconds, slowing down towards the end. `Arrived` appears once. Destroy the cube before it lands. The token cancels playback and the log line is skipped.

Creation schedules playback for the next update of the chosen clock. `WaitAsync` observes the animation. It does not start a second copy. Use `Pause()` to build a sequence that must wait for input.

Import **Quick Start** from the Samples section of Unitween in Package Manager to try the moving destination example.

## Values and properties

### 1.1 Choosing a starting value

When does an animation read its endpoints? The answer matters if the previous step changes the same property.

#### Fixed values

```csharp
Tween.Float(0f, 1f, 0.3f, k => panel.alpha = k)
    .SetEase(Ease.Linear);

Tween.Value(100, 250, 0.5f, n => label.text = n.ToString());
```

`Float` and `Value` use the supplied endpoints. The examples assume a CanvasGroup and a text component. Updating text can allocate even when the tween itself allocates nothing per frame.

#### Read the start once

```csharp
Tween.To(() => panel.alpha, a => panel.alpha = a, 1f, 0.2f)
    .SetDelay(0.5f);
```

`To` calls the getter when the delay expires. Built-in component extensions follow the same rule. `From(0f)` replaces that start and immediately writes zero. Pass `applyImmediately: false` to wait until playback.

#### Re-evaluate the destination

```csharp
Tween.Follow(() => coin.position, p => coin.position = p,
    () => wallet.position, 0.4f);

Tween.Dynamic(() => left.position, () => right.position,
    0.7f, p => marker.position = p);
```

`Follow` fixes the start. `Dynamic` reads both points on every sample. Use independent endpoints. If the getter reads the same value that the setter just wrote, the path will depend on previous frames.

### 1.2 Easing and interpolation

The clock produces a fraction between 0 and 1. Easing changes that fraction. The interpolator turns the result into a value. `OutQuad` is the default for value tweens, while sequence time is linear.

```csharp
float progress = Easing.Evaluate(Ease.OutQuad, 0.5f);
var curve = new TweenCurve<float>(10f, 30f, Ease.OutQuad);
float value = curve.Evaluate(0.5f);
```

Here `progress` is 0.75 and `value` is 25. Neither evaluation schedules playback. `curve.Play(0.4f, ApplyValue)` uses the same endpoints and easing with an `Action<float>` setter.

Choose `Linear` for a clock, `OutCubic` to settle quickly, `InOutSine` for a gentle return trip or `OutBack` for overshoot. `SetEase(Ease.OutBack, 2.2f)` changes its amplitude. A `Func<float, float>` or `AnimationCurve` also works. Back and Elastic may exceed the endpoint.

Built-in interpolation covers float, double, int, Vector2/3/4, Quaternion, Color, Color32 and Rect. Supply the last parameter for any other type. This example moves a Bounds and changes its size.

```csharp
Tween.Value(startBounds, endBounds, 1f, bounds => currentBounds = bounds,
    (a, b, t) => new Bounds(
        Vector3.LerpUnclamped(a.center, b.center, t),
        Vector3.LerpUnclamped(a.size, b.size, t)));
```

### 1.3 Unity components and UI

Each extension returns a `Tween`. The target component is remembered for `KillTweens()`. Values use the units and coordinate system of the underlying property.

#### Transform and physics

```csharp
transform.MoveTo(destination, 0.5f);
transform.LocalRotateTo(new Vector3(0, 90, 0), 0.4f);
transform.ScaleTo(1.2f, 0.2f).SetEase(Ease.OutBack);
```

Use `LocalMoveTo` for local coordinates, `MoveXTo`, `MoveYTo` and `MoveZTo` for single world axes. `RotateTo` takes a quaternion. `LocalRotateTo` accepts a quaternion or Euler angles, then interpolates the shortest rotation. For a kinematic Rigidbody or Rigidbody2D, `MoveTo` uses `MovePosition` in FixedUpdate. Choose FixedUpdate on the root if you put it in a sequence.

#### UI and feedback

```csharp
Tween.Sequence()
    .Append(panel.FadeTo(1f, 0.2f))
    .Join(rect.AnchorTo(Vector2.zero, 0.3f))
    .Append(rect.PunchScale(Vector3.one * 0.12f, 0.24f, 4, 0.5f))
    .SetUpdate(true)
    .SetLink(panel.gameObject);
```

Use `AnchorXTo`, `AnchorYTo` or `SizeTo` for RectTransform. `PunchPosition`, `PunchAnchor`, `PunchScale` and `PunchRotation` apply a decaying offset and return to rest. The last two parameters control half-waves and the strength of the reverse swing. Calling `Kill()` halfway freezes the offset. Use `Kill(true)` if it must settle.

With uGUI installed, use `Graphic.FadeTo`, `Graphic.ColorTo`, `Image.FillTo`, `Slider.ValueTo` and `ScrollRect.ScrollTo`. The core also animates CanvasGroup alpha, AudioSource volume, SpriteRenderer color and alpha, camera field of view and light intensity.

## Playback and UniTask

### 2.1 Time, loops and playback

Unitween schedules one `IPlayerLoopItem` per active phase in UniTask. `Update` is the default. `LateUpdate` runs in `LastPreLateUpdate`. `FixedUpdate` uses the physics clock. A sequence controls the clock of every child.

```csharp
var pulse = icon.ScaleTo(1.15f, 0.4f)
    .SetEase(Ease.InOutSine)
    .SetLoops(2, LoopMode.Yoyo)
    .SetUpdate(true)
    .SetAutoKill(false);

await pulse.WaitAsync(cancellationToken);
pulse.Restart();
```

Two passes of 0.4 s take 0.8 s. The second runs backwards. `SetUpdate(true)` uses unscaled Update time, so the UI continues at `Time.timeScale = 0`. Keep the handle and call `Kill()` when done with a reusable animation.

- `SetDelay(seconds)` waits once before the first pass. `Duration` and `Elapsed` include this delay.
- `SetSpeed(2f)` doubles the local speed. Use `Pause()` and `Play()` for explicit control.
- `Restart` repeats the original interval. `Yoyo` alternates directions. `Incremental` adds one interval per pass on value tweens.
- `SetLoops(-1)` repeats a nonzero root indefinitely. Calling `Complete()` on an infinite animation stops it without a final value.

#### Manual time

```csharp
var move = transform.MoveXTo(4f, 1f)
    .From(0f).SetEase(Ease.Linear)
    .SetUpdate(TweenUpdate.Manual);

Tween.ManualUpdate(0.25f);
move.Pause().Seek(0.75f);
```

X is 1 after the tick and 3 after seeking. `ManualUpdate` advances all manual roots. Use the overload with two deltas for distinct scaled and unscaled time. `Seek` uses seconds and preserves the playback state. `Restart(true)` begins at the end. `Reverse()` flips direction from the current playhead.

### 2.2 Awaiting and cancellation

Choose what the caller needs. `WaitAsync()` requires completion. `WaitForStopAsync()` also succeeds when another caller kills playback. `PlayAsync()` resumes a paused tween and returns a wait for its completion.

```csharp
private async UniTask ShowAsync(CanvasGroup group, CancellationToken token)
{
    group.alpha = 0;
    var show = group.FadeTo(1f, 0.25f).SetUpdate(true);
    await show.WaitAsync(CancelMode.Complete, token);
    group.interactable = true;
}
```

If cancellation arrives halfway, the panel becomes fully visible, the wait is canceled and the last line is skipped. Use `try/finally` for cleanup that must run on either path. Import `System.Threading` for CancellationToken.

#### When the token is canceled

- `Kill` stops at the current value. This is the default.
- `Complete` applies the endpoint of a finite animation. Timeline markers are skipped.
- `CancelWait` lets playback continue. Use it when leaving a screen that merely observes another object's animation.
- `CompleteWithCallbacks` applies the endpoint and visits remaining markers. Use it if skipping an animation still needs to trigger each item’s arrival.

All four policies cancel the caller's UniTask. A token already canceled at registration applies the same policy. If several callers are waiting, call `WaitAsync` separately for each. Consume each returned UniTask once. Subscribe before completion. An expired handle has no playback left to wait for.

Use the Unity main thread for creation and control. A token may be canceled from another thread. Unitween forwards that request to the next UniTask Update. A setter exception faults the current wait and releases the animation. With no waiter the error goes to the Unity console.

### 2.3 Ownership and pooled objects

A target identifies what to stop. A link identifies the object whose lifetime limits playback. A button can animate an icon but belong to a window. Use the icon as the target and the window as the link.

```csharp
private Tween _pulse;

public void Show(Transform icon, GameObject window)
{
    _pulse.Kill();
    icon.localScale = Vector3.one;
    _pulse = icon.PunchScale(Vector3.one * 0.2f, 0.3f)
        .SetLink(window, LinkMode.KillOnDisable);
}

public void Release()
{
    _pulse.Kill(true);
    _pulse = default;
}
```

`KillOnDestroy` watches for destruction. `KillOnDisable` stops an inactive owner. `PauseOnDisable` suppresses updates while it is inactive. Links are checked on clock ticks. Always call `Release()` before returning a view to a pool. A view can be disabled and reused between two frames.

`icon.KillTweens()` stops all roots with that component as their target. `SetTarget(key)` changes the grouping key. Target matching uses reference identity. Link and target the root of a sequence. Its children belong to it until removal or disposal.

By default the engine returns an animation to its pool on completion. Every handle carries a unique ID. Copies of an old handle cannot kill a later animation. `SetAutoKill(false)` keeps captured values until `Kill()` or `Dispose()`. Recreate the tween to capture a new starting value.

## Sequences in code

### 3.1 Append, Join and Insert

A reward panel fades in and grows. A chime plays during its entrance. Once the panel settles, it waits briefly and fades out.

```csharp
panel.alpha = 0;
rect.localScale = Vector3.one * 0.7f;

var reveal = Tween.Sequence()
    .Append(panel.FadeTo(1f, 0.2f))
    .Join(rect.ScaleTo(1f, 0.3f).SetEase(Ease.OutBack))
    .InsertCallback(0.1f, PlayChime)
    .AppendInterval(0.5f)
    .Append(panel.FadeTo(0f, 0.2f))
    .SetLink(panel.gameObject)
    .SetUpdate(true);

await reveal.WaitAsync(cancellationToken);
```

`Append` starts at the end of the sequence. `Join` uses the start of the last inserted item. `Insert(seconds, tween)` uses an absolute position. `AppendInterval` extends the clock without creating a tween. `PlayChime` is a parameterless method.

The entrance takes 0.3 s. The chime starts at 0.1 s. The last fade starts at 0.8 s and ends at 1 s. A slower or faster clock changes real elapsed time, while `Duration` stays at 1 s.

A nested sequence is a valid child. Insert each finite child once, before it starts. Configure its easing and delay before insertion. Set update phase, speed, link and waits on the root. A child cannot belong to two timelines simultaneously.

#### Nesting sequences in code

A reward panel can contain any number of icons. Build a small sequence for each icon and insert it into the panel sequence. This works with just Unitween and UniTask, including projects without Timeline or Unity Sequences.

```csharp
private static Sequence Pop(Transform icon)
{
    var start = icon.localScale;
    return Tween.Sequence()
        .Append(icon.ScaleTo(start * 1.2f, 0.1f))
        .Append(icon.ScaleTo(start, 0.15f));
}

private static async UniTask ShowRewardsAsync(
    CanvasGroup panel, Transform[] icons, CancellationToken token)
{
    panel.interactable = false;
    panel.alpha = 0f;
    var show = Tween.Sequence()
        .Append(panel.FadeTo(1f, 0.25f))
        .SetLink(panel.gameObject)
        .SetUpdate(true);

    for (int i = 0; i < icons.Length; i++)
        show.Insert(i * 0.08f, Pop(icons[i]));

    await show.WaitAsync(token);
    panel.interactable = true;
}
```

For three icons the start times are 0, 0.08 and 0.16 s. Each animation lasts 0.25 s. Input becomes available at 0.41 s, after the last icon settles. To play one icon together with the fade, use `show.Join(Pop(icon))` immediately after adding the fade. Each call to `Pop` creates a new child.

### 3.2 Editing, seeking and skipping

Keep a handle to a child if you want to move or remove it later. Before playback you can edit freely. After playback starts, pause and seek to zero first.

```csharp
var move = icon.MoveXTo(3f, 0.5f);
var pop = icon.PunchScale(Vector3.one * 0.1f, 0.2f);
var sequence = Tween.Sequence().Pause()
    .Append(move)
    .Append(pop);

sequence.Move(pop, 0.4f);
sequence.Seek(0.1f);
sequence.Pause().Seek(0f).Remove(pop);
sequence.Play();
```

Moving `pop` makes the two animations overlap by 0.1 s. Removing it releases the child. Other entries keep their start times. `Seek(t)` applies values silently. Set `invokeCallbacks: true` to run markers crossed by the playhead. Keep setters free of one-shot game logic, since seeking also invokes setters.

#### Skip an animation

- `Complete(true)` reaches the end of a finite sequence, fires remaining markers and resolves the wait.
- `Complete()` reaches the same end silently for nested markers. Root completion still runs.
- `Kill()` stops where the object is now.
- `Kill(true)` applies the endpoint and releases the handle even with automatic release disabled.

For a reusable sequence, call `SetAutoKill(false)` before it finishes. Handle game progress once in the code that awaits it. A marker can run again during a loop, restart or backward seek.

## Visual authoring

### 4.1 Add a Unitween track

Install **Timeline** (`com.unity.timeline` 1.8 or later). Unitween adds the track automatically through a separate assembly. No scripting symbol is required.

1. Create a Cube at the origin and a second GameObject for the director.
2. Open **Window → Sequencing → Timeline**. Select the director object. Click **Create**, then save the Timeline asset.
3. In the track list open **+** and add **Unitween Track**. Drag the Cube’s Transform to its binding field.
4. Right-click the empty track and add a **Unitween Clip**. Set **Start** to 0 and **Duration** to 2 seconds.
5. Choose **Local Position**, enable **Start from binding**, set **To** to `(4, 0, 0)` and **Ease** to **Linear**.
6. Enable Preview. Drag the playhead to 1.5 s, then back to 0.5 s.

The cube should move to X = 3 and then X = 1. Disable preview to return to the original pose. The mixer samples each clip from local Timeline time. It does not create independent runtime tweens during scrubbing.

#### Unity Sequences

On Unity 6.0 with Sequences 2.1.3, select a Master Sequence or a shot in the Sequences window. Open its Timeline, then add Unitween Track to that Timeline, alongside its other tracks. Keep the existing editorial hierarchy intact. Unitween uses the same TimelineAsset and PlayableDirector as the shot.

Verified with Unity 6000.0.71f1, Sequences 2.1.3 and Timeline 1.8.10. On Unity 6000.7.0f1 use Timeline 6.7.0 on its own. Sequences 2.1.3 uses removed editor APIs there. See [Unity’s Timeline window guide](https://docs.unity3d.com/Packages/com.unity.sequences@2.1/manual/timeline-window.html).

### 4.2 Clip settings and blending

Select a clip. The Inspector changes the controls to match the channel. The line in the clip previews the shape of the easing curve.

- **Local Position**, **Local Rotation** and **Local Scale** use the bound Transform. Set rotation in degrees. Rotation follows the shortest arc between quaternions.
- **Anchored Position** needs a RectTransform. The coordinates refer to its anchors.
- **Canvas Alpha** needs a CanvasGroup on the bound object. Alpha is clamped to 0–1.

**Start from binding** reads the original pose when the graph first evaluates the binding. Turn it off to enter **From**. The **Capture** buttons copy the bound value into an endpoint. For two consecutive clips, set the second clip’s From to the first clip’s To to keep the motion continuous.

Enable **Custom curve** to edit an AnimationCurve. The horizontal axis is normalized time, the vertical axis is the interpolation factor. **Cycles** divides a clip into equal passes. With two cycles and **Yoyo**, the second half returns to the start.

Overlap two clips on the same channel for a crossfade. A gap restores the captured value. Use a constant clip with identical From and To to hold a pose. Avoid animating Local Position and Anchored Position on the same RectTransform at the same time. Both affect its position.

## Using Unitween in a game

### 5.1 Moving from DOTween

Start with one screen. Decide who owns each effect and what should happen when the screen closes. Keep the two libraries in separate files during the transition. When both APIs must be in scope, give their types aliases.

```csharp
using UT = Unitween.Tween;
using UE = Unitween.Ease;
using Unitween;
```

#### Translate the intent

- For world movement, use `transform.MoveTo`. Use `LocalMoveTo` for a position relative to the parent. Replace a UI anchor animation with `rect.AnchorTo`.
- To drive a progress value, use `UT.Float(0f, 1f, 0.3f, Draw).SetEase(UE.Linear)`. Specify the ease explicitly if the original animation used the project default.
- Replace a delayed call that ignores game pause with `UT.Delay(0.5f, Apply, unscaled: true)`. The default delay uses scaled time.
- Replace a nullable tween field with a `Tween` or `Sequence` field. `default` is an empty handle. Use `IsAlive` for a live operation, `Kill()` for cleanup and `SetSpeed` for local time scale.

#### Check why the wait ended

```csharp
private async UniTask<bool> WatchAsync(Tween animation, CancellationToken token)
{
    bool canceled = await animation.WaitForStopAsync(CancelMode.CancelWait, token)
        .SuppressCancellationThrow();
    return !canceled;
}
```

This observer returns `true` after a normal end or an external kill. Canceling its token returns `false` and leaves the animation running. Use `WaitAsync` instead when an external kill also means cancellation. Test completion, a second click, owner destruction and a screen change mid-flight. Only remove the old dependency and its scripting symbols after checking references in scripts, assembly definitions and serialized assets.

### 5.2 Diagnosing an animation

#### The tween does not advance

Inspect the root. A paused root, `SetSpeed(0f)`, a disabled owner in `PauseOnDisable` or a clock set to `Manual` all stop time. A fixed-step animation also depends on physics updates. For menu transitions during pause use `SetUpdate(true)`.

#### The value jumps

Check which systems write the property on the same frame. A layout group can recalculate a RectTransform. An Animator, another tween or a Timeline clip can overwrite a Transform. Animate a dedicated child object when you need two independent offsets. On a shared sequence, keep the parent ease linear when exact marker times matter. Apply overshoot and bounce to individual value tweens.

#### A wait never returns

Wait for the root and pass a token that matches its lifetime. A tween with `SetLoops(-1)` runs until stopped. `WaitForStopAsync` lets a caller continue after an external `Kill()`. A silent `Seek` changes all values without completing the wait. To finish immediately call `Complete()` or `Complete(true)`.

#### Isolate timing in a test

```csharp
float value = 0;
using var move = Tween.Float(0f, 10f, 1f, x => value = x)
    .SetEase(Ease.Linear)
    .SetUpdate(TweenUpdate.Manual);

Tween.ManualUpdate(0.25f);
Debug.Assert(Mathf.Approximately(value, 2.5f));
move.Complete();
Debug.Assert(Mathf.Approximately(value, 10f));
```

Run this in a separate test scene. `ManualUpdate` advances every root using that clock. `Tween.ActiveCount` includes paused and reusable roots. A nested child does not have a separate slot on the clock.

## Performance

### 6.1 Comparison with DOTween

How much time does a group of tweens take from a game frame? We tested Unitween 1.0.0 against DOTween 1.3.045 in a standalone Windows x64 Mono player built with Unity 6000.7.0f1 on an AMD Ryzen Threadripper 3990X. The main profile uses DOTween Safe Mode with recycling disabled. Unitween pools its nodes.

#### Reading the results

The first number is Unitween and the second is DOTween. The first five measurements are median times per steady update. The last measures a single cancellation broadcast, including the code resumed after `await`.

- **Move 2,048 Transforms** — 0.1597 / 0.1963 ms (1.23×).
- **Fade 2,048 CanvasGroups** — 0.1426 / 0.1888 ms (1.32×).
- **256 chains of eight values** — 0.0212 / 0.0437 ms (2.06×).
- **256 groups of eight simultaneous values** — 0.0583 / 0.1594 ms (2.73×).
- **2,048 linked tweens** — 0.0630 / 0.2253 ms (3.58×).
- **Cancel 2,048 active waits together** — 0.4971 / 0.7991 ms (1.61×).

Steady updates were 1.20–3.58× faster across the eleven workloads in this profile. Unitween also took less time at the median in each of the 55 comparisons covering creation, first tick, steady update, completion and kill. Both systems recorded zero main-thread GC.Alloc events during steady updates after warm-up.

#### Where DOTween was faster

With DOTween recycling enabled, creating a batch of cached float tweens, sequences or simple awaited tweens took less time in DOTween. This matters for short effects created in bursts. When we included creation, first tick, 64 updates and completion, Unitween took less total time in all 33 workload and profile combinations.

#### Method and limitations

Each comparison used three distinct player runs, 25 samples per run and four warm-up rounds. Execution order alternated. Each update sample averages 64 steps of 1/128 s. Each run checked the values and active tween count. We built the players through Unity CLI and recompiled the two benchmark assemblies using the Unity Player response files. DOTween used the same DLL in every run.

CPU timings exclude rendering and scene setup. A separate Development player counted GC.Alloc events in five samples. The counts measure frequency. They cannot tell you the number of bytes allocated. Token registration, cancellation wrappers and capturing lambdas can allocate. With UniTask 2.5.11, suppressing a cancellation can skip the source's `GetResult` and leave that observer for GC. Repeat the test on your target device before setting a mobile budget.

[Full tables and raw CSVs](https://github.com/KurbanismailovZaur/Unitween/tree/v1.0.0/Benchmarks~/Results) · [Test code and reproduction steps](https://github.com/KurbanismailovZaur/Unitween/tree/v1.0.0/Benchmarks~)
