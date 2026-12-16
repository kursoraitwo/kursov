param(
    [string] $Url = 'http://127.0.0.1:5080/api/health',
    [int] $TimeoutSeconds = 30
)

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while ((Get-Date) -lt $deadline) {
    try {
        $response = Invoke-RestMethod -Uri $Url -Method Get -TimeoutSec 2 -ErrorAction Stop
        if ($response.status -eq 'ok') {
            Write-Host "API готов: $Url"
            exit 0
        }
    } catch {
        # Сервер может ещё запускаться; повторяем проверку.
    }
    Start-Sleep -Milliseconds 500
}

Write-Error "API не ответил за $TimeoutSeconds секунд: $Url. Проверьте, что сервер запущен и порт 5080 свободен."
exit 1
