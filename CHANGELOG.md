# Changelog

## 2.0.0

### Breaking changes

- Prepare tweens and sequences without scheduling them. Call `Play()` explicitly on the root. Awaiting, pausing and restarting do not start playback.
- Rename creation extensions to `Do` plus the property or effect name. Use `DoLocalRotation(Quaternion.Euler(angles), duration)` for the previous short-arc vector overload.
- Replace `PlayAsync` with `Play()` and `WaitAsync`. Use `TweenCurve.Create(duration, setter).Play()` and `Restart().Play()` for explicit playback.
- Defer the initial `From` write by default. Pass `applyImmediately: true` to apply the initial pose during setup.
- Return a composable `Sequence` from the punch extensions. Only unplayed children may be inserted into a sequence.

### Additions and fixes

- Animate Euler angles over full turns and animate individual local position and scale axes.
- Compose `DoJump`, `DoShake` and uGUI `DoGlitch` inside other sequences.
- Keep a newly played root alive when a kill callback starts it on a different clock. Respect links and callback control during backwards startup.
- Scale the Timeline curve to the full length of a resized clip without a misleading hold region.
- Add bilingual migration notes, a complete extension reference, Unity recordings and new Windows Mono benchmark data including explicit startup.

## 1.0.0

- Animate fixed, captured or live values using a shared UniTask PlayerLoop and manual clocks.
- Compose sequences with editable timing, callbacks, loops, seeking and reverse playback.
- Await completion or termination with independent cancellation policies.
- Animate Unity components, uGUI and physics bodies. Import the moving target sample from Package Manager.
- Author clips on a Unitween track in Timeline, including projects using Unity Sequences.
