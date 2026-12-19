using System.ComponentModel;
using System.Threading;

static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
    Console.WriteLine($"PASS: {name}");
}

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
var ct = deadline.Token;
async Task<int> ReadAsync(int n) { await Task.Delay(10, ct); return n; }
Check((await Task.WhenAll(ReadAsync(2), ReadAsync(3))).Sum() == 5, "async composition");
int counter = 0;
Parallel.For(0, 10000, _ => Interlocked.Increment(ref counter));
Check(counter == 10000, "TPL atomic increments");

var pool = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
ThreadPool.QueueUserWorkItem(_ => pool.TrySetResult(Thread.CurrentThread.IsThreadPoolThread));
Check(await pool.Task.WaitAsync(ct), "ThreadPool dispatch");

using var worker = new BackgroundWorker();
var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
worker.DoWork += (_, e) => e.Result = 42;
worker.RunWorkerCompleted += (_, e) =>
{
    if (e.Error is not null) completion.TrySetException(e.Error);
    else if (e.Cancelled) completion.TrySetCanceled();
    else completion.TrySetResult((int)e.Result!);
};
worker.RunWorkerAsync();
Check(await completion.Task.WaitAsync(ct) == 42, "BackgroundWorker completion");

// Force two logical operations to read the same value before either writes.
int unsafeCounter = 0;
var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
int readers = 0;
async Task LostUpdate()
{
    int snapshot = unsafeCounter;
    if (Interlocked.Increment(ref readers) == 2) release.TrySetResult();
    await release.Task.WaitAsync(ct);
    unsafeCounter = snapshot + 1;
}
await Task.WhenAll(LostUpdate(), LostUpdate());
Check(unsafeCounter == 1, "deterministic lost update demonstration");

// Model circular wait with two held semaphores; cancellation breaks the cycle.
using var a = new SemaphoreSlim(1);
using var b = new SemaphoreSlim(1);
await a.WaitAsync(ct);
await b.WaitAsync(ct);
try
{
    using var cycle = CancellationTokenSource.CreateLinkedTokenSource(ct);
    var left = b.WaitAsync(cycle.Token);
    var right = a.WaitAsync(cycle.Token);
    Check(!left.IsCompleted && !right.IsCompleted, "circular wait detected");
    cycle.Cancel();
    try { await Task.WhenAll(left, right); throw new InvalidOperationException("Expected cancellation"); }
    catch (OperationCanceledException) { Console.WriteLine("PASS: circular wait cancelled"); }
}
finally { a.Release(); b.Release(); }
async Task Ordered()
{
    await a.WaitAsync(ct);
    try
    {
        await b.WaitAsync(ct);
        try { await Task.Yield(); }
        finally { b.Release(); }
    }
    finally { a.Release(); }
}
await Task.WhenAll(Ordered(), Ordered());
Check(a.CurrentCount == 1 && b.CurrentCount == 1, "consistent lock ordering");
