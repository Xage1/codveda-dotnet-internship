# Resilient Transaction Processor

Level 1 Task 3: Exception Handling and Debugging. Educational .NET 9 simulation, not a real payment system.

## Verification

From this task directory:

```powershell
dotnet build ./TransactionProcessor/TransactionProcessor.csproj -c Release
dotnet run --project ./TransactionProcessor/TransactionProcessor.csproj -c Release --no-build -- --verify-all
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./docs/console-acceptance-tests.ps1
```

Check exit codes after each command. Acceptance tests build Debug. Existing committed evidence in [console acceptance results](docs/console-acceptance-results.txt) records 28/28 passes. Earlier developer-reported domain, infrastructure and engine checks total 73 passes. No fresh execution in this automation run; Release verification remains pending.

## Architecture

Console -> account and transaction services -> in-memory repositories. Transaction service validates accounts and references, retries safe pre-execution operations, applies balance changes, compensates completed mutations in reverse order on failure, and logs through Serilog. The finally block resets failure simulation.

## Debugging

Open repository root in VS Code and select Task 3 - Interactive. Set breakpoints in Services/TransactionService.cs on transfer debit, AfterDebit, compensating source credit and MarkRolledBack. In a fresh seeded session select option 13, confirm, then option 7 and transfer KES 10000 from ACC001 to ACC002 with a unique reference. Watch transaction.Status, transaction.Attempts, source.Balance, destination.Balance, sourceDebited and destinationCredited. Expected source balance 50000 -> 40000 -> 50000; destination remains 20000; final status RolledBack. These are expected, not observed debugger results. For retry inspection configure two transient failures via option 12 and execute a valid transfer; expect success on attempt three.

## Limitations and next steps

Single-threaded in-memory simulation; compensation is not durable database atomicity and does not restore timestamps. Retry delays block the thread. Duplicate rejection result can differ from the original object's status in the final log. Runtime logs are under the executable logs directory. Preserve existing VS Code profiles. Next: run Release verification, capture manual debugger evidence, review draft PR. No application source changes in this increment.
