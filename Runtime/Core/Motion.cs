using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Unitween
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal abstract partial class Motion
    {
        internal static ulong LastId;
        internal ulong Id, Registration;
        internal Scheduler Clock;
        internal TweenUpdate Update;
        internal bool PrimeEnd;
        internal int Index;
        internal Motion Next;
        internal TimelineMotion Parent;
        internal Waiter Waiters;
        internal object Target;
        internal GameObject Link;
        internal LinkMode LinkMode;
        internal bool Unscaled, Playing, Ended, Backward, AutoKill, Started;
        internal float Speed, Delay, Length, Elapsed;
        internal int Loops;
        internal LoopMode LoopMode;
        internal Ease Ease;
        internal float Overshoot;
        internal Func<float, float> CustomEase;
        internal Action OnStart, OnComplete, OnKill;
        internal bool Busy;
        private bool _kill, _complete, _markers;

        internal float Duration => Loops < 0 ? float.PositiveInfinity : Delay + Length * Loops;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void CheckSeconds(float value, string name)
        {
            if (!(value >= 0 && value <= float.MaxValue)) throw new ArgumentOutOfRangeException(name);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Initialize(float duration)
        {
            Id = ++LastId;
            Length = duration;
            Elapsed = Delay = 0;
            Speed = Loops = 1;
            Ease = Ease.OutQuad;
            Overshoot = 1.70158f;
            LoopMode = LoopMode.Restart;
            AutoKill = true;
            Playing = PrimeEnd = false;
            Update = TweenUpdate.Update;
            Unscaled = Ended = Backward = Started = Busy = _kill = _complete = _markers = false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Tick(float seconds)
        {
            if (!ReferenceEquals(Link, null) && !CanTick()) return;
            if (!Playing || (seconds == 0f && Length != 0f) || Speed == 0f) return;
            if (PrimeEnd)
            {
                ulong run = Id;
                PrimeBackwards();
                if (Id != run || !Playing || Ended) return;
            }
            float time = Elapsed + (Backward ? -seconds : seconds) * Speed;
            // Между границами обычному твину достаточно одного вычисления, без повторного обхода фаз.
            if (Started && Loops == 1 && Delay == 0 && time > 0 && time < Length)
            {
                float old = Elapsed;
                Elapsed = time;
                Busy = true;
                SampleStep(old, time);
                Busy = false;
                if (_kill) Finish(false, null);
                else if (_complete) { _complete = false; Complete(_markers); }
                return;
            }

            float duration = Duration;
            bool finish = Backward ? time <= 0 : time >= duration;
            Advance(finish ? (Backward ? 0f : duration) : time, true, finish);
        }

        internal void PrimeBackwards()
        {
            ulong run = Id;
            Seek(Duration, false);
            if (Id == run && !Ended) Started = false;
        }

        internal bool CanTick()
        {
            if (!Link) { Kill(false); return false; }
            if (LinkMode == LinkMode.KillOnDestroy || Link.activeInHierarchy) return true;
            if (LinkMode == LinkMode.KillOnDisable) Kill(false);
            return false;
        }

        internal void Seek(float time, bool markers)
        {
            CheckSeconds(time, nameof(time));
            if (Busy) throw new InvalidOperationException("Cannot seek from inside the same tween.");
            PrimeEnd = Ended = false;
            Advance(Mathf.Min(time, Duration), markers, false);
        }

        internal void Restart(bool backwards)
        {
            if (Busy) throw new InvalidOperationException("Cannot restart inside a setter.");
            if (backwards && Loops < 0) throw new InvalidOperationException("An infinite tween has no end.");
            ulong run = Id;
            if (Started || Elapsed != 0f) Seek(0f, false);
            if (Id != run) return;
            Started = Ended = false;
            Backward = backwards;
            Playing = false;
            Elapsed = 0f;
            PrimeEnd = backwards;
        }

        internal void Complete(bool markers)
        {
            if (Ended || _kill || Id == 0) return;
            if (Loops < 0) { Kill(false); return; }
            if (Busy) { _complete = true; _markers = markers; return; }
            Advance(Duration, markers, true);
        }

        internal void Kill(bool complete)
        {
            if (_kill || Id == 0) return;
            if (complete && !Ended && Loops > 0)
            {
                AutoKill = true;
                Complete(false);
                return;
            }
            if (Busy) { _kill = true; return; }
            if (Waiters == null)
            {
                Clock?.Remove(this);
                Release();
            }
            else Finish(false, null);
        }

        private void Advance(float time, bool events, bool finish)
        {
            Busy = true;
            float previous = Elapsed;
            Elapsed = time;
            try
            {
                Sample(previous, time, events, !Started);
                if (_complete && !_kill && !finish)
                {
                    Elapsed = Duration;
                    Sample(time, Elapsed, _markers, false);
                    finish = true;
                }
            }
            catch (Exception exception)
            {
                Busy = false;
                Fail(exception);
                return;
            }
            Busy = _complete = false;
            if (_kill || finish) Finish(!_kill, null);
        }

        internal void Fail(Exception error)
        {
            Busy = false;
            Finish(false, error);
        }

        private void Finish(bool completed, Exception error)
        {
            var waiters = Waiters;
            Waiters = null;
            Playing = false;
            Ended = completed;
            bool release = !completed || AutoKill;
            if (release)
            {
                Clock?.Remove(this);
                Id = 0;
            }

            if (completed)
            {
                try { OnComplete?.Invoke(); }
                catch (Exception exception) { error = exception; }
            }
            if (release) Release();
            if (error != null && waiters == null) Debug.LogException(error);
            if (waiters != null) Waiter.ResolveAll(waiters, completed, error);
        }

        internal void Release()
        {
            Id = 0;
            if (Parent != null) Parent = null;
            if (OnKill != null)
            {
                try { OnKill(); }
                catch (Exception exception) { Debug.LogException(exception); }
                OnKill = null;
            }
            if (Target != null) Target = null;
            if (!ReferenceEquals(Link, null)) Link = null;
            if (CustomEase != null) CustomEase = null;
            if (OnStart != null) OnStart = null;
            if (OnComplete != null) OnComplete = null;
            Recycle();
        }

        protected abstract void Recycle();
    }
}
