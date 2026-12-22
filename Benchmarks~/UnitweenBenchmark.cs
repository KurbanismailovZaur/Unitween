using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using DG.Tweening.Core;
using UnityEngine;
using Unity.Profiling;
using UT = Unitween.Tween;
using UE = Unitween.Ease;
using UUpdate = Unitween.TweenUpdate;
using Debug = UnityEngine.Debug;

// Копировать только в изолированный проект для замеров. DOTween устанавливается отдельно.
public sealed class UnitweenBenchmark
{
    private enum Work { Float, Virtual, Move, Fade, Chain, Parallel, Await, Linked, EasedMove, Panel, Cancellable }

    private const int Size = 2048;
    private const int Width = 8;
    private const int Frames = 64;
    private const int Samples = 25;
    private const float Delta = 1f / 128;
    private readonly Box[] _boxes = new Box[Size];
    private readonly Tween[] _dt = new Tween[Size];
    private readonly UT[] _ut = new UT[Size];
    private readonly UniTask[] _tasks = new UniTask[Size];
    private System.Threading.CancellationTokenSource _lifetime;
    private int _resumes, _cancellations;
    private StreamWriter _output;
    private Work _work;
    private int _roots;
    private int _sample;
    private bool _unitween;
    private bool _kill;
    private long _start;
    private ProfilerRecorder _recorder;
    private bool _memory;
    private string _mode;

    private sealed class Box
    {
        public readonly Transform Transform;
        public readonly CanvasGroup Group;
        public readonly Func<float> Read;
        public readonly Action<float> Write;
        public readonly DOGetter<float> Getter;
        public readonly DOSetter<float> Setter;
        public readonly TweenCallback<float> Callback;
        public float X;

        public Box()
        {
            var obj = new GameObject("Target", typeof(CanvasGroup));
            Transform = obj.transform;
            Group = obj.GetComponent<CanvasGroup>();
            Read = Get;
            Write = Set;
            Getter = Get;
            Setter = Set;
            Callback = Set;
        }

        private float Get() => X;
        private void Set(float value) => X = value;
    }

#if !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Run()
    {
        try
        {
            var bench = new UnitweenBenchmark();
            bench.Measure();
            Application.Quit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Application.Quit(2);
        }
    }
#endif

    private void Measure()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string folder = Path.GetDirectoryName(Application.dataPath);
        Debug.Log($"Unity {Application.unityVersion}, DOTween {DOTween.Version}, {SystemInfo.processorType}, " +
                  $"debug={Debug.isDebugBuild}, frequency={Stopwatch.Frequency}");
        _memory = Debug.isDebugBuild;
        if (_memory)
        {
            _recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 65536,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            var test = new byte[65536];
            _recorder.Stop();
            GC.KeepAlive(test);
            Debug.Log($"Calibration: {_recorder.Count} event(s) for one byte array");
            if (_recorder.Count != 1) throw new Exception("GC.Alloc calibration failed.");
        }
        DOTween.Init(false, true, LogBehaviour.ErrorsOnly);
        DOTween.SetTweensCapacity(Size * 2, Size);
        for (int i = 0; i < Size; i++) _boxes[i] = new Box();

        using (_output = new StreamWriter(Path.Combine(folder, _memory ? "allocations.csv" : "samples.csv"), false))
        {
            _output.WriteLine("mode,engine,scenario,roots,sample,stage,ms,events");
            for (int m = 0; m < 3; m++)
            {
                _mode = m == 0 ? "project" : m == 1 ? "recycle" : "fast";
                DOTween.defaultRecyclable = m > 0;
                DOTween.useSafeMode = m != 2;
                foreach (Work work in Enum.GetValues(typeof(Work)))
                {
                    DOTween.ClearCachedTweens();
                    _work = work;
                    _roots = work == Work.Chain || work == Work.Parallel ? Size / Width : Size;
                    for (_sample = -4; _sample < (_memory ? 5 : Samples); _sample++)
                    {
                        if (_sample == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
                        bool first = (_sample & 1) != 0;
                        Trial(first, false);
                        Trial(!first, false);
                        Trial(!first, true);
                        Trial(first, true);
                    }
                    _output.Flush();
                    Debug.Log($"Completed {_mode} {_work}");
                }
            }
        }
        if (_memory) _recorder.Dispose();
        Debug.Log("UNITWEEN_BENCHMARK_OK");
    }

    private void Trial(bool unitween, bool kill)
    {
        _unitween = unitween;
        _kill = kill;
        _resumes = _cancellations = 0;
        if (_work == Work.Cancellable) _lifetime = new System.Threading.CancellationTokenSource();
        for (int i = 0; i < Size; i++)
        {
            var b = _boxes[i];
            b.X = 0;
            if (_work == Work.Move || _work == Work.EasedMove) b.Transform.position = Vector3.zero;
            if (_work == Work.Fade || _work == Work.Panel) b.Group.alpha = 0;
        }

        Begin();
        if (unitween) CreateUnitween();
        else CreateDotween();
        if (!kill)
        {
            End("create");
            Begin();
        }
        if (unitween) UT.ManualUpdate(Delta);
        else DOTween.ManualUpdate(Delta, Delta);

        if (!kill)
        {
            End("start");
            Check(Delta);
            Begin();
            if (unitween)
                for (int i = 0; i < Frames; i++) UT.ManualUpdate(Delta);
            else
                for (int i = 0; i < Frames; i++) DOTween.ManualUpdate(Delta, Delta);
            End("update", Frames);
            Check((Frames + 1) * Delta);
        }

        Begin();
        if (kill && _work == Work.Cancellable) _lifetime.Cancel();
        else if (kill)
        {
            if (unitween)
                for (int i = 0; i < _roots; i++) _ut[i].Kill();
            else
                for (int i = 0; i < _roots; i++) _dt[i].Kill();
        }
        else
        {
            if (unitween) UT.ManualUpdate(1);
            else DOTween.ManualUpdate(1, 1);
        }

        if (_work == Work.Await || _work == Work.Cancellable)
            for (int i = 0; i < _roots; i++) _tasks[i].GetAwaiter().GetResult();
        End(kill ? "kill" : "finish");
        if (_work == Work.Await || _work == Work.Cancellable)
        {
            if (_resumes != _roots || _cancellations != (_work == Work.Cancellable && kill ? _roots : 0))
                throw new InvalidOperationException($"Unexpected await results {_work} {_resumes}/{_cancellations}");
        }
        if (_work == Work.Cancellable) _lifetime.Dispose();
        Check(kill ? Delta : 1f);
        if (UT.ActiveCount != 0 || DOTween.TotalActiveTweens() != 0)
            throw new InvalidOperationException($"Leaked roots after {_work}");
    }

    private async UniTask Resume(UniTask wait)
    {
        if (_work == Work.Cancellable)
        {
            if (await wait.SuppressCancellationThrow()) _cancellations++;
        }
        else await wait;
        _resumes++;
    }

    private void Begin()
    {
        if (_memory)
        {
            _recorder.Reset();
            _recorder.Start();
        }
        _start = Stopwatch.GetTimestamp();
    }

    private void End(string stage, int frames = 1)
    {
        long elapsed = Stopwatch.GetTimestamp() - _start;
        if (_memory) _recorder.Stop();
        if (_sample < 0) return;
        double ms = elapsed * 1000d / Stopwatch.Frequency / frames;
        string engine = _unitween ? "Unitween" : "DOTween";
        if (_memory && _recorder.Count == _recorder.Capacity) throw new Exception("Recording overflow.");
        string metric = _memory ? $",{(double)_recorder.Count / frames:F6}" : ",";
        _output.WriteLine($"{_mode},{engine},{_work},{_roots},{_sample},{stage},{ms:F7}{metric}");
    }

    private void Check(float expected)
    {
        int count = _work == Work.Chain ? _roots : Size;
        if (_work == Work.EasedMove) expected *= 2 - expected;
        if (_work == Work.Panel) expected = (1 - Mathf.Cos(Mathf.PI * expected)) / 2;
        for (int i = 0; i < count; i++)
        {
            var b = _boxes[i];
            float actual = _work switch
            {
                Work.Move or Work.EasedMove => b.Transform.position.x,
                Work.Fade or Work.Panel => b.Group.alpha,
                _ => b.X
            };
            if (!(Mathf.Abs(actual - expected) < .0001f))
                throw new Exception($"Mismatch {_work} unitween={_unitween} kill={_kill} i={i} actual={actual} expected={expected}");
        }
    }

    private void CreateUnitween()
    {
        for (int i = 0; i < _roots; i++)
        {
            var b = _boxes[i];
            UT tween;
            if (_work == Work.Chain || _work == Work.Parallel)
            {
                var sequence = UT.Sequence();
                for (int j = 0; j < Width; j++)
                {
                    if (_work == Work.Chain)
                        sequence.Append(UT.To(b.Read, b.Write, (j + 1f) / Width, 1f / Width).SetEase(UE.Linear));
                    else
                    {
                        var slot = _boxes[i * Width + j];
                        sequence.Insert(0, UT.To(slot.Read, slot.Write, 1f, 1f).SetEase(UE.Linear));
                    }
                }
                tween = sequence;
            }
            else
            {
                tween = _work switch
                {
                    Work.Virtual => UT.Float(0, 1, 1, b.Write),
                    Work.Move or Work.EasedMove => Unitween.UnityTweens.DoPosition(b.Transform, Vector3.one, 1f),
                    Work.Fade or Work.Panel => Unitween.UnityTweens.DoAlpha(b.Group, 1f, 1f),
                    _ => UT.To(b.Read, b.Write, 1f, 1f)
                };
                tween.SetEase(_work == Work.EasedMove ? UE.OutQuad : _work == Work.Panel ? UE.InOutSine : UE.Linear);
            }

            tween.SetUpdate(UUpdate.Manual);
            if (_work == Work.Linked) tween.SetLink(b.Transform.gameObject);
            tween.Play();
            if (_work == Work.Await) _tasks[i] = Resume(tween.WaitForStopAsync());
            if (_work == Work.Cancellable) _tasks[i] = Resume(tween.WaitForStopAsync(_lifetime.Token));
            _ut[i] = tween;
        }
    }

    private void CreateDotween()
    {
        for (int i = 0; i < _roots; i++)
        {
            var b = _boxes[i];
            Tween tween;
            if (_work == Work.Chain || _work == Work.Parallel)
            {
                var sequence = DOTween.Sequence();
                for (int j = 0; j < Width; j++)
                {
                    if (_work == Work.Chain)
                        sequence.Append(DOTween.To(b.Getter, b.Setter, (j + 1f) / Width, 1f / Width).SetEase(Ease.Linear));
                    else
                    {
                        var slot = _boxes[i * Width + j];
                        sequence.Insert(0, DOTween.To(slot.Getter, slot.Setter, 1f, 1f).SetEase(Ease.Linear));
                    }
                }
                tween = sequence;
            }
            else
            {
                tween = _work switch
                {
                    Work.Virtual => DOVirtual.Float(0, 1, 1, b.Callback),
                    Work.Move or Work.EasedMove => b.Transform.DOMove(Vector3.one, 1f),
                    Work.Fade or Work.Panel => b.Group.DOFade(1f, 1f),
                    _ => DOTween.To(b.Getter, b.Setter, 1f, 1f)
                };
                tween.SetEase(_work == Work.EasedMove ? Ease.OutQuad : _work == Work.Panel ? Ease.InOutSine : Ease.Linear);
            }

            tween.SetUpdate(UpdateType.Manual);
            if (_work == Work.Linked) tween.SetLink(b.Transform.gameObject);
            if (_work == Work.Await) _tasks[i] = Resume(tween.ToUniTask());
            if (_work == Work.Cancellable) _tasks[i] = Resume(tween.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, _lifetime.Token));
            _dt[i] = tween;
        }
    }
}
