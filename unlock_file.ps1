$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$files = Get-ChildItem -LiteralPath $scriptDir -Recurse -File -ErrorAction SilentlyContinue
$count = 0
foreach ($file in $files) {
    try {
        Unblock-File -LiteralPath $file.FullName -ErrorAction Stop
        $count++
    } catch {}
}
Write-Host "Đã unblock $count file trong thư mục '$scriptDir'." -ForegroundColor Green

# cho phép chạy file powershell
# Set-ExecutionPolicy -Scope LocalMachine -ExecutionPolicy RemoteSigned