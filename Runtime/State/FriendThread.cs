using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace RiseOn.Friend {
    internal static class FriendThread {
        private static SynchronizationContext context;
        private static int thread;
        internal static void Capture() {
            context = SynchronizationContext.Current ?? throw new InvalidOperationException("Friend requires Unity's main thread context.");
            thread = Environment.CurrentManagedThreadId;
        }
        internal static bool IsMain => thread == Environment.CurrentManagedThreadId;
        internal static void Post(Action action) {
            if (IsMain) { action(); return; }
            var target = context ?? throw new InvalidOperationException("Friend main thread has not been captured.");
            target.Post(_ => action(), null);
        }
        // Canceling the token ends only this wait; the native request goes on.
        internal static async UniTask<T> Wait<T>(Task<T> task, CancellationToken token) {
            if (!token.CanBeCanceled) return await task;
            var canceled = new TaskCompletionSource<bool>();
            using (token.Register(() => Post(() => canceled.TrySetResult(true)))) {
                if (await Task.WhenAny(task, canceled.Task) != task) throw new OperationCanceledException(token);
                return await task;
            }
        }
    }
}