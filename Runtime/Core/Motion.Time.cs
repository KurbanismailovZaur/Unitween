using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Unitween
{
    internal abstract partial class Motion
    {
        internal bool Stopping => _kill || (Parent != null && Parent.Stopping);

        internal bool SuppressCallbacks => _complete && !_markers || Parent != null && Parent.SuppressCallbacks;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SampleStep(float previous, float time)
        {
            if (Ease == Ease.Linear && CustomEase == null)
                Apply(previous / Length, time / Length, true, false);
            else if (Ease == Ease.OutQuad && CustomEase == null)
            {
                float t = time / Length;
                float s = previous / Length;
                Apply(s * (2f - s), t * (2f - t), true, false);
            }
            else if (Ease == Ease.InOutSine && CustomEase == null)
            {
                float start = this is TimelineMotion ? Remap(previous / Length) : 0f;
                Apply(start, (1f - (float)Math.Cos(Math.PI * time / Length)) * .5f, true, false);
            }
            else Apply(this is TimelineMotion ? Remap(previous / Length) : 0f, Remap(time / Length), true, false);
        }

        // previous и time включают начальную задержку. Для дочернего элемента время задаёт родитель.
        internal void Sample(float previous, float time, bool events, bool enter)
        {
            if (Started && events && !enter && Loops == 1 && Delay == 0 && Length > 0)
            {
                SampleStep(previous, time);
                return;
            }
            if (time < Delay && previous < Delay) return;
            if (!Started || previous < Delay || enter && Parent != null && previous == 0f && Delay == 0f)
            {
                Started = true;
                enter = true;
                if (events && OnStart != null && !SuppressCallbacks) OnStart();
                if (Stopping) return;
            }

            if (Length == 0f)
            {
                Apply(0, 1, events, enter);
                return;
            }

            if (Loops == 1)
            {
                float start = this is TimelineMotion ? Remap(SingleTime(previous)) : 0f;
                Apply(start, Remap(SingleTime(time)), events, enter);
                return;
            }

            float from = CycleTime(previous);
            float to = CycleTime(time);
            bool reverse = to < from;
            int first = Cycle(from, !reverse);
            int last = Cycle(to, reverse);
            if (reverse ? first < last : first > last) first = last;
            if (from == to) first = last;
            if (this is not TimelineMotion sequence)
            {
                Apply(0, Progress(last, to - last), events, enter);
                return;
            }

            // Одна и та же граница принадлежит закончившемуся проходу до начала следующего.
            int step = reverse ? -1 : 1;
            for (int i = first; ; i += step)
            {
                float start = i == first ? from - i : reverse ? 1f : 0f;
                float end = i == last ? to - i : reverse ? 0f : 1f;
                bool reset = i != sequence.LastCycle && LoopMode == LoopMode.Restart;
                if (reset)
                {
                    Apply(reverse ? 0f : 1f, reverse ? 1f : 0f, false, false);
                    if (Stopping) break;
                }
                sequence.LastCycle = i;
                Apply(Progress(i, start), Progress(i, end), events, enter || reset);
                if (i == last || Stopping) break;
                // При тихом переходе достаточно захватить начало и вычислить последний проход.
                if (!events)
                {
                    bool needsReturn = LoopMode == LoopMode.Yoyo && ((last - i) & 1) == 0;
                    i = last - (needsReturn ? 2 : 1) * step;
                }
                enter = false;
            }
        }

        private float SingleTime(float time) =>
            Delay == 0f ? time / Length : time >= Duration ? 1f : Mathf.Max(0f, time - Delay) / Length;

        protected float CycleTime(float time)
        {
            if (time <= Delay) return 0f;
            if (Loops > 0 && time >= Duration) return Loops;
            float t = (time - Delay) / Length;
            float nearest = Mathf.Round(t);
            return Mathf.Approximately(time, Delay + nearest * Length) ? nearest : t;
        }

        protected int Cycle(float units, bool right)
        {
            int index = right ? Mathf.FloorToInt(units) : Mathf.CeilToInt(units) - 1;
            return Mathf.Clamp(index, 0, Loops < 0 ? int.MaxValue : Loops - 1);
        }

        protected float Progress(int loop, float t)
        {
            t = Mathf.Clamp01(t);
            if (LoopMode == LoopMode.Yoyo && (loop & 1) == 1) t = 1f - t;
            return Remap(t) + (LoopMode == LoopMode.Incremental ? loop : 0);
        }

        private float Remap(float t)
        {
            t = Mathf.Clamp01(t);
            if (CustomEase != null) return CustomEase(t);
            if (Ease == Ease.Linear) return t;
            if (Ease == Ease.OutQuad) return t * (2f - t);
            if (Ease == Ease.OutBack)
            {
                float v = t - 1f;
                return 1f + v * v * ((Overshoot + 1f) * v + Overshoot);
            }
            if (Ease == Ease.InBack) return t * t * ((Overshoot + 1f) * t - Overshoot);
            return Easing.Evaluate(Ease, t);
        }

        protected abstract void Apply(float from, float to, bool events, bool enter);
    }
}
