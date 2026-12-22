using System;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unitween
{
    // Один элемент PlayerLoop на активную фазу. Сами анимации в UniTask не регистрируются.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal sealed class Scheduler : IPlayerLoopItem
    {
        private static readonly Scheduler[] Clocks =
        {
            new(PlayerLoopTiming.Update),
            new(PlayerLoopTiming.LastPreLateUpdate),
            new(PlayerLoopTiming.FixedUpdate),
            new(null)
        };

        private readonly PlayerLoopTiming? _timing;
        private Motion[] _items = new Motion[64];
        private int _length;
        private bool _registered;
        private int _depth;
        private int _holes;

        private static ulong _lastRegistration;
        internal static int Count { get; private set; }

        private Scheduler(PlayerLoopTiming? timing) => _timing = timing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (var clock in Clocks)
            {
                clock.Stop(null, false);
                clock._registered = false;
            }
            Application.quitting -= Shutdown;
            Application.quitting += Shutdown;
        }

        private static void Shutdown() => StopAll(null, false);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Register(Motion motion)
        {
            var clock = Clocks[(int)motion.Update];
            if (!clock._registered && clock._timing.HasValue) clock.EnsureDriver();
            motion.Registration = ++_lastRegistration;
            clock.Add(motion);
        }

        private void EnsureDriver()
        {
            if (!_timing.HasValue || !Application.isPlaying) return;
            PlayerLoopHelper.AddAction(_timing.Value, this);
            _registered = true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Schedule(Motion motion, TweenUpdate update)
        {
            if ((uint)update >= (uint)Clocks.Length) throw new ArgumentOutOfRangeException(nameof(update));
            motion.Update = update;
            if (motion.Clock == null) return;
            var clock = Clocks[(int)update];
            if (clock == motion.Clock) return;
            if (!clock._registered && clock._timing.HasValue) clock.EnsureDriver();

            var old = motion.Clock;
            if (old._depth == 0 && motion.Index == old._length - 1)
            {
                old._items[--old._length] = null;
                Count--;
            }
            else old.Remove(motion);
            clock.Add(motion);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Add(Motion motion)
        {
            if (_length == _items.Length) Array.Resize(ref _items, _length * 2);
            motion.Index = _length;
            motion.Clock = this;
            _items[_length++] = motion;
            Count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Remove(Motion motion)
        {
            int index = motion.Index;
            _items[index] = null;
            motion.Clock = null;
            Count--;
            // Во время обхода не сдвигаем элементы: колбэк может убрать соседа и добавить новый твин.
            if (_depth == 0 && index == _length - 1)
            {
                _length--;
                while (_length > 0 && _items[_length - 1] == null) { _length--; _holes--; }
            }
            else
            {
                _holes++;
                if (_depth == 0 && _holes > 64 && _holes * 2 >= _length) Compact();
            }
        }

        private void Compact()
        {
            if (_holes == 0) return;
            int write = 0;
            for (int i = 0; i < _length; i++)
            {
                var item = _items[i];
                if (item == null) continue;
                _items[write] = item;
                item.Index = write++;
            }
            Array.Clear(_items, write, _length - write);
            _length = write;
            _holes = 0;
        }

        public bool MoveNext()
        {
            if (_timing == PlayerLoopTiming.FixedUpdate) Tick(Time.fixedDeltaTime, Time.fixedUnscaledDeltaTime);
            else Tick(Time.deltaTime, Time.unscaledDeltaTime);
            return _registered = _length != 0;
        }

        internal static void Manual(float scaled, float unscaled)
        {
            Motion.CheckSeconds(scaled, nameof(scaled));
            Motion.CheckSeconds(unscaled, nameof(unscaled));
            Clocks[(int)TweenUpdate.Manual].Tick(scaled, unscaled);
        }

        private void Tick(float scaled, float unscaled)
        {
            if (_depth != 0) throw new InvalidOperationException("Cannot recursively update the same clock.");
            _depth++;
            try
            {
                int end = _length;
                for (int i = 0; i < end; i++)
                {
                    var item = _items[i];
                    if (item == null) continue;
                    try { item.Tick(item.Unscaled ? unscaled : scaled); }
                    catch (Exception exception) { item.Fail(exception); }
                }
            }
            finally
            {
                _depth--;
                Compact();
            }
        }

        internal static int StopAll(object target, bool complete)
        {
            int count = 0;
            // Обработчик может запустить ранее созданный корень на других часах.
            ulong last = _lastRegistration;
            foreach (var clock in Clocks) count += clock.Stop(target, complete, last);
            return count;
        }

        private int Stop(object target, bool complete, ulong last = ulong.MaxValue)
        {
            int count = 0;
            _depth++;
            try
            {
                int end = _length;
                for (int i = 0; i < end; i++)
                {
                    var item = _items[i];
                    if (item == null || item.Registration > last || target != null && !ReferenceEquals(target, item.Target)) continue;
                    count++;
                    item.Kill(complete);
                }
            }
            finally
            {
                if (--_depth == 0) Compact();
            }
            return count;
        }
    }

    // Конкретный тип хранит только очищенные экземпляры. Вложенные анимации возвращает их родитель.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class Pool<T> where T : Motion, new()
    {
        private static T _first;
        private static int _count;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static T Rent(float duration)
        {
            Motion.CheckSeconds(duration, nameof(duration));
            T item = _first;
            if (item == null) item = new T();
            else
            {
                _first = (T)item.Next;
                item.Next = null;
                _count--;
            }
            item.Initialize(duration);
            return item;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Return(T item)
        {
            if (_count >= 16384) return;
            item.Next = _first;
            _first = item;
            _count++;
        }
    }
}
