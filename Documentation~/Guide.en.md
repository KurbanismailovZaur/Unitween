# Unitween 2.0.0 (English)

Start with installation and your first animation. The examples use Unity 6, UniTask 2.5.11 and the `Unitween` namespace.

[Notion](https://app.notion.com/p/Unitween-English-43eb35befbee81f8a193c72e83d1cc0f) · [README](../README.md) · [Русский](Guide.ru.md)

[Your first animation](#play) · [3.1 Append, Join and Insert](#sequences) · [4.1 Add a Unitween track](#timeline) · [5.1 Upgrading from Unitween 1.0](#migration) · [6.1 Unitween vs DOTween performance](#performance) · [7.1 All extension methods](#extensions)

## Theory and installation

### Why Unitween?

A coin flies to the wallet. The wallet moves as its counter grows. The player can close the screen at any moment. A complete animation needs a value, a clock and a rule for stopping.

`Tween` represents one animation. You choose a value to change and its duration. `Sequence` puts several tweens on the same clock. `UniTask` lets the calling code resume after playback or handle cancellation.

```csharp
Tween flight = Tween.Follow(
    () => coin.position,
    p => coin.position = p,
    () => wallet.position,
    0.4f
).SetEase(Ease.InQuad);

flight.Play();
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

4. Open **Window → Package Management → Package Manager**, choose **Install package by name** and enter `com.codomaster.unitween` with version `2.0.0`. In Unity 6.0 the window is under **Window → Package Manager**.

#### Command line

If you use the OpenUPM CLI, run this from the project root.

```bash
openupm add com.cysharp.unitask@2.5.11 com.codomaster.unitween@2.0.0
```

#### Assemblies

With assembly definitions, reference `Unitween` and `UniTask`. Add `Unitween.UI` for Graphic, Image, Slider and ScrollRect extensions. Install `com.unity.ugui` for that assembly. The optional `Unitween.Timeline` assembly appears when `com.unity.timeline` 1.8 or newer is installed.

Verify that Package Manager lists Unitween and UniTask, then compile the script on the next page. There is no setup window or required scene component.

<a id="play"></a>

### Your first animation

Create a Cube at the origin. Attach a new script named `FirstMove.cs` to the Cube. Press the Unity Play button to enter Play Mode.

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unitween;

public sealed class FirstMove : MonoBehaviour
{
    private async UniTask MoveAsync()
    {
        Vector3 end = transform.position + Vector3.right * 3f;
        using Tween move = transform.DoPosition(end, 2f)
            .SetEase(Ease.InOutSine);

        await UniTask.Delay(800, cancellationToken: destroyCancellationToken);
        move.Play();
        await move.WaitAsync(destroyCancellationToken);
        Debug.Log("Arrived");
    }

    private void Start() => MoveAsync().Forget();
}
```

The cube stays at rest for 0.8 seconds. `DoPosition` sets up the move. The call to `move.Play()` starts it. At the one-second mark of the move the cube is halfway across. After two seconds of movement the cube is at X = 3 and the Console shows `Arrived` once. Destroy the cube in flight to cancel the wait and skip the message.

![A token waits for Play, then travels 620 screen units in two seconds.](Images/Play.gif)

The recording uses a UI token so the distance is easy to read. The rule is the same for every property. Comment out `move.Play()` and run the example again. The cube never moves and `WaitAsync` keeps waiting until you destroy the object.

#### Starting more than one tween

Call `Play()` once on each independent animation. If several tweens belong to the same sequence, add them first and only play the outer sequence. To try a moving destination, import **Quick Start** under Samples in Package Manager.

## Values and properties

### 1.1 Choosing a starting value

When does an animation read its endpoints? The answer matters if the previous step changes the same property.

#### Fixed values

```csharp
Tween.Float(0f, 1f, 0.3f, k => panel.alpha = k)
    .SetEase(Ease.Linear).Play();

Tween.Value(100, 250, 0.5f, n => label.text = n.ToString()).Play();
```

`Float` and `Value` use the supplied endpoints. The examples assume a CanvasGroup and a text component. Updating text can allocate even when the tween itself allocates nothing per frame.

#### Read the start once

```csharp
Tween.To(() => panel.alpha, a => panel.alpha = a, 1f, 0.2f)
    .SetDelay(0.5f).Play();
```

`To` calls the getter when the delay expires. Built-in component extensions follow the same rule. `From(0f)` sets the starting value to zero. The first write is deferred until playback. Use `From(0f, applyImmediately: true)` to hide the panel right away. This writes once during setup. You still need `Play()`.

#### Re-evaluate the destination

```csharp
Tween.Follow(() => coin.position, p => coin.position = p,
    () => wallet.position, 0.4f).Play();

Tween.Dynamic(() => left.position, () => right.position,
    0.7f, p => marker.position = p).Play();
```

`Follow` fixes the start. `Dynamic` reads both points on every sample. Use independent endpoints. If the getter reads the same value that the setter just wrote, the path will depend on previous frames.

### 1.2 Easing and interpolation

The clock produces a fraction between 0 and 1. Easing changes that fraction. The interpolator turns the result into a value. `OutQuad` is the default for value tweens, while sequence time is linear.

```csharp
float progress = Easing.Evaluate(Ease.OutQuad, 0.5f);
var curve = new TweenCurve<float>(10f, 30f, Ease.OutQuad);
float value = curve.Evaluate(0.5f);
```

Here `progress` is 0.75 and `value` is 25. Neither evaluation schedules playback. `curve.Create(0.4f, ApplyValue).Play()` uses the same endpoints and easing with an `Action<float>` setter.

![All three tokens start together. OutBack passes the target and settles back.](Images/Easing.gif)

Choose `Linear` for a clock, `OutCubic` to settle quickly, `InOutSine` for a gentle return trip or `OutBack` for overshoot. `SetEase(Ease.OutBack, 2.2f)` changes its amplitude. A `Func<float, float>` or `AnimationCurve` also works. Back and Elastic may exceed the endpoint.

Built-in interpolation covers float, double, int, Vector2/3/4, Quaternion, Color, Color32 and Rect. Supply the last parameter for any other type. This example moves a Bounds and changes its size.

```csharp
Tween.Value(startBounds, endBounds, 1f, bounds => currentBounds = bounds,
    (a, b, t) => new Bounds(
        Vector3.LerpUnclamped(a.center, b.center, t),
        Vector3.LerpUnclamped(a.size, b.size, t))).Play();
```

### 1.3 Unity components and UI

Type `Do` followed by the name of the Unity property. A method such as `DoLocalScale` returns a prepared `Tween`. An effect such as `DoJump` returns a prepared `Sequence`. Both use `Play()`. See the [extension reference](#extensions) for every overload.

#### Transform and physics

```csharp
transform.DoPosition(destination, 0.5f).Play();
transform.DoLocalRotation(Quaternion.Euler(0, 90, 0), 0.4f).Play();
transform.DoLocalScale(1.2f, 0.2f).SetEase(Ease.OutBack).Play();
```

Use `DoLocalPosition` for a position relative to the parent. Use `DoPositionX` to change one world axis. For a full turn starting from zero, use `transform.DoEulerAngles(Vector3.up * 360f, 1f).Play()`. Quaternion methods such as `DoRotation` follow the shortest arc. Interpolating the Euler angle components preserves the specified number of degrees.

For a kinematic Rigidbody or Rigidbody2D, `DoPosition` calls `MovePosition` in FixedUpdate. Inside a sequence, set `SetUpdate(TweenUpdate.FixedUpdate)` on the outer sequence.

#### UI

Give `panel` a CanvasGroup and start with alpha zero. Offset its RectTransform `rect` from the center. Fade in and move together, then briefly enlarge the panel.

```csharp
Tween.Sequence()
    .Append(panel.DoAlpha(1f, 0.2f))
    .Join(rect.DoAnchoredPosition(Vector2.zero, 0.3f))
    .Append(rect.DoPunchLocalScale(Vector3.one * 0.12f, 0.24f, 4, 0.5f))
    .SetUpdate(true)
    .SetLink(panel.gameObject)
    .Play();
```

`SetUpdate(true)` selects unscaled time so the menu can open during pause. A layout group can overwrite `anchoredPosition`. If this happens, animate a child RectTransform. The core includes CanvasGroup and RectTransform. Add the `Unitween.UI` assembly reference for Graphic, Image, Slider and ScrollRect.

## Playback and UniTask

### 2.1 Time, loops and playback

Unitween schedules one `IPlayerLoopItem` per active phase in UniTask. `Update` is the default. `LateUpdate` runs in `LastPreLateUpdate`. `FixedUpdate` uses the physics clock. A sequence controls the clock of every child.

```csharp
using var pulse = icon.DoLocalScale(1.15f, 0.4f)
    .SetEase(Ease.InOutSine)
    .SetLoops(2, LoopMode.Yoyo)
    .SetUpdate(true)
    .SetAutoKill(false);

pulse.Play();
await pulse.WaitAsync(cancellationToken);
pulse.Restart().Play();
await pulse.WaitAsync(cancellationToken);
```

Two passes of 0.4 s take 0.8 s. The second runs backwards. `SetUpdate(true)` uses unscaled Update time, so the UI continues at `Time.timeScale = 0`. Keep the handle and call `Kill()` when done with a reusable animation.

- `SetDelay(seconds)` waits once before the first pass. `Duration` and `Elapsed` include this delay.
- `SetSpeed(2f)` doubles the local speed. Use `Pause()` and `Play()` for explicit control.
- `LoopMode.Restart` repeats the original interval. `Yoyo` alternates directions. `Incremental` adds one interval per pass on value tweens.
- `SetLoops(-1)` repeats a nonzero root indefinitely. Calling `Complete()` on an infinite animation stops it without a final value.

#### Manual time

```csharp
using var move = transform.DoPositionX(4f, 1f)
    .From(0f).SetEase(Ease.Linear)
    .SetUpdate(TweenUpdate.Manual);

move.Play();
Tween.ManualUpdate(0.25f);
move.Pause().Seek(0.75f);
```

X is 1 after the tick and 3 after seeking. `ManualUpdate` advances all manual roots. Use the overload with two deltas for distinct scaled and unscaled time. `Seek` uses seconds and preserves the playback state. `Restart(true).Play()` begins at the end. `Reverse()` flips direction from the current playhead.

`Restart()` resets the playhead and leaves the animation paused. Use `Restart().Play()` to run it again. A playing tween keeps running when you reverse it. A new or paused tween still needs `Play()`.

### 2.2 Awaiting and cancellation

Choose what the caller needs. `WaitAsync()` requires completion. `WaitForStopAsync()` also succeeds when another caller kills playback. Both methods only observe playback. Call `Play()` to start it.

```csharp
private async UniTask ShowAsync(CanvasGroup group, CancellationToken token)
{
    group.interactable = false;
    group.alpha = 0;
    var show = group.DoAlpha(1f, 0.25f).SetUpdate(true);
    var wait = show.WaitAsync(CancelMode.Complete, token);
    show.Play();
    await wait;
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

#### When to subscribe

For ordinary forward motion, `await tween.Play().WaitAsync(token)` is enough. For a backwards start, first store `var wait = tween.WaitAsync(token)`, then call `tween.Reverse().Play()` and `await wait`. Backwards playback can write the endpoint synchronously inside `Play()`. Subscribing early lets the caller observe even an exception from that write.

### 2.3 Ownership and pooled objects

A target identifies what to stop. A link identifies the object whose lifetime limits playback. A button can animate an icon but belong to a window. Use the icon as the target and the window as the link.

```csharp
private Tween _pulse;

public void Show(Transform icon, GameObject window)
{
    _pulse.Kill();
    icon.localScale = Vector3.one;
    _pulse = icon.DoPunchLocalScale(Vector3.one * 0.2f, 0.3f)
        .SetLink(window, LinkMode.KillOnDisable)
        .Play();
}

public void Release()
{
    _pulse.Kill(true);
    _pulse = default;
}
```

`KillOnDestroy` watches for destruction. `KillOnDisable` stops an inactive owner. `PauseOnDisable` suppresses updates while it is inactive. Links are checked on clock ticks. Always call `Release()` before returning a view to a pool. A view can be disabled and reused between two frames.

`icon.KillTweens()` stops all registered roots with that component as their target. `SetTarget(key)` changes the grouping key. Target matching uses reference identity. Link and target the root of a sequence. Its children belong to it until removal or disposal.

By default the engine returns an animation to its pool on completion. Every handle carries a unique ID. Copies of an old handle cannot kill a later animation. `SetAutoKill(false)` keeps captured values until `Kill()` or `Dispose()`. Recreate the tween to capture a new starting value.

Until its first `Play()` a tween is unregistered. `KillTweens()`, `Tween.Kill(target)` and `Tween.KillAll()` cannot find it. Discard a prepared animation with `Kill()` or `Dispose()` on its handle.

## Sequences in code

<a id="sequences"></a>

### 3.1 Append, Join and Insert

A reward panel fades in and grows. A chime plays during its entrance. Once the panel settles, it waits briefly and fades out.

```csharp
panel.alpha = 0;
rect.localScale = Vector3.one * 0.7f;

var reveal = Tween.Sequence()
    .Append(panel.DoAlpha(1f, 0.2f))
    .Join(rect.DoLocalScale(1f, 0.3f).SetEase(Ease.OutBack))
    .InsertCallback(0.1f, PlayChime)
    .AppendInterval(0.5f)
    .Append(panel.DoAlpha(0f, 0.2f))
    .SetLink(panel.gameObject)
    .SetUpdate(true);

reveal.Play();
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
    icon.localScale = Vector3.zero;
    icon.localEulerAngles = Vector3.forward * 60f;
    return Tween.Sequence()
        .Append(icon.DoLocalScale(1.16f, 0.48f).SetEase(Ease.OutCubic))
        .Join(icon.DoLocalEulerAngles(Vector3.zero, 0.48f).SetEase(Ease.OutCubic))
        .Append(icon.DoLocalScale(1f, 0.22f).SetEase(Ease.InOutSine));
}

private static async UniTask ShowRewardsAsync(
    CanvasGroup panel, Transform[] icons, CancellationToken token)
{
    panel.interactable = false;
    var show = Tween.Sequence()
        .SetLink(panel.gameObject)
        .SetUpdate(true);

    for (int i = 0; i < icons.Length; i++)
        show.Insert(i * 0.4f, Pop(icons[i]));

    show.Play();
    await show.WaitAsync(token);
    panel.interactable = true;
}
```

![Three nested sequences start 0.4 seconds apart.](Images/Sequence.gif)

The tokens start at 0, 0.4 and 0.8 seconds. Each takes 0.7 seconds, so input becomes available at 1.5 seconds. The recording adds `AppendInterval(0.7f)` at the end so you can see the result.

There is no `Play()` inside `Pop`. Hand each child to the outer sequence, then play `show`. Inserting a tween after its first `Play()` throws `InvalidOperationException`, even before the next frame.

### 3.2 Editing, seeking and skipping

Keep a handle to a child if you want to move or remove it later. Before playback you can edit freely. After playback starts, pause and seek to zero first.

```csharp
var move = icon.DoPositionX(3f, 0.5f);
var pop = icon.DoPunchLocalScale(Vector3.one * 0.1f, 0.2f);
var sequence = Tween.Sequence()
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

### 3.3 Jump, shake, glitch and punch

A jump follows a path. A shake returns to its starting point. A glitch shifts a label and changes its opacity. Each effect returns a `Sequence`, so you can combine all three with `Join` and add a final punch.

![A jump, a shake and a UI glitch sampled over two seconds in Game View.](Images/Effects.gif)

Here `coin` is a world Transform, `icon` is a RectTransform and `label` is a uGUI Graphic. `destination` is a world position. In this example the effects finish sooner than in the recording.

```csharp
Sequence effects = Tween.Sequence()
    .Append(coin.DoJump(destination, 2f, 0.6f))
    .Join(icon.DoShake(new Vector3(12, 6, 0), 0.6f, 6))
    .Join(label.DoGlitch(12f, 0.6f))
    .Append(icon.DoPunchLocalScale(Vector3.one * 0.12f, 0.3f))
    .SetLink(panel.gameObject);

effects.Play();
```

- `DoJump` adds a parabola along world Y. Halfway through a linear jump the coin is two units above the straight line between its endpoints.
- `DoShake` uses a decaying local offset. The strength vector limits the motion per axis. The result is deterministic.
- `DoGlitch` combines horizontal jumps and flickering alpha. It restores the initial anchored position and opacity at completion.
- A `DoPunch…` sequence pushes a property and lets it settle. `vibrations` controls the half-waves. `elasticity` controls the strength of the reverse swing.

`Kill()` freezes the current pose. `Kill(true)` applies the final pose, which removes temporary offsets. For a single effect use `coin.DoJump(destination, 2f, 0.6f).Play()`.

## Visual authoring

<a id="timeline"></a>

### 4.1 Add a Unitween track

Install **Timeline** (`com.unity.timeline` 1.8 or later). Unitween adds the track automatically through a separate assembly. No scripting symbol is required.

1. Create a Canvas and an Image named **Token**. Center the anchors and set its anchored position to `(-312, 3)`. Create an empty GameObject named **Rewards**.
2. Select **Rewards** and open **Window → Sequencing → Timeline**. Click **Create** and save the Timeline asset.
3. Choose **+ → Unitween Track**. Drag the RectTransform of **Token** into its binding field. Name the track **Token position**.
4. Right-click the empty track and add a **Unitween Clip**. Set its start time to zero and duration to 1.6 seconds.
5. In the Inspector choose **Anchored Position**, turn off **Start from binding** and set **From** to `(-312, 3)` and **To** to `(312, 3)`. Set **Ease** to **In Out Sine**.
6. Enable Preview. Move the playhead to 0.8 seconds and look at the RectTransform. The X coordinate should be zero. Drag back to the start to return the token to the left.

![The selected position clip and a second track for a scale pulse in Unity Timeline.](Images/TimelineWindow.png)

The second track is optional. Bind it to the same token, choose **Local Scale**, set the clip start to 1.2 s, duration to 0.6 s, **From** to `(1, 1, 1)` and **To** to `(1.3, 1.3, 1.3)`. Turn on **Yoyo** after setting **Cycles** to 2.

![Game View during forward and backward sampling of the position clip alone.](Images/Timeline.gif)

The recording samples the position clip in both directions. The mixer reads the playhead directly during preview and playback. It creates no independent runtime tween. With **Play On Awake** disabled, start the director explicitly with `director.Play()`.

#### Unity Sequences

On Unity 6.0 with Sequences 2.1.3, select a Master Sequence or a shot in the Sequences window. Open its Timeline, then add Unitween Track to that Timeline, alongside its other tracks. Keep the existing editorial hierarchy intact. Unitween uses the same TimelineAsset and PlayableDirector as the shot.

Verified with Unity 6000.0.71f1, Sequences 2.1.3 and Timeline 1.8.10. On Unity 6000.7.0f1 use Timeline 6.7.0 on its own. Sequences 2.1.3 uses removed editor APIs there. See [Unity’s Timeline window guide](https://docs.unity3d.com/Packages/com.unity.sequences@2.1/manual/timeline-window.html).

### 4.2 Clip settings and blending

Select a clip. The Inspector changes the controls to match the channel. The line in the clip previews the shape of the easing curve.

![Clip Inspector with its channel, start and end values, and easing.](Images/InspectorWindow.png)

- **Local Position**, **Local Rotation** and **Local Scale** use the bound Transform. Set rotation in degrees. Rotation follows the shortest arc between quaternions.
- **Anchored Position** needs a RectTransform. The coordinates refer to its anchors.
- **Canvas Alpha** needs a CanvasGroup on the bound object. Alpha is clamped to 0–1.

**Start from binding** reads the original pose when the graph first evaluates the binding. Turn it off to enter **From**. The **Capture** buttons copy the bound value into an endpoint. For two consecutive clips, set the second clip’s From to the first clip’s To to keep the motion continuous.

Enable **Custom curve** to edit an AnimationCurve. The horizontal axis is normalized time, the vertical axis is the interpolation factor. **Cycles** divides a clip into equal passes. With two cycles and **Yoyo**, the second half returns to the start.

Overlap two clips on the same channel for a crossfade. A gap restores the captured value. Use a constant clip with identical From and To to hold a pose. Avoid animating Local Position and Anchored Position on the same RectTransform at the same time. Both affect its position.

## Using Unitween in a game

<a id="migration"></a>

### 5.1 Upgrading from Unitween 1.0

Version 2 changes how animations start. A project can compile after renaming methods and still show no movement if it relied on automatic playback.

#### Upgrade one owner at a time

1. Install `com.codomaster.unitween@2.0.0`. Keep the existing assembly references.
2. Replace `MoveTo` with `DoPosition`, `LocalMoveTo` with `DoLocalPosition`, `ScaleTo` with `DoLocalScale`, `AnchorTo` with `DoAnchoredPosition` and `FadeTo` with `DoAlpha` for opacity. For audio volume, replace `AudioSource.FadeTo` with `DoVolume`. See the [extension reference](#extensions).
3. Review every factory, including `Tween.Float`, `Tween.To`, `Tween.Delay`, `Tween.Follow` and `Tween.Sequence`. Keep children idle. Add `Play()` to every independent root at the point where work should start.
4. Replace `PlayAsync(token)` with `Play()` and `WaitAsync(token)`. Use `Restart().Play()` to repeat. Change a curve’s former `Play(duration, setter)` to `Create(duration, setter).Play()`.
5. Check every `From`. Request `applyImmediately: true` if the initial pose must be visible while waiting. Otherwise it will be applied during playback.

```csharp
var intro = Tween.Sequence()
    .Append(rect.DoAnchoredPosition(Vector2.zero, 0.3f))
    .Join(panel.DoAlpha(1f, 0.2f))
    .SetLink(panel.gameObject);

intro.Play();
await intro.WaitAsync(token);
```

The old vector overload of `LocalRotateTo` converted Euler angles to a quaternion. Use `DoLocalRotation(Quaternion.Euler(angles), duration)` for the same short arc. Use `DoLocalEulerAngles` for a deliberate spin. The four punch helpers now return a `Sequence`, which converts to `Tween` when needed.

Check a normal completion, a second click and a screen closing midway. A newly created tween should leave both its target and `Tween.ActiveCount` unchanged until you play it.

### 5.2 Moving from DOTween

Start with one screen. Decide who owns each effect and what should happen when the screen closes. Keep the two libraries in separate files during the transition. When both APIs must be in scope, give their types aliases.

```csharp
using UT = Unitween.Tween;
using UE = Unitween.Ease;
using Unitween;
```

#### Translate the intent

- Add `.Play()` at the end of each independent tween setup. For nested animations only play the outer `Sequence`.
- For world movement, use `transform.DoPosition`. Use `DoLocalPosition` for a position relative to the parent. Replace a UI anchor animation with `rect.DoAnchoredPosition`.
- To drive a progress value, use `UT.Float(0f, 1f, 0.3f, Draw).SetEase(UE.Linear).Play()`. Specify the ease explicitly if the original animation used the project default.
- Replace a delayed call that ignores game pause with `UT.Delay(0.5f, Apply, unscaled: true).Play()`. The default delay uses scaled time.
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

### 5.3 Diagnosing an animation

#### The tween does not advance

First check that the root reached `Play()`. Creation and waiting alone never advance it. A paused root, `SetSpeed(0f)`, a disabled owner in `PauseOnDisable` or a clock set to `Manual` all stop time. A fixed-step animation also depends on physics updates. For menu transitions during pause use `SetUpdate(true)`.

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

move.Play();
Tween.ManualUpdate(0.25f);
Debug.Assert(Mathf.Approximately(value, 2.5f));
move.Complete();
Debug.Assert(Mathf.Approximately(value, 10f));
```

Run this in a separate test scene. `ManualUpdate` advances every root using that clock. `Tween.ActiveCount` counts registered roots, including paused and reusable ones. A nested child does not have a separate slot on the clock.

## Performance

<a id="performance"></a>

### 6.1 Unitween vs DOTween performance

Updating 2,048 Transforms took **0.1611 ms** with Unitween 2.0.0 and **0.1947 ms** with DOTween 1.3.045. That leaves an extra 0.0336 ms per step for other game systems in this test.

#### Cost of one update

In the `project` profile DOTween uses Safe Mode with recycling disabled. Unitween pools released nodes. Each row represents 2,048 animations. The sequence cases use 256 roots containing eight children each. A chain changes one value per root at a time. A parallel group changes eight.

| One step | Unitween, ms | DOTween, ms | Ratio |
| --- | ---: | ---: | ---: |
| Transform position | 0.1611 | 0.1947 | 1.21× |
| Transform, OutQuad | 0.1708 | 0.2017 | 1.18× |
| CanvasGroup alpha | 0.1445 | 0.1908 | 1.32× |
| CanvasGroup, InOutSine | 0.1883 | 0.2326 | 1.23× |
| Float, cached delegates | 0.0623 | 0.1263 | 2.03× |
| Fixed float endpoints | 0.0625 | 0.1500 | 2.40× |
| 256 chains of 8 | 0.0213 | 0.0438 | 2.06× |
| 256 groups of 8 in parallel | 0.0586 | 0.1599 | 2.73× |
| UniTask wait | 0.0622 | 0.1243 | 2.00× |
| Wait with a token | 0.0623 | 0.1253 | 2.01× |
| Linked GameObject | 0.0635 | 0.2269 | 3.57× |

The last column divides DOTween time by Unitween time. The median ratios range from 1.18–3.57 across the eleven workloads. At 60 frames per second, one frame has about 16.67 ms available. Weigh the absolute difference in hundredths of a millisecond against your full frame budget.

#### Full movement lifecycle

Here are three profiles for 2,048 Transforms. Every time cell reads **Unitween / DOTween** in milliseconds. Creation includes an explicit `Play()` call for each Unitween root. DOTween starts automatically.

| DOTween profile | Create and play | First tick | 64 more ticks | Finish | Full cycle |
| --- | ---: | ---: | ---: | ---: | ---: |
| project | 0.278 / 1.542 | 0.284 / 0.302 | 10.310 / 12.458 | 0.275 / 0.413 | 11.152 / 14.586 |
| recycle | 0.278 / 0.572 | 0.284 / 0.310 | 10.251 / 12.404 | 0.276 / 0.438 | 11.114 / 13.904 |
| fast | 0.272 / 0.526 | 0.284 / 0.300 | 10.218 / 12.371 | 0.276 / 0.437 | 11.067 / 13.704 |

In `recycle` DOTween uses Safe Mode and recycling. In `fast` it keeps recycling enabled and disables Safe Mode. We added creation, the first tick with value capture, the next 64 ticks and completion for each observation. The final column is the median of those sums. It can differ slightly from adding the medians of the separate phases.

Unitween recorded lower median lifecycle times in all 33 workload and profile combinations. The DOTween to Unitween time ratio ranged from 1.20–3.50. The totals cover CPU time across the entire lifecycle.

#### Where DOTween was faster

A large burst of short effects can make creation time the deciding factor. With recycling enabled, DOTween created these batches in less time.

| Creation | Profile | Unitween, ms | DOTween, ms |
| --- | ---: | ---: | ---: |
| Float, cached delegates | recycle | 0.1837 | 0.1653 |
| 256 chains of 8 | recycle | 0.3280 | 0.3095 |
| UniTask wait | recycle | 0.6992 | 0.6609 |
| Float, cached delegates | fast | 0.1871 | 0.1695 |
| 256 chains of 8 | fast | 0.3271 | 0.3099 |
| UniTask wait | fast | 0.7026 | 0.6575 |

If an effect lasts just one or two frames, measure its actual lifetime in your game. A result for 64 updates cannot predict the cost of a much shorter effect.

#### Cancellation and allocations

Canceling 2,048 waits together in the `project` profile took 0.4900 ms for Unitween and 0.7706 ms for DOTween. This measures a single `CancellationTokenSource.Cancel()` call including continuations after `await` and reading all 2,048 task results with `GetAwaiter().GetResult()`. We tested cancellation separately from normal completion.

After warm-up, both libraries recorded **zero main-thread GC.Alloc events** during steady updates. Creating a batch of cancellable waits produced 6166 events with Unitween and 10262 with DOTween. These counts measure frequency. The test did not measure bytes allocated.

#### Reproducing the test

We used Unity 6000.7.0f1, Windows x64, Mono, AMD Ryzen Threadripper 3990X and UniTask 2.5.11. We ran the CPU player three times. Each process took four warm-up rounds and 25 measured rounds per case, alternating execution order. Each table uses medians of 75 samples. One update sample averages 64 steps of 1/128 second. A separate Development player recorded five samples of GC.Alloc counts.

Both libraries used a manual clock. The test checked values, active root counts and continuation results. Rendering and scene setup are outside the timing intervals. Results on Android or iOS with IL2CPP may differ. Repeat on the target device before setting a frame budget.

[Tables, p95 and raw CSVs](https://github.com/KurbanismailovZaur/Unitween/tree/v2.0.0/Benchmarks~/Results) · [Source and reproduction steps](https://github.com/KurbanismailovZaur/Unitween/tree/v2.0.0/Benchmarks~)

## API reference

<a id="extensions"></a>

### 7.1 All extension methods

This list covers all 42 extension signatures in Unitween 2.0.0, including overloads. Import `using Unitween`. The type before the dot identifies the receiver. Call the method on an instance. All `duration` arguments are in seconds.

```csharp
Tween move = transform.DoLocalPosition(Vector3.zero, 0.3f);
move.Play();
```

34 signatures create a `Tween` and 7 create a `Sequence`. All 41 require `Play()` on the root. `KillTweens` stops animations.

#### Transform · position

- `Transform.DoPosition(Vector3 position, float duration)` — Move to a world position.
- `Transform.DoLocalPosition(Vector3 position, float duration)` — Move relative to the parent.
- `Transform.DoPositionX(float x, float duration)` — Change world X only.
- `Transform.DoPositionY(float y, float duration)` — Change world Y only.
- `Transform.DoPositionZ(float z, float duration)` — Change world Z only.
- `Transform.DoLocalPositionX(float x, float duration)` — Change local X only.
- `Transform.DoLocalPositionY(float y, float duration)` — Change local Y only.
- `Transform.DoLocalPositionZ(float z, float duration)` — Change local Z only.

#### Transform · scale and rotation

- `Transform.DoLocalScale(float scale, float duration)` — Set the same target scale on all three axes.
- `Transform.DoLocalScale(Vector3 scale, float duration)` — Set a separate target scale on each axis.
- `Transform.DoLocalScaleX(float x, float duration)` — Scale along local X only.
- `Transform.DoLocalScaleY(float y, float duration)` — Scale along local Y only.
- `Transform.DoLocalScaleZ(float z, float duration)` — Scale along local Z only.
- `Transform.DoRotation(Quaternion rotation, float duration)` — Rotate in world space along the shortest arc.
- `Transform.DoLocalRotation(Quaternion rotation, float duration)` — Rotate relative to the parent along the shortest arc.
- `Transform.DoEulerAngles(Vector3 eulerAngles, float duration)` — Interpolate world Euler angles in degrees. Supports a full turn.
- `Transform.DoLocalEulerAngles(Vector3 eulerAngles, float duration)` — Interpolate local Euler angles in degrees. Set the start explicitly for signed angles.

#### RectTransform and CanvasGroup

- `RectTransform.DoAnchoredPosition(Vector2 position, float duration)` — Move the pivot relative to its anchors.
- `RectTransform.DoAnchoredPositionX(float x, float duration)` — Change anchored X only.
- `RectTransform.DoAnchoredPositionY(float y, float duration)` — Change anchored Y only.
- `RectTransform.DoSizeDelta(Vector2 size, float duration)` — Adjust size relative to the distance between the anchors.
- `CanvasGroup.DoAlpha(float alpha, float duration)` — Change the group's opacity. Input and raycast flags stay unchanged.

#### Audio, sprites, camera and light

- `AudioSource.DoVolume(float volume, float duration)` — Change the source volume on the 0–1 scale.
- `SpriteRenderer.DoColor(Color color, float duration)` — Change the sprite tint, including alpha.
- `SpriteRenderer.DoAlpha(float alpha, float duration)` — Change opacity while preserving the current RGB channels.
- `Camera.DoFieldOfView(float degrees, float duration)` — Set the vertical field of view of a perspective camera in degrees.
- `Light.DoIntensity(float intensity, float duration)` — Change the light intensity in its current units.

#### Physics

Use `TweenUpdate.FixedUpdate` on the root if you nest these in a sequence.

- `Rigidbody.DoPosition(Vector3 position, float duration)` — Call MovePosition in FixedUpdate. Use with a kinematic 3D body.
- `Rigidbody2D.DoPosition(Vector2 position, float duration)` — Call MovePosition in FixedUpdate for a 2D body.

#### uGUI

Install `com.unity.ugui` and reference `Unitween.UI` in your assembly definition. `DoGlitch` also uses this assembly.

- `Graphic.DoAlpha(float alpha, float duration)` — Fade a Graphic, preserving the current RGB channels.
- `Graphic.DoColor(Color color, float duration)` — Change the tint and alpha of a Graphic.
- `Image.DoFillAmount(float amount, float duration)` — Animate fill from 0 to 1. Set Image Type to Filled.
- `Slider.DoValue(float value, float duration)` — Set the slider value in its configured range. Changes can trigger onValueChanged.
- `ScrollRect.DoNormalizedPosition(Vector2 position, float duration)` — Scroll using normalized coordinates. The bottom left is (0, 0).

#### Built-in sequences

All seven methods return a `Sequence`. For `DoPunch…`, `vibrations` sets the number of half-waves with a minimum of one. `elasticity` scales the reverse swing and is clamped to 0–1.

- `Transform.DoJump(Vector3 destination, float height, float duration)` — Follow a world-space arc. Height is measured along Y above the straight path.
- `Transform.DoShake(Vector3 strength, float duration, int vibrations = 8)` — Shake local position with a decaying amplitude on each axis. Requires at least one vibration.
- `Graphic.DoGlitch(float distance, float duration)` — Flicker opacity and shift horizontally, then restore both properties.
- `Transform.DoPunchLocalScale(Vector3 offset, float duration, int vibrations = 8, float elasticity = .5f)` — Pulse local scale by an additive offset, then return to the start.
- `Transform.DoPunchLocalEulerAngles(Vector3 degrees, float duration, int vibrations = 8, float elasticity = .5f)` — Swing around local axes in degrees, then restore rotation.
- `Transform.DoPunchLocalPosition(Vector3 offset, float duration, int vibrations = 8, float elasticity = .5f)` — Apply a decaying local position offset.
- `RectTransform.DoPunchAnchoredPosition(Vector2 offset, float duration, int vibrations = 8, float elasticity = .5f)` — Apply a decaying offset relative to the anchors.

#### Stopping by target

The return type is `int`. Extensions use their receiver as the target. For a custom sequence, use `SetTarget` on its root. Use a prepared tween's handle to discard it before its first play.

- `UnityEngine.Object.KillTweens(bool complete = false)` — Stop registered roots whose target is this exact object and return the count. Pass true to finish finite roots first.
