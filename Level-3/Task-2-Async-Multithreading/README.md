# Concurrency lab — Level 3 Task 2

Run with .NET 8 SDK: `dotnet run --project ConcurrencyLab.csproj -c Release`.

Executable assertions cover async composition, TPL atomic increments, ThreadPool dispatch, BackgroundWorker completion, a forced lost update, bounded circular-wait simulation and ordered semaphore acquisition. No database or network is needed. The circular wait is intentionally simulated without hanging the process. A failed assertion exits nonzero.

Status: initial implementation, not yet independently built or executed. Original assignment wording remains unverified; coverage follows the supplied task brief. Further cancellation, fault propagation and CI coverage remain pending.
