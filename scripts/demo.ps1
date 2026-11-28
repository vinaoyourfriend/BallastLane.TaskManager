param([string] $BaseUrl = "http://127.0.0.1:5080")

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd("/")
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Invoke-ApiWrite {
    param([string] $Method, [string] $Path, [object] $Body)
    $csrf = Invoke-RestMethod -Uri "$BaseUrl/api/auth/csrf" -WebSession $session
    $parameters = @{
        Uri = "$BaseUrl$Path"
        Method = $Method
        WebSession = $session
        Headers = @{ "X-CSRF-TOKEN" = $csrf.requestToken }
    }
    if ($null -ne $Body) {
        $parameters.ContentType = "application/json"
        $parameters.Body = $Body | ConvertTo-Json -Depth 5
    }
    Invoke-RestMethod @parameters
}

$taskId = $null
$loggedIn = $false
try {
    $account = Invoke-ApiWrite -Method Post -Path "/api/auth/login" -Body @{
        email = "demo@ballastlane.test"
        password = "DemoPassword123!"
    }
    $loggedIn = $true
    Write-Host "Signed in as $($account.email)."
    $tasks = Invoke-RestMethod -Uri "$BaseUrl/api/tasks" -WebSession $session
    Write-Host "Loaded $(@($tasks).Count) existing tasks."
    $task = Invoke-ApiWrite -Method Post -Path "/api/tasks" -Body @{
        title = "Demonstrate the task API"
        description = "Created by the backend demo script."
        status = "ToDo"
        dueDate = (Get-Date).AddDays(2).ToString("yyyy-MM-dd")
    }
    $taskId = $task.id
    Write-Host "Created task $taskId."
    $stored = Invoke-RestMethod -Uri "$BaseUrl/api/tasks/$taskId" -WebSession $session
    if ($stored.title -ne "Demonstrate the task API") { throw "Task read verification failed." }
    Invoke-ApiWrite -Method Put -Path "/api/tasks/$taskId" -Body @{
        title = "Demonstrate the task API"
        description = "Read and updated successfully."
        status = "Done"
        dueDate = $task.dueDate
    } | Out-Null
    $updated = Invoke-RestMethod -Uri "$BaseUrl/api/tasks/$taskId" -WebSession $session
    if ($updated.status -ne "Done") { throw "Task update verification failed." }
    Write-Host "Read and updated the task successfully."
    Invoke-ApiWrite -Method Delete -Path "/api/tasks/$taskId" | Out-Null
    $taskId = $null
    Write-Host "Deleted the demo task."
}
finally {
    if ($loggedIn) {
        if ($null -ne $taskId) {
            try { Invoke-ApiWrite -Method Delete -Path "/api/tasks/$taskId" | Out-Null }
            catch { Write-Warning "Could not clean up task $taskId." }
        }
        Invoke-ApiWrite -Method Post -Path "/api/auth/logout" | Out-Null
        Write-Host "Signed out."
    }
}
