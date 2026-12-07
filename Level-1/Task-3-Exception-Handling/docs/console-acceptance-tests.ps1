$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "..\TransactionProcessor\TransactionProcessor.csproj"

$script:passed = 0
$script:failed = 0

function Invoke-ConsoleTest {
    param(
        [Parameter(Mandatory)]
        [string]$Name,

        [Parameter(Mandatory)]
        [AllowEmptyString()]
        [string[]]$Inputs,

        [string[]]$Expected = @(),

        [string[]]$Forbidden = @(),

        [string[]]$Patterns = @(),

        [string]$Mode = "--interactive"
    )

    try {
        # Write complete input lines directly to the child process.
        # Avoid native PowerShell pipeline buffering and preserve blank lines.
        $text = ""
        $dll = Join-Path (Split-Path $project) "bin\Debug\net9.0\TransactionProcessor.dll"
        $start = New-Object System.Diagnostics.ProcessStartInfo
        $start.FileName = (Get-Command dotnet -CommandType Application).Source
        $start.Arguments = '"' + $dll + '" ' + $Mode
        $start.UseShellExecute = $false
        $start.RedirectStandardInput = $true
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        $process = [System.Diagnostics.Process]::Start($start)
        try {
            $stdout = $process.StandardOutput.ReadToEndAsync()
            $stderr = $process.StandardError.ReadToEndAsync()
            # Write BOM-free ASCII-compatible UTF-8 bytes. Windows PowerShell
            # can otherwise emit an encoding preamble before the first menu choice.
            $payload = ($Inputs -join "`r`n") + "`r`n"
            $bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($payload)
            $stdin = $process.StandardInput.BaseStream
            $stdin.Write($bytes, 0, $bytes.Length)
            $stdin.Flush()
            $stdin.Close()
            if (-not $process.WaitForExit(30000)) {
                $process.Kill()
                throw "Console test timed out."
            }
            $exitCode = $process.ExitCode
            $text = $stdout.GetAwaiter().GetResult() + "`n" + $stderr.GetAwaiter().GetResult()
        }
        finally {
            $process.Dispose()
        }

        if ($exitCode -ne 0) {
            throw "Unexpected exit code: $exitCode"
        }

        foreach ($value in $Expected) {
            if (-not $text.Contains($value)) {
                throw "Missing expected output: $value"
            }
        }

        foreach ($value in $Forbidden) {
            if ($text.Contains($value)) {
                throw "Forbidden output detected: $value"
            }
        }

        foreach ($pattern in $Patterns) {
            if ($text -notmatch $pattern) {
                throw "Expected pattern missing: $pattern"
            }
        }

        $script:passed++

        Write-Host "[PASS] $Name" -ForegroundColor Green
    }
    catch {
        $script:failed++

        Write-Host "[FAIL] $Name" -ForegroundColor Red
        Write-Host $_.Exception.Message -ForegroundColor Yellow

        Write-Host "`nApplication output:"
        Write-Host $text
    }
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host " TRANSACTION CONSOLE ACCEPTANCE TESTS"
Write-Host "========================================" -ForegroundColor Cyan

Write-Host "`nBuilding project..."

dotnet build $project

if ($LASTEXITCODE -ne 0) {
    throw "Build failed. Acceptance tests cancelled."
}

Invoke-ConsoleTest `
    -Name "01 - Seeded account initialization" `
    -Inputs @("2", "11", "0") `
    -Expected @(
        "Total accounts: 3",
        "Combined balance: KES 80,000.00",
        "Total transactions: 0"
    )

Invoke-ConsoleTest `
    -Name "02 - Empty application initialization" `
    -Mode "--empty" `
    -Inputs @("2", "11", "0") `
    -Expected @(
        "No accounts available.",
        "Total accounts: 0",
        "Combined balance: KES 0.00"
    )

Invoke-ConsoleTest `
    -Name "03 - Create account" `
    -Inputs @(
        "1", "ACC004", "Test Account", "5000",
        "11", "0"
    ) `
    -Expected @(
        "Account created successfully.",
        "Total accounts: 4",
        "Combined balance: KES 85,000.00"
    )

Invoke-ConsoleTest `
    -Name "04 - Reject duplicate account" `
    -Inputs @(
        "1", "ACC001", "Duplicate Account", "5000",
        "11", "0"
    ) `
    -Expected @(
        "Invalid operation.",
        "Total accounts: 3",
        "Combined balance: KES 80,000.00"
    ) `
    -Forbidden @("Account created successfully.")

Invoke-ConsoleTest `
    -Name "05 - Case-insensitive account search" `
    -Inputs @("3", "acc001", "0") `
    -Expected @(
        "Account number: ACC001",
        "Balance: KES 50,000.00",
        "Status: Active"
    )

Invoke-ConsoleTest `
    -Name "06 - Missing account rejection" `
    -Inputs @("3", "UNKNOWN", "0") `
    -Expected @(
        "Account 'UNKNOWN' was not found.",
        "Thank you for using Transaction Processor."
    )

Invoke-ConsoleTest `
    -Name "07 - Deactivate account" `
    -Inputs @("4", "ACC001", "y", "11", "0") `
    -Expected @(
        "Account status updated successfully.",
        "Status: Inactive",
        "Inactive accounts: 1",
        "Active accounts: 2"
    )

Invoke-ConsoleTest `
    -Name "08 - Reactivate account" `
    -Inputs @(
        "4", "ACC001", "y",
        "4", "ACC001", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Inactive",
        "Status: Active",
        "Active accounts: 3",
        "Inactive accounts: 0"
    )

Invoke-ConsoleTest `
    -Name "09 - Successful deposit" `
    -Inputs @(
        "5", "ACC001", "10000",
        "TEST-D001", "Deposit test", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Completed",
        "Destination balance: KES 60,000.00",
        "Combined balance: KES 90,000.00",
        "Completed deposits: KES 10,000.00"
    )

Invoke-ConsoleTest `
    -Name "10 - Successful withdrawal" `
    -Inputs @(
        "6", "ACC001", "5000",
        "TEST-W001", "Withdrawal test", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Completed",
        "Source balance: KES 45,000.00",
        "Combined balance: KES 75,000.00",
        "Completed withdrawals: KES 5,000.00"
    )

Invoke-ConsoleTest `
    -Name "11 - Successful transfer" `
    -Inputs @(
        "7", "ACC001", "ACC002", "15000",
        "TEST-T001", "Transfer test", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Completed",
        "Source balance: KES 35,000.00",
        "Destination balance: KES 35,000.00",
        "Combined balance: KES 80,000.00",
        "Completed transfers: KES 15,000.00"
    )

Invoke-ConsoleTest `
    -Name "12 - Insufficient funds" `
    -Inputs @(
        "6", "ACC001", "100000",
        "TEST-F001", "Insufficient funds", "y",
        "11", "0"
    ) `
    -Expected @(
        "Error code: INSUFFICIENT_FUNDS",
        "Status: Failed",
        "Source balance: KES 50,000.00",
        "Combined balance: KES 80,000.00",
        "Failed: 1"
    )

Invoke-ConsoleTest `
    -Name "13 - Reject same-account transfer" `
    -Inputs @(
        "7", "ACC001", "ACC001",
        "11", "0"
    ) `
    -Expected @(
        "Source and destination accounts must be different.",
        "Total transactions: 0",
        "Combined balance: KES 80,000.00"
    )

Invoke-ConsoleTest `
    -Name "14 - Duplicate transaction protection" `
    -Inputs @(
        "5", "ACC001", "1000",
        "DUP-001", "First deposit", "y",
        "5", "ACC001", "1000",
        "dup-001", "Duplicate deposit", "y",
        "11", "0"
    ) `
    -Expected @(
        "Error code: DUPLICATE_TRANSACTION",
        "Combined balance: KES 81,000.00",
        "Total transactions: 1",
        "Completed: 1",
        "Completed deposits: KES 1,000.00"
    )

Invoke-ConsoleTest `
    -Name "15 - Invalid amount validation" `
    -Inputs @(
        "5", "ACC001",
        "-100", "0", "1.999", "abc", "1000",
        "VALID-001", "Validated deposit", "y",
        "11", "0"
    ) `
    -Expected @(
        "Enter a positive amount with up to two decimal places.",
        "Status: Completed",
        "Combined balance: KES 81,000.00"
    )

Invoke-ConsoleTest `
    -Name "16 - Cancel transaction" `
    -Inputs @(
        "5", "ACC001", "10000",
        "CANCEL-001", "Cancelled deposit", "n",
        "11", "0"
    ) `
    -Expected @(
        "Transaction cancelled.",
        "Combined balance: KES 80,000.00",
        "Total transactions: 0"
    ) `
    -Forbidden @("Status: Completed")

Invoke-ConsoleTest `
    -Name "17 - Transient failure recovery" `
    -Inputs @(
        "12", "2",
        "7", "ACC001", "ACC002", "5000",
        "RETRY-001", "Retry recovery", "y",
        "11", "0"
    ) `
    -Expected @(
        "Configured 2 transient failures.",
        "Status: Completed",
        "Attempts: 3",
        "Source balance: KES 45,000.00",
        "Destination balance: KES 25,000.00",
        "Combined balance: KES 80,000.00"
    )

Invoke-ConsoleTest `
    -Name "18 - Retry exhaustion" `
    -Inputs @(
        "12", "5",
        "7", "ACC001", "ACC002", "5000",
        "RETRY-002", "Retry exhaustion", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Failed",
        "Attempts: 3",
        "Error code: TRANSIENT_SERVICE_FAILURE",
        "Source balance: KES 50,000.00",
        "Destination balance: KES 20,000.00",
        "Failed: 1"
    )

Invoke-ConsoleTest `
    -Name "19 - Rollback after source debit" `
    -Inputs @(
        "13", "y",
        "7", "ACC001", "ACC002", "10000",
        "ROLLBACK-001", "Rollback test", "y",
        "11", "0"
    ) `
    -Expected @(
        "Rollback simulation enabled.",
        "Status: RolledBack",
        "Attempts: 1",
        "Source balance: KES 50,000.00",
        "Destination balance: KES 20,000.00",
        "Combined balance: KES 80,000.00",
        "Rolled back: 1"
    )

Invoke-ConsoleTest `
    -Name "20 - Reset failure configuration" `
    -Inputs @(
        "12", "5",
        "13", "y",
        "14",
        "7", "ACC001", "ACC002", "1000",
        "RESET-001", "Reset test", "y",
        "0"
    ) `
    -Expected @(
        "Failure simulation configuration cleared.",
        "Status: Completed",
        "Attempts: 1",
        "Source balance: KES 49,000.00",
        "Destination balance: KES 21,000.00"
    )

Invoke-ConsoleTest `
    -Name "21 - Transaction history" `
    -Inputs @(
        "5", "ACC001", "1000",
        "HIST-001", "Deposit", "y",
        "6", "ACC001", "500",
        "HIST-002", "Withdrawal", "y",
        "8", "0"
    ) `
    -Expected @(
        "TRANSACTION HISTORY",
        "HIST-001 | Deposit",
        "HIST-002 | Withdrawal",
        "Total records: 2"
    )

Invoke-ConsoleTest `
    -Name "22 - Transaction reference search" `
    -Inputs @(
        "5", "ACC001", "1000",
        "SEARCH-001", "Search test", "y",
        "9", "search-001",
        "0"
    ) `
    -Expected @(
        "SEARCH TRANSACTION",
        "Reference: SEARCH-001",
        "Description: Search test",
        "Status: Completed"
    )

Invoke-ConsoleTest `
    -Name "23 - Filter transactions by status" `
    -Inputs @(
        "5", "ACC001", "1000",
        "FILTER-001", "Successful deposit", "y",
        "6", "ACC001", "1000000",
        "FILTER-002", "Failed withdrawal", "y",
        "10", "4",
        "0"
    ) `
    -Expected @(
        "FILTER TRANSACTIONS",
        "FILTER-002 | Withdrawal",
        "Total records: 1"
    ) `
    -Forbidden @("FILTER-001 | Deposit")

Invoke-ConsoleTest `
    -Name "24 - Financial summary accuracy" `
    -Inputs @(
        "5", "ACC001", "10000",
        "SUM-001", "Deposit", "y",
        "6", "ACC001", "5000",
        "SUM-002", "Withdrawal", "y",
        "7", "ACC001", "ACC002", "15000",
        "SUM-003", "Transfer", "y",
        "11", "0"
    ) `
    -Expected @(
        "Combined balance: KES 85,000.00",
        "Completed deposits: KES 10,000.00",
        "Completed withdrawals: KES 5,000.00",
        "Completed transfers: KES 15,000.00",
        "Total transactions: 3",
        "Completed: 3",
        "Failed: 0",
        "Rolled back: 0",
        "Success rate: 100.00%"
    )

Invoke-ConsoleTest `
    -Name "25 - Invalid menu selection" `
    -Inputs @("abc", "-1", "99", "2", "0") `
    -Expected @(
        "Enter a whole number between 0 and 14.",
        "Total accounts: 3",
        "Thank you for using Transaction Processor."
    )

Invoke-ConsoleTest `
    -Name "26 - Graceful end of input" `
    -Inputs @("2") `
    -Expected @(
        "Input stream closed. Exiting application.",
        "Interactive console finished.",
        "Transaction Processor shutting down."
    )

Invoke-ConsoleTest `
    -Name "27 - Automatic transaction reference" `
    -Inputs @(
        "5", "ACC001", "1000",
        "", "Automatic reference", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Completed",
        "Combined balance: KES 81,000.00"
    ) `
    -Patterns @(
        'Reference: TXN-[A-F0-9]{32}'
    )

Invoke-ConsoleTest `
    -Name "28 - Inactive account transaction rejection" `
    -Inputs @(
        "4", "ACC001", "y",
        "6", "ACC001", "1000",
        "INACTIVE-001", "Inactive withdrawal", "y",
        "11", "0"
    ) `
    -Expected @(
        "Status: Failed",
        "Error code: INVALID_OPERATION",
        "Source balance: KES 50,000.00",
        "Combined balance: KES 80,000.00",
        "Inactive accounts: 1"
    )

$total = $script:passed + $script:failed

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host " ACCEPTANCE TEST SUMMARY"
Write-Host "========================================" -ForegroundColor Cyan

Write-Host "Total tests: $total"
Write-Host "Passed: $script:passed" -ForegroundColor Green
Write-Host "Failed: $script:failed" -ForegroundColor Red

if ($script:failed -gt 0) {
    exit 1
}

Write-Host "`nALL CONSOLE ACCEPTANCE TESTS PASSED" -ForegroundColor Green

exit 0
