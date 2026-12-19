param(
    [string]$BaseUrl = "http://127.0.0.1:5081"
)

$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Net.Http

if ($BaseUrl -ne "http://127.0.0.1:5081") {
    throw "Only the isolated test API is permitted."
}

$client = New-Object System.Net.Http.HttpClient
$client.Timeout = [TimeSpan]::FromSeconds(30)

$script:passed = 0
$script:failed = 0

function Assert-Check {
    param(
        [bool]$Condition,
        [string]$Name
    )

    if ($Condition) {
        $script:passed++
        Write-Host "[PASS] $Name" -ForegroundColor Green
    }
    else {
        $script:failed++
        Write-Host "[FAIL] $Name" -ForegroundColor Red
    }
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        [object]$Body = $null,
        [int]$Expected = 200
    )

    $httpMethod = [System.Net.Http.HttpMethod]::new($Method)

    $request = [System.Net.Http.HttpRequestMessage]::new(
        $httpMethod,
        "$BaseUrl$Path"
    )

    $response = $null

    try {
        if ($null -ne $Body) {
            $json = $Body | ConvertTo-Json -Depth 20 -Compress

            $request.Content = [System.Net.Http.StringContent]::new(
                $json,
                [System.Text.Encoding]::UTF8,
                "application/json"
            )
        }

        $response = $client.SendAsync($request).GetAwaiter().GetResult()

        $status = [int]$response.StatusCode

        $content = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()

        Assert-Check ($status -eq $Expected) "$Method $Path -> $Expected"

        if ($status -ne $Expected) {
            throw "Unexpected status $status. Response: $content"
        }

        $data = $null

        if (-not [string]::IsNullOrWhiteSpace($content)) {
            $data = $content | ConvertFrom-Json
        }

        return [PSCustomObject]@{
            Status = $status
            Data = $data
            Location = $response.Headers.Location
            ContentType = $response.Content.Headers.ContentType.MediaType
        }
    }
    finally {
        if ($null -ne $response) {
            $response.Dispose()
        }

        $request.Dispose()
    }
}

try {
    Write-Host "`n========== DATABASE SAFETY ==========" -ForegroundColor Cyan

    $environment = Invoke-Api GET "/verification/environment"

    if (
        $environment.Data.mode -ne "http-verification" -or
        $environment.Data.database -ne "asset_management_test"
    ) {
        throw "Test API identity verification failed."
    }

    Assert-Check $true "Isolated test API identity confirmed"

    $baseline = Invoke-Api GET "/api/dashboard"

    if (
        $baseline.Data.totalAssets -ne 0 -or
        $baseline.Data.totalCategories -ne 0 -or
        $baseline.Data.totalDepartments -ne 0 -or
        $baseline.Data.totalEmployees -ne 0 -or
        $baseline.Data.activeAllocations -ne 0 -or
        $baseline.Data.returnedAllocations -ne 0 -or
        $baseline.Data.scheduledMaintenance -ne 0 -or
        $baseline.Data.inProgressMaintenance -ne 0 -or
        $baseline.Data.completedMaintenance -ne 0 -or
        $baseline.Data.cancelledMaintenance -ne 0
    ) {
        throw "API database is not empty. Verification aborted."
    }

    Assert-Check $true "Empty verification database confirmed"

    Write-Host "`n========== CATEGORY API ==========" -ForegroundColor Cyan

    $categoryBody = @{
        name = "HTTP Verification Equipment"
        description = "API integration fixture"
    }

    $category = Invoke-Api POST "/api/categories" $categoryBody 201
    $categoryId = $category.Data.id

    Assert-Check ($null -ne $category.Location) "Category Location header"

    $null = Invoke-Api GET "/api/categories/$categoryId"

    $duplicate = Invoke-Api POST "/api/categories" $categoryBody 409

    Assert-Check (
        $duplicate.ContentType -eq "application/problem+json"
    ) "Conflict ProblemDetails content type"

    Assert-Check (
        $duplicate.Data.status -eq 409
    ) "Conflict ProblemDetails status"

    Assert-Check (
        -not [string]::IsNullOrWhiteSpace($duplicate.Data.traceId)
    ) "Conflict trace identifier"

    $null = Invoke-Api POST "/api/categories" @{name = " "} 400

    $updated = Invoke-Api PUT "/api/categories/$categoryId" @{
        name = "HTTP Engineering Equipment"
        description = "Updated fixture"
    }

    Assert-Check (
        $updated.Data.name -eq "HTTP Engineering Equipment"
    ) "Category update persisted"

    $null = Invoke-Api PATCH "/api/categories/$categoryId/deactivate"
    $null = Invoke-Api PATCH "/api/categories/$categoryId/activate"

    Write-Host "`n========== DEPARTMENT API ==========" -ForegroundColor Cyan

    $department = Invoke-Api POST "/api/departments" @{
        name = "HTTP Engineering"
        code = "http-eng"
        location = "Nairobi"
    } 201

    $departmentId = $department.Data.id

    Assert-Check (
        $department.Data.code -eq "HTTP-ENG"
    ) "Department code normalization"

    $operations = Invoke-Api POST "/api/departments" @{
        name = "HTTP Operations"
        code = "HTTP-OPS"
    } 201

    $operationsId = $operations.Data.id

    $null = Invoke-Api POST "/api/departments" @{
        name = "Duplicate Department"
        code = "HTTP-ENG"
    } 409

    Write-Host "`n========== EMPLOYEE API ==========" -ForegroundColor Cyan

    $employee = Invoke-Api POST "/api/employees" @{
        employeeNumber = "http-001"
        firstName = "Test"
        lastName = "Engineer"
        email = "HTTP@example.com"
        departmentId = $departmentId
    } 201

    $employeeId = $employee.Data.id

    Assert-Check (
        $employee.Data.email -eq "http@example.com"
    ) "Employee email normalization"

    $null = Invoke-Api PATCH "/api/departments/$departmentId/deactivate" $null 409

    $transfer = Invoke-Api PATCH "/api/employees/$employeeId/transfer" @{
        departmentId = $operationsId
    }

    Assert-Check (
        $transfer.Data.departmentId -eq $operationsId
    ) "Employee transfer persisted"

    $null = Invoke-Api PATCH "/api/employees/$employeeId/deactivate"
    $null = Invoke-Api PATCH "/api/employees/$employeeId/activate"

    Write-Host "`n========== ASSET API ==========" -ForegroundColor Cyan

    $assetBody = @{
        assetTag = "http-asset-001"
        name = "HTTP Verification Laptop"
        categoryId = $categoryId
        purchaseCost = 100000
        currentValue = 80000
        currency = "KES"
        condition = 3
    }

    $asset = Invoke-Api POST "/api/assets" $assetBody 201
    $assetId = $asset.Data.id

    Assert-Check (
        $asset.Data.status -eq 1
    ) "New asset available"

    Assert-Check (
        $asset.Data.depreciationAmount -eq 20000
    ) "Asset depreciation calculated"

    $null = Invoke-Api POST "/api/assets" $assetBody 409

    $invalidAsset = $assetBody.Clone()
    $invalidAsset.assetTag = "INVALID-HTTP"
    $invalidAsset.purchaseCost = -100

    $null = Invoke-Api POST "/api/assets" $invalidAsset 400

    $valuation = Invoke-Api PATCH "/api/assets/$assetId/valuation" @{
        currentValue = 75000
    }

    Assert-Check (
        $valuation.Data.currentValue -eq 75000
    ) "Asset valuation persisted"

    $search = Invoke-Api GET "/api/assets?search=HTTP&pageSize=5"

    Assert-Check (
        @($search.Data.items).Count -eq 1
    ) "Asset search result"

    $missingId = [Guid]::NewGuid()

    $null = Invoke-Api GET "/api/assets/$missingId" $null 404

    Write-Host "`n========== ALLOCATION API ==========" -ForegroundColor Cyan

    $allocationBody = @{
        assetId = $assetId
        employeeId = $employeeId
        expectedReturnAt = [DateTimeOffset]::UtcNow.AddDays(7).ToString("o")
        notes = "HTTP allocation verification"
    }

    $allocation = Invoke-Api POST "/api/allocations" $allocationBody 201

    $allocationId = $allocation.Data.id

    Assert-Check (
        $allocation.Data.isActive -eq $true
    ) "Allocation active"

    $allocatedAsset = Invoke-Api GET "/api/assets/$assetId"

    Assert-Check (
        $allocatedAsset.Data.status -eq 2
    ) "Allocated asset status"

    $null = Invoke-Api POST "/api/allocations" $allocationBody 409

    $null = Invoke-Api PATCH "/api/assets/$assetId/retire" $null 409

    $null = Invoke-Api PATCH "/api/employees/$employeeId/deactivate" $null 409

    $returned = Invoke-Api PATCH "/api/allocations/$allocationId/return" @{
        condition = 4
        notes = "HTTP return verification"
    }

    Assert-Check (
        $returned.Data.isActive -eq $false
    ) "Allocation closed"

    $null = Invoke-Api PATCH "/api/allocations/$allocationId/return" @{
        condition = 3
    } 409

    Write-Host "`n========== MAINTENANCE API ==========" -ForegroundColor Cyan

    $maintenanceBody = @{
        assetId = $assetId
        title = "HTTP preventive maintenance"
        type = 1
        scheduledAt = [DateTimeOffset]::UtcNow.AddDays(1).ToString("o")
    }

    $maintenance = Invoke-Api POST "/api/maintenance" $maintenanceBody 201

    $maintenanceId = $maintenance.Data.id

    $null = Invoke-Api POST "/api/allocations" $allocationBody 409

    $started = Invoke-Api PATCH "/api/maintenance/$maintenanceId/start"

    Assert-Check (
        $started.Data.status -eq 2
    ) "Maintenance in progress"

    $null = Invoke-Api PATCH "/api/maintenance/$maintenanceId/complete" @{
        cost = -100
        condition = 2
    } 400

    $completed = Invoke-Api PATCH "/api/maintenance/$maintenanceId/complete" @{
        cost = 2500
        condition = 2
        notes = "HTTP maintenance completed"
    }

    Assert-Check (
        $completed.Data.status -eq 3
    ) "Maintenance completed"

    Assert-Check (
        $completed.Data.cost -eq 2500
    ) "Maintenance cost persisted"

    $null = Invoke-Api PATCH "/api/maintenance/$maintenanceId/cancel" $null 409

    Write-Host "`n========== DASHBOARD API ==========" -ForegroundColor Cyan

    $dashboard = Invoke-Api GET "/api/dashboard"

    Assert-Check (
        $dashboard.Data.totalAssets -eq 1
    ) "Dashboard asset count"

    Assert-Check (
        $dashboard.Data.returnedAllocations -eq 1
    ) "Dashboard returned allocations"

    Assert-Check (
        $dashboard.Data.completedMaintenance -eq 1
    ) "Dashboard completed maintenance"

    $kes = @(
        $dashboard.Data.financials |
            Where-Object { $_.currency -eq "KES" }
    )[0]

    Assert-Check (
        $kes.purchaseValue -eq 100000
    ) "Dashboard purchase value"

    Assert-Check (
        $kes.currentValue -eq 75000
    ) "Dashboard current value"

    Assert-Check (
        $kes.completedMaintenanceCost -eq 2500
    ) "Dashboard maintenance expenditure"

    Write-Host "`n========== DELETE API ==========" -ForegroundColor Cyan

    $temporary = Invoke-Api POST "/api/categories" @{
        name = "Temporary HTTP Category"
    } 201

    $temporaryId = $temporary.Data.id

    $null = Invoke-Api PATCH "/api/categories/$temporaryId/deactivate"

    $null = Invoke-Api DELETE "/api/categories/$temporaryId" $null 204

    $null = Invoke-Api GET "/api/categories/$temporaryId" $null 404

    $null = Invoke-Api DELETE "/api/categories/$categoryId" $null 409

    Write-Host "`n========== TERMINAL ASSET LIFECYCLE ==========" -ForegroundColor Cyan

    $retired = Invoke-Api PATCH "/api/assets/$assetId/retire"

    Assert-Check (
        $retired.Data.status -eq 4
    ) "Asset retired"

    Assert-Check (
        $retired.Data.currentValue -eq 0
    ) "Retired asset value zero"

    $null = Invoke-Api PATCH "/api/assets/$assetId/valuation" @{
        currentValue = 100
    } 409
}
catch {
    $script:failed++
    Write-Host "[FAIL] $($_.Exception.Message)" -ForegroundColor Red
}
finally {
    $client.Dispose()

    Write-Host "`n========== HTTP INTEGRATION SUMMARY ==========" -ForegroundColor Cyan
    Write-Host "Passed: $script:passed"
    Write-Host "Failed: $script:failed"
    Write-Host "Total:  $($script:passed + $script:failed)"
}

if ($script:failed -gt 0) {
    throw "HTTP integration verification failed."
}
