using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Unitween
{
    internal sealed class TimelineMotion : Motion
    {
        private struct Entry
        {
            internal float At, End;
            internal Motion Child;
            internal Action Marker;
        }

        // Все ветки одной шкалы сначала применяют значения. Затем корень в порядке обхода
        // выполняет события и захватывает начала следующих отрезков на этой же отметке.
        private struct Pending
        {
            internal Action Marker;
            internal Motion Child;
            internal float Previous;
            internal bool Complete;
        }

        private Pending[] _pending;
        private int _queued;
        private bool _collecting;

        private Entry[] _entries = new Entry[4];
        private int _count;
        private bool _hasMarkers, _nestedCycles, _startsAtZero;
        internal int LastCycle;
        internal float LastStart { get; private set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Insert(float at, Tween tween)
        {
            var node = tween.Root;
            if (node == null || node == this || node.Clock != null || node.Started || node.PrimeEnd || node.Busy || node.Waiters != null ||
                node.Loops < 0 || !ReferenceEquals(node.Link, null))
                throw new InvalidOperationException("Insert a finite, unplayed tween only once. Link and await the root.");

            Add(at, node.Duration, node, null);
            node.Parent = this;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Add(float at, float length, Motion node, Action callback)
        {
            CheckSeconds(at, nameof(at));
            CheckSeconds(length, nameof(length));
            CheckSeconds(at + length, nameof(length));

            if (_count == _entries.Length) Array.Resize(ref _entries, _count * 2);
            if (callback != null || node?.OnStart != null || node?.OnComplete != null)
            {
                _hasMarkers = true;
                _startsAtZero |= at == 0 && (callback != null || node is { Delay: 0f, OnStart: not null } ||
                    length == 0f && node?.OnComplete != null);
            }
            if (node is TimelineMotion nested)
            {
                _hasMarkers |= nested._hasMarkers;
                _nestedCycles |= nested._nestedCycles || nested.Loops > 1;
                _startsAtZero |= at == 0 && nested.Delay == 0 && nested._startsAtZero;
            }

            int i = _count++;
            while (i > 0 && _entries[i - 1].At > at)
            {
                _entries[i] = _entries[i - 1];
                i--;
            }

            _entries[i] = new Entry { At = at, End = at + length, Child = node, Marker = callback };
            LastStart = at;
            Length = Mathf.Max(Length, at + length);
        }

        internal void Edit(Tween child, float? newTime)
        {
            var node = child.Node;
            if (node == null || node.Parent != this) throw new ArgumentException("Expected a child of this sequence.");
            if (newTime.HasValue)
            {
                CheckSeconds(newTime.Value, nameof(newTime));
                CheckSeconds(newTime.Value + node.Duration, nameof(newTime));
            }
            if (Loops < 0 && (!newTime.HasValue || newTime.Value + node.Duration == 0))
            {
                bool any = false;
                for (int i = 0; i < _count; i++)
                    if (_entries[i].Child != node && _entries[i].End > 0) { any = true; break; }
                if (!any) throw new InvalidOperationException("Infinite sequences require a positive length.");
            }

            int index = 0;
            while (_entries[index].Child != node) index++;
            if (index < _count - 1) Array.Copy(_entries, index + 1, _entries, index, _count - index - 1);
            _entries[--_count] = default;
            LastStart = _count == 0 ? 0f : _entries[_count - 1].At;
            Length = 0;
            for (int i = 0; i < _count; i++) Length = Mathf.Max(Length, _entries[i].End);
            if (newTime.HasValue) Add(newTime.Value, node.Duration, node, null);
            else node.Release();
        }

        private Motion[] _moves;
        private int _moveCount;

        private TimelineMotion Top
        {
            get
            {
                var root = this;
                while (root.Parent != null) root = root.Parent;
                return root;
            }
        }

        // MovePosition откладывает фактическое перемещение до симуляции. Этот список разделяют
        // даже вложенные ветки. Позиции действуют ровно до следующего шага корня.
        internal void RememberMove(Motion move)
        {
            var root = Top;
            root._moves ??= new Motion[4];
            if (root._moveCount > 0 && root._moves[root._moveCount - 1] == move) return;
            if (root._moveCount == root._moves.Length) Array.Resize(ref root._moves, root._moveCount * 2);
            root._moves[root._moveCount++] = move;
        }

        internal bool PreviousMove<TBody, T>(BodyMotion<TBody, T> current, out T position) where TBody : class
        {
            var root = Top;
            for (int i = root._moveCount - 1; i >= 0; i--)
            {
                if (root._moves[i] is not BodyMotion<TBody, T> previous ||
                    !ReferenceEquals(current.Body, previous.Body)) continue;
                position = previous.Requested;
                return true;
            }
            position = default;
            return false;
        }

        private void ClearMoves()
        {
            Array.Clear(_moves, 0, _moveCount);
            _moveCount = 0;
            if (_moves.Length > 256) _moves = null;
        }

        protected override void Apply(float from, float to, bool events, bool enter)
        {
            if (_moveCount > 0) ClearMoves();
            float a = Mathf.Clamp01(from) * Length;
            float b = Mathf.Clamp01(to) * Length;
            if (events && _hasMarkers && a != b)
            {
                // На каждом пересечённом событии синхронизируем все параллельные ветки.
                a = Snap(a);
                b = Snap(b);
                if (enter && _startsAtZero && a == 0 && b > 0)
                {
                    ApplyRange(0, 0, true, true);
                    if (Stopping) return;
                    enter = false;
                }
                while (a != b)
                {
                    float point = NextPoint(a, b);
                    if (Parent == null)
                    {
                        if (_nestedCycles) BeginPasses(a, point);
                        if (Stopping) return;
                        _collecting = true;
                    }
                    ApplyRange(a, point, true, enter);
                    if (Parent == null)
                    {
                        _collecting = false;
                        if (_queued > 0) Flush();
                    }
                    if (point == b || Stopping) return;
                    enter = false;
                    a = point;
                }
            }
            ApplyRange(a, b, events, enter);
        }

        // Разность координат родителя может отличаться от времени метки на несколько единиц округления.
        private float Snap(float time)
        {
            if (time == 0 || time == Length) return time;
            float tolerance = Length * .000004f;
            for (int i = 0; i < _count; i++)
            {
                ref var entry = ref _entries[i];
                if (Mathf.Abs(time - entry.At) <= tolerance) return entry.At;
                if (Mathf.Abs(time - entry.End) <= tolerance) return entry.End;
            }
            return time;
        }

        private float NextPoint(float from, float to)
        {
            bool reverse = to < from;
            for (int i = 0; i < _count; i++)
            {
                ref var entry = ref _entries[i];
                if (reverse ? entry.End <= to || entry.At >= from : entry.End <= from || entry.At >= to) continue;
                if (entry.Marker != null) to = entry.At;
                var child = entry.Child;
                if (child == null) continue;
                if (child.OnComplete != null && Between(entry.End, from, to)) to = entry.End;
                float start = entry.At + child.Delay;
                if (child.OnStart != null && Between(start, from, to)) to = start;
                if (child is not TimelineMotion { _hasMarkers: true } nested) continue;
                if (Between(start, from, to)) to = start;
                if (Between(entry.End, from, to)) to = entry.End;
                if (nested.Length == 0 || from < start || from > entry.End) continue;
                float point = nested.NextNestedPoint(entry.At, from, to);
                if (Between(point, from, to)) to = point;
            }
            return to;
        }

        private static bool Between(float point, float a, float b) =>
            a < b ? point > a && point < b : point < a && point > b;

        private float NextNestedPoint(float offset, float from, float to)
        {
            bool reverse = to < from;
            float a = CycleTime(Local(from, offset, offset + Duration, this));
            int cycle = Cycle(a, !reverse);
            float left = Mathf.Clamp01(a - cycle);
            float right = Mathf.Clamp01(CycleTime(Local(to, offset, offset + Duration, this)) - cycle);
            float start = Snap(Mathf.Clamp01(Progress(cycle, left)) * Length);
            float end = Snap(Mathf.Clamp01(Progress(cycle, right)) * Length);
            if (start != end)
            {
                float cue = NextPoint(start, end);
                if (cue != end)
                {
                    if (Ease == Ease.Linear && CustomEase == null)
                    {
                        right = cue / Length;
                        if (LoopMode == LoopMode.Yoyo && (cycle & 1) != 0) right = 1f - right;
                    }
                    else
                    {
                        // На монотонном отрезке восстанавливаем время события по заданной кривой.
                        for (int i = 0; i < 24; i++)
                        {
                            float mid = (left + right) * .5f;
                            float value = Progress(cycle, mid) * Length;
                            if (end > start ? value < cue : value > cue) left = mid;
                            else right = mid;
                        }
                    }
                    return offset + (Delay + (cycle + right) * Length);
                }
            }
            return offset + (Delay + (reverse ? cycle : cycle + 1) * Length);
        }

        // При Restart первый маркер нового прохода принадлежит левой границе шага.
        // Выполняем его до того, как соседние ветки запишут значения правой границы.
        private void BeginPasses(float a, float b)
        {
            for (int i = 0; i < _count; i++)
            {
                ref var entry = ref _entries[i];
                if (entry.Child is not TimelineMotion { _hasMarkers: true, Started: true } child ||
                    child.Length == 0 || a < entry.At + child.Delay || a > entry.End) continue;

                float from = child.CycleTime(Local(a, entry.At, entry.End, child));
                float to = child.CycleTime(Local(b, entry.At, entry.End, child));
                if (from == to) continue;
                bool forward = from < to;
                int cycle = child.Cycle(from, forward);
                if (child.LoopMode == LoopMode.Restart && child.LastCycle != cycle)
                {
                    child.LastCycle = cycle;
                    float position = forward ? 0f : 1f;
                    child.Apply(1f - position, position, false, false);
                    if (Stopping) return;
                    child.Apply(position, position, true, true);
                    if (Stopping) return;
                }
                if (!child._nestedCycles) continue;
                float start = Mathf.Clamp01(child.Progress(cycle, from - cycle)) * child.Length;
                float end = Mathf.Clamp01(child.Progress(cycle, to - cycle)) * child.Length;
                child.BeginPasses(start, end);
                if (Stopping) return;
            }
        }

        private bool Queue(Pending item)
        {
            var root = Top;
            if (!root._collecting) return false;
            root._pending ??= new Pending[4];
            if (root._queued == root._pending.Length) Array.Resize(ref root._pending, root._queued * 2);
            root._pending[root._queued++] = item;
            return true;
        }

        private void Flush()
        {
            for (int i = 0; i < _queued && !Stopping; i++)
            {
                ref var item = ref _pending[i];
                if (item.Child != null)
                {
                    item.Child.Sample(item.Previous, item.Child.Elapsed, !SuppressCallbacks, true);
                    if (item.Complete && !Stopping && !SuppressCallbacks) item.Child.OnComplete?.Invoke();
                }
                else if (!SuppressCallbacks) item.Marker();
            }
            Array.Clear(_pending, 0, _queued);
            _queued = 0;
        }

        private void ApplyRange(float a, float b, bool events, bool enter)
        {
            bool reverse = b < a;
            // Направление важно для стыка двух отрезков одного свойства и для перехода через несколько маркеров.
            int step = reverse ? -1 : 1;
            for (int i = reverse ? _count - 1 : 0; (uint)i < (uint)_count; i += step)
            {
                ref var entry = ref _entries[i];
                if (!reverse && entry.At > b) break;
                if (reverse ? entry.End < b || entry.At > a : entry.End < a) continue;

                bool crossed = reverse ? entry.At < a && entry.At >= b : entry.At > a && entry.At <= b;
                if (enter && a == entry.At) crossed = true;
                var child = entry.Child;
                if (child == null)
                {
                    if (events && crossed && entry.Marker != null && !SuppressCallbacks &&
                        (enter && a == entry.At || !Queue(new Pending { Marker = entry.Marker }))) entry.Marker();
                }
                else
                {
                    if (!reverse && !enter && entry.End == a && a < b && child.Started) continue;
                    if (entry.End == entry.At && !crossed && child.Started) continue;

                    if (child.Started && events && !enter && a > entry.At && a < entry.End && b > entry.At &&
                        b < entry.End && child.Loops == 1 && child.Delay == 0)
                    {
                        child.Elapsed = b - entry.At;
                        child.SampleStep(a - entry.At, child.Elapsed);
                        if (Stopping) break;
                        continue;
                    }
                    float previous = Local(a, entry.At, entry.End, child);
                    float current = Local(b, entry.At, entry.End, child);
                    child.Elapsed = current;
                    bool start = !reverse && crossed || reverse && a > entry.End && b <= entry.End;
                    bool complete = events && !reverse && child.OnComplete != null && b >= entry.End &&
                        (a < entry.End || start || enter);
                    if (events && a != b &&
                        (reverse ? a > entry.End && b == entry.End : current == child.Delay && (previous < child.Delay || crossed)) &&
                        Queue(new Pending { Child = child, Previous = previous, Complete = complete })) continue;
                    child.Sample(previous, current, events, start || enter);
                    if (complete && !Stopping && !SuppressCallbacks &&
                        !Queue(new Pending { Marker = child.OnComplete })) child.OnComplete();
                }

                if (Stopping) return;
            }
        }

        private static float Local(float time, float start, float end, Motion child)
        {
            if (time >= end) return child.Duration;
            if (time <= start) return 0f;
            if (Mathf.Approximately(time, start + child.Delay)) return child.Delay;
            float local = time - start;
            if (child.Loops > 1 && child.Length > 0)
            {
                float cycle = Mathf.Round((local - child.Delay) / child.Length);
                float point = child.Delay + cycle * child.Length;
                if (Mathf.Approximately(time, start + point)) return point;
            }
            return local;
        }

        protected override void Recycle()
        {
            for (int i = 0; i < _count; i++) _entries[i].Child?.Release();
            if (_entries.Length > 256) _entries = new Entry[4];
            else Array.Clear(_entries, 0, _count);
            _count = 0;
            if (_moveCount > 0) ClearMoves();
            if (_queued > 0) Array.Clear(_pending, 0, _queued);
            if (_pending?.Length > 256) _pending = null;
            _queued = 0;
            _collecting = false;
            _hasMarkers = _nestedCycles = _startsAtZero = false;
            LastStart = 0;
            LastCycle = 0;
            Pool<TimelineMotion>.Return(this);
        }
    }
}
