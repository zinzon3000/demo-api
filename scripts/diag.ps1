<#
.SYNOPSIS
  Быстрая диагностика контейнера: статус и health, рестарты, память, логи, события die/oom.
.EXAMPLE
  ./scripts/diag.ps1 demo-api-1
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$Container
)

[Console]::OutputEncoding = [Text.Encoding]::UTF8

function Section([string]$title) {
    Write-Host ''
    Write-Host "=== $title ===" -ForegroundColor Cyan
}

docker inspect $Container *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Контейнер '$Container' не найден" -ForegroundColor Red
    exit 1
}

Section "Состояние $Container"
docker inspect $Container --format 'Status:       {{.State.Status}}
Health:       {{if .State.Health}}{{.State.Health.Status}} (FailingStreak={{.State.Health.FailingStreak}}){{else}}нет HEALTHCHECK{{end}}
RestartCount: {{.RestartCount}}
ExitCode:     {{.State.ExitCode}}
OOMKilled:    {{.State.OOMKilled}}
StartedAt:    {{.State.StartedAt}}
Restart:      {{.HostConfig.RestartPolicy.Name}}'

Section 'Память (лимит и текущее потребление)'
docker stats $Container --no-stream --format 'MEM USAGE / LIMIT: {{.MemUsage}}   MEM %: {{.MemPerc}}   CPU %: {{.CPUPerc}}'

Section 'Последние 20 строк логов'
docker logs $Container --tail 20 2>&1 | ForEach-Object { "$_" }

Section 'События die/oom за 15 минут'
$events = docker events --since 15m --until 0s --filter "container=$Container" `
    --filter event=die --filter event=oom `
    --format '{{.Action}} exitCode={{.Actor.Attributes.exitCode}} time={{.Time}}'
if ($events) {
    foreach ($e in $events) {
        $parts = "$e" -split ' time='
        $t = [DateTimeOffset]::FromUnixTimeSeconds([long]$parts[1]).ToLocalTime().ToString('yyyy-MM-dd HH:mm:ss')
        Write-Host ("{0}  {1}" -f $t, ($parts[0] -replace 'exitCode=<no value>', ''))
    }
} else {
    Write-Host 'событий die/oom нет'
}
