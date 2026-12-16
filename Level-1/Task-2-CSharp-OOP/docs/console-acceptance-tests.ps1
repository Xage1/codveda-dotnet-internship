
& {
    Set-Location (Join-Path $PSScriptRoot "..\EquipmentInventory")

    dotnet build -c Debug

    if ($LASTEXITCODE -ne 0) {
        exit 1
    }

    $passed = 0
    $failed = 0

    function Test-Console {
        param(
            [string]$Name,
            [string[]]$Inputs,
            [string[]]$Expected,
            [string[]]$AppArguments = @(),
            [string[]]$Forbidden = @()
        )

        $inputFile = [System.IO.Path]::GetTempFileName()

        try {
            $inputText = ($Inputs -join "`r`n") + "`r`n"

            [System.IO.File]::WriteAllBytes(
                $inputFile,
                [System.Text.UTF8Encoding]::new($false).GetBytes($inputText)
            )

            $dll = (Resolve-Path ".\bin\Debug\net9.0\EquipmentInventory.dll").Path

            $arguments = $AppArguments -join " "

            $command = 'dotnet "' + $dll + '" ' +
                       $arguments + ' < "' + $inputFile + '"'

            $output = (cmd.exe /d /c $command 2>&1 | Out-String)

            $exitCode = $LASTEXITCODE
        }
        finally {
            Remove-Item $inputFile -Force -ErrorAction SilentlyContinue
        }

        $missing = @(
            $Expected | Where-Object {
                $output -notmatch [regex]::Escape($_)
            }
        )

        $unexpected = @(
            $Forbidden | Where-Object {
                $output -match [regex]::Escape($_)
            }
        )

        if (
            $exitCode -eq 0 -and
            $missing.Count -eq 0 -and
            $unexpected.Count -eq 0
        ) {
            Write-Host "[PASS] $Name" -ForegroundColor Green
            return $true
        }

        Write-Host "[FAIL] $Name" -ForegroundColor Red
        Write-Host "Exit code: $exitCode"
        Write-Host "Missing: $($missing -join ', ')"
        Write-Host "Unexpected: $($unexpected -join ', ')"
        Write-Host $output

        return $false
    }

    $tests = @(
        @{
            Name = "View seeded inventory"
            Inputs = @("2", "", "0")
            Expected = @(
                "EQUIPMENT (3)",
                "Industrial Electric Drill",
                "Hydraulic Bottle Jack",
                "Industrial Safety Helmet"
            )
        },
        @{
            Name = "Inventory summary"
            Inputs = @("10", "", "0")
            Expected = @(
                "Equipment types: 3",
                "Total units: 24",
                "158,800.00"
            )
        },
        @{
            Name = "Search equipment"
            Inputs = @("3", "drill", "", "0")
            Expected = @(
                "EQUIPMENT (1)",
                "Industrial Electric Drill"
            )
            Forbidden = @("Name: Hydraulic Bottle Jack")
        },
        @{
            Name = "Filter electrical equipment"
            Inputs = @("4", "1", "", "0")
            Expected = @(
                "EQUIPMENT (1)",
                "Category: Electrical"
            )
        },
        @{
            Name = "Filter low stock equipment"
            Inputs = @("5", "2", "", "0")
            Expected = @(
                "EQUIPMENT (1)",
                "Industrial Safety Helmet",
                "Stock Status: LowStock"
            )
        },
        @{
            Name = "Register electrical equipment"
            Inputs = @(
                "1", "1", "Angle Grinder",
                "Industrial grinder", "4500",
                "10", "3", "240", "850",
                "", "2", "", "0"
            )
            Expected = @(
                "registered successfully",
                "EQUIPMENT (4)",
                "Name: Angle Grinder"
            )
        },
        @{
            Name = "Register mechanical equipment"
            Inputs = @(
                "1", "2", "Chain Hoist",
                "Lifting equipment", "12000",
                "5", "2", "Steel", "2000",
                "", "2", "", "0"
            )
            Expected = @(
                "registered successfully",
                "Name: Chain Hoist",
                "EQUIPMENT (4)"
            )
        },
        @{
            Name = "Register safety equipment"
            Inputs = @(
                "1", "3", "Safety Goggles",
                "Eye protection", "500",
                "20", "5", "EN 166",
                "Eye Protection",
                "", "2", "", "0"
            )
            Expected = @(
                "registered successfully",
                "Name: Safety Goggles",
                "EQUIPMENT (4)"
            )
        },
        @{
            Name = "Add stock"
            Inputs = @("7", "2", "5", "", "0")
            Expected = @("Stock updated. Available: 17")
        },
        @{
            Name = "Remove stock"
            Inputs = @("8", "2", "3", "", "0")
            Expected = @("Stock updated. Available: 9")
        },
        @{
            Name = "Reject insufficient stock"
            Inputs = @("8", "2", "100", "", "0")
            Expected = @("Insufficient stock")
        },
        @{
            Name = "Reject negative quantity"
            Inputs = @("7", "2", "-5", "5", "", "0")
            Expected = @(
                "[ERROR]",
                "Stock updated. Available: 17"
            )
        },
        @{
            Name = "Reject invalid menu input"
            Inputs = @("abc", "99", "0")
            Expected = @(
                "[ERROR]",
                "Thank you for using"
            )
        },
        @{
            Name = "Update equipment"
            Inputs = @(
                "6", "2", "Professional Electric Drill",
                "Updated drill", "9000", "5",
                "", "2", "", "0"
            )
            Expected = @(
                "Equipment updated successfully",
                "Name: Professional Electric Drill",
                "9,000.00"
            )
        },
        @{
            Name = "Cancel deletion"
            Inputs = @("9", "1", "n", "", "2", "", "0")
            Expected = @(
                "Deletion cancelled",
                "EQUIPMENT (3)"
            )
        },
        @{
            Name = "Confirm deletion"
            Inputs = @("9", "1", "y", "", "2", "", "0")
            Expected = @(
                "Equipment deleted successfully",
                "EQUIPMENT (2)"
            )
        },
        @{
            Name = "Empty inventory mode"
            Inputs = @("2", "", "10", "", "0")
            AppArguments = @("--empty")
            Expected = @(
                "No equipment records found",
                "Equipment types: 0",
                "Total units: 0"
            )
        },
        @{
            Name = "Graceful application exit"
            Inputs = @("0")
            Expected = @("Thank you for using")
        }
    )

    Write-Host "`n========== CONSOLE ACCEPTANCE TESTS ==========" -ForegroundColor Cyan

    foreach ($test in $tests) {
        if (Test-Console @test) {
            $passed++
        } else {
            $failed++
        }
    }

    Write-Host "`n========== ACCEPTANCE TEST SUMMARY =========="
    Write-Host "Total tests: $($passed + $failed)"
    Write-Host "Passed: $passed" -ForegroundColor Green
    Write-Host "Failed: $failed" -ForegroundColor $(if ($failed -eq 0) {"Green"} else {"Red"})

    if ($failed -gt 0) {
        exit 1
    }

    exit 0
}