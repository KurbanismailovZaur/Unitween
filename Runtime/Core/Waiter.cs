using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Unitween
{
    // У каждого вызова WaitAsync свой источник. Отмена одного наблюдателя может оставить остальных в игре.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal sealed class Waiter : IUniTaskSource, ITaskPoolNode<Waiter>
    {
        private static TaskPool<Waiter> _pool;
        private static readonly Action<object> OnCanceled = state => ((Waiter)state).RequestCancellation();

        private Action _cancelOnMain;
        private Motion _owner;
        private UniTaskCompletionSourceCore<AsyncUnit> _source;
        private Waiter _next;
        private CancellationToken _token;
        private CancellationTokenRegistration _registration;
        private CancelMode _mode;
        private bool _acceptKill;
        private bool _canceled;
        public ref Waiter NextNode => ref _next;

        internal static UniTask Add(Motion owner, bool acceptKill, CancelMode mode, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                if (mode == CancelMode.Kill) owner.Kill(false);
                else if (mode == CancelMode.Complete) owner.Complete(false);
                else if (mode == CancelMode.CompleteWithCallbacks) owner.Complete(true);
                return UniTask.FromCanceled(token);
            }
            if (!_pool.TryPop(out var item)) item = new Waiter();
            item._owner = owner;
            short version = item._source.Version;
            var task = new UniTask(item, version);
            item._next = owner.Waiters;
            owner.Waiters = item;
            item._token = token;
            item._mode = mode;
            item._acceptKill = acceptKill;
            if (token.CanBeCanceled)
            {
                // Register может синхронно вызвать обработчик, если отмена пришла после первой проверки.
                var reg = token.RegisterWithoutCaptureExecutionContext(OnCanceled, item);
                if (item._source.Version == version && item._owner == owner && item._token == token) item._registration = reg;
                else reg.Dispose();
            }
            return task;
        }

        private void RequestCancellation()
        {
            if (PlayerLoopHelper.IsMainThread) Cancel();
            else PlayerLoopHelper.AddContinuation(PlayerLoopTiming.Update, _cancelOnMain ??= Cancel);
        }

        private void Cancel()
        {
            var owner = _owner;
            if (owner == null || !_token.IsCancellationRequested) return;
            ref var cursor = ref owner.Waiters;
            while (cursor != null && cursor != this) cursor = ref cursor._next;
            if (cursor == null) return;
            cursor = _next;
            _next = null;
            if (_mode == CancelMode.Kill) owner.Kill(false);
            else if (_mode == CancelMode.Complete) owner.Complete(false);
            else if (_mode == CancelMode.CompleteWithCallbacks) owner.Complete(true);
            Resolve(false, null);
        }

        internal static void ResolveAll(Waiter first, bool success, Exception error)
        {
            while (first != null)
            {
                var next = first._next;
                first.Resolve(success, error);
                first = next;
            }
        }

        private void Resolve(bool success, Exception error)
        {
            _registration.Dispose();
            _registration = default;
            _owner = null;
            _next = null;
            _canceled = error == null && (_token.IsCancellationRequested || !success && !_acceptKill);

            // UniTask выполняет продолжение синхронно. Сам узел уже мог перейти к другому запуску.
            try
            {
                if (error != null) _source.TrySetException(error);
                else _source.TrySetResult(AsyncUnit.Default);
            }
            catch (Exception exception) { UnityEngine.Debug.LogException(exception); }
        }

        // Не создаём OperationCanceledException, когда вызывающий код проверяет статус
        // через SuppressCancellationThrow. Обычный await получает отмену с исходным токеном.
        private UniTaskStatus Status(UniTaskStatus status) =>
            status == UniTaskStatus.Succeeded && _canceled ? UniTaskStatus.Canceled : status;

        public UniTaskStatus GetStatus(short token) => Status(_source.GetStatus(token));
        public UniTaskStatus UnsafeGetStatus() => Status(_source.UnsafeGetStatus());

        public void OnCompleted(Action<object> continuation, object state, short token) =>
            _source.OnCompleted(continuation, state, token);

        public void GetResult(short token)
        {
            if (_source.GetStatus(token) == UniTaskStatus.Pending)
                throw new InvalidOperationException("The tween is still running.");
            try
            {
                _source.GetResult(token);
                if (_canceled)
                    throw new OperationCanceledException(_token.IsCancellationRequested ? _token : new CancellationToken(true));
            }
            finally
            {
                _token = default;
                _canceled = false;
                _source.Reset();
                if (_pool.Size < 8192) _pool.TryPush(this);
            }
        }
    }
}
