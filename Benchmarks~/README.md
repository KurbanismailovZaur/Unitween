# Reproducing the comparison

Use an empty, disposable project. The scripts in this directory build benchmark players and quit the application. Keep them out of your game.

[Results, medians and p95](Results/README.md)

## Setup

1. Use Unity 6000.7.0f1 on Windows with Windows Standalone Mono support. Install Unitween 1.0.0, UniTask 2.5.11 and uGUI 2.7.0. The comparison project also had Timeline 6.7.0.
2. Install DOTween 1.3.045 separately. The measurement used the standard core DLL and Modules, including DOTween.Modules.asmdef. DOTween is not distributed with Unitween. Set `UNITASK_DOTWEEN_SUPPORT` in the benchmark project.
3. Copy `UnitweenBenchmark.cs` to Assets and `PlayerBuild.cs` to Assets/Editor. Leave the game entry point in the global namespace. The player runs it once after the first scene loads.
4. Save your changes and close this test editor. Run the following commands in PowerShell from the project root.

```powershell
unity status --json
unity run . -- -nographics -executeMethod PlayerBuild.Build
Start-Process -FilePath '.\Build\UnitweenBench.exe' -WindowStyle Hidden -ArgumentList '-batchmode -nographics -logFile cpu.log' -Wait
unity run . -- -nographics -executeMethod PlayerBuild.BuildMemory
Start-Process -FilePath '.\Memory\UnitweenBench.exe' -WindowStyle Hidden -ArgumentList '-batchmode -nographics -logFile gc.log' -Wait
```

Look for `UNITWEEN_BENCHMARK_OK` in both logs. Each run replaces samples.csv or allocations.csv next to its executable. Rename those files before the next run. Use Node.js to analyze one or more complete runs.

```powershell
node path/to/compare.mjs Build/samples.csv Memory/allocations.csv
```

For the published data, run `node compare.mjs Results/cpu-1.csv Results/cpu-2.csv Results/cpu-3.csv Results/allocations.csv` in this directory. Set `JSON_OUTPUT=1` for JSON including the 95th percentile and maximum allocation count.

### Exact player configuration

The published measurements use copies of the Windows players produced through Unity CLI. We compiled the final Unitween and benchmark C# assemblies with Roslyn from .NET SDK 10.0.405 using Unity's optimized Player response files for each build. Both libraries ran on Unity Mono. The DOTween DLL was unchanged. For the same script compilation step, run [CompilePlayerScripts.ps1](CompilePlayerScripts.ps1) once per build after Unity creates the two players. It creates new directories, leaving the original players in place.

```powershell
& 'path/to/CompilePlayerScripts.ps1'
& 'path/to/CompilePlayerScripts.ps1' -Memory
```

Use the player commands above with `BuildCopy` and `MemoryCopy` as the executable directories. To rebuild the Markdown report set `$env:MARKDOWN='1'` before running the comparison script with all four CSVs.

## Protocol

- Each workload has 2,048 value or property animations. Chain and Parallel use 256 roots of eight children each. Chain animates one value per root across eight consecutive intervals. Parallel writes eight independent values per root.
- A manual clock drives both libraries. We initialize each root with one timed step of 1/128 s. Each update sample is the mean time per step for 64 subsequent ticks. Another step advances past the end. A separate batch measures explicit kill after the initialization step. The five stages are creation, first tick including value capture, steady update, natural completion and explicit kill. Scene setup, rendering and log output lie outside these intervals.
- The player checks every destination after the first tick, after the update loop, on completion and after an early stop. It also checks the active root count for both libraries. An incorrect result aborts the run.
- Float uses cached getters and setters. Virtual compares fixed numeric ranges. Move uses Transform movement. Fade uses CanvasGroup alpha. Await resumes a separate async UniTask method per root on completion or kill. This method awaits the operation and increments a counter. Linked adds a GameObject lifetime link. EasedMove uses OutQuad, Panel uses InOutSine, and Cancellable adds a live cancellation token to each wait. In Cancellable, each method awaits with SuppressCancellationThrow. The kill stage calls Cancel once on a shared CancellationTokenSource. The test checks that all continuations resume and report cancellation. Source creation and disposal are outside the timed interval.
- The three profiles change only DOTween settings. **project** enables Safe Mode and disables recycling. **recycle** enables both. **fast** enables recycling and disables Safe Mode. Unitween always pools released nodes. Each case warms its pools with four unrecorded rounds after clearing the DOTween cache. Execution order alternates. CPU batches use 25 measured rounds per process. Memory batches use five.
- CPU timings come from a non-Development Windows x64 Mono player with Stopwatch. The separate Development player counts main-thread GC.Alloc events with ProfilerRecorder. It must observe one event for one control allocation. The counts describe frequency. They do not measure bytes or retained memory. Ignore the timing column in allocations.csv.
- Results exclude cold-start allocations and the cost of creating delegates supplied by the caller. A new capturing lambda can allocate. Cancellable includes token registration, the async continuation and the suppression wrapper. An ordinary canceled await can throw and allocate an OperationCanceledException. Re-run with your own bindings and device before budgeting mobile frame time.
