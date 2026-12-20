<#
.SYNOPSIS
  Фоновая нагрузка на сервис задач: создаёт проект, затем в цикле
  создаёт задачу, переводит её в InProgress и запрашивает список задач проекта.
.EXAMPLE
  ./scripts/load.ps1                      # http://localhost:8080
  ./scripts/load.ps1 -Api http://localhost:8080 -DelayMs 500
#>
param(
    [string]$Api = 'http://localhost:8080',
    [int]$DelayMs = 500
)
$ErrorActionPreference = 'Continue'
$json = 'application/json'

$project = Invoke-RestMethod -Method Post "$Api/api/projects" -ContentType $json `
    -Body (@{ name = "load-$(Get-Date -Format 'yyyyMMdd-HHmmss')" } | ConvertTo-Json)
Write-Host "Проект для нагрузки: id=$($project.id), имя=$($project.name)"

$i = 0; $errors = 0
while ($true) {
    $i++
    try {
        $task = Invoke-RestMethod -Method Post "$Api/api/tasks" -ContentType $json `
            -Body (@{ projectId = $project.id; title = "load task $i" } | ConvertTo-Json)
        Invoke-RestMethod -Method Patch "$Api/api/tasks/$($task.id)/status" -ContentType $json `
            -Body '{"status":"InProgress"}' | Out-Null
        Invoke-RestMethod "$Api/api/tasks?projectId=$($project.id)" | Out-Null
    } catch {
        $errors++
    }
    if ($i % 20 -eq 0) { Write-Host "$(Get-Date -Format 'HH:mm:ss')  итераций: $i, ошибок: $errors" }
    Start-Sleep -Milliseconds $DelayMs
}
