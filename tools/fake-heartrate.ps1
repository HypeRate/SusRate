# Writes a fake heart rate for testing SusRate without HypeRate Desktop.
# Run in PowerShell:  powershell -ExecutionPolicy Bypass -File tools\fake-heartrate.ps1
# Press Ctrl+C to stop. Every 30 seconds the pulse jumps up for a moment, to test the spike effect.
$dir = Join-Path $env:LOCALAPPDATA 'HypeRate\SusRate'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$file = Join-Path $dir 'heartrate.json'
$tmp = "$file.tmp"
$t = 0
while ($true) {
    $bpm = 78 + [int](6 * [Math]::Sin($t / 5))
    if (($t % 30) -ge 25) { $bpm += 25 }
    $ts = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
    Set-Content -Path $tmp -Value "{`"bpm`":$bpm,`"ts`":$ts}" -NoNewline -Encoding ascii
    Move-Item -Force $tmp $file
    Write-Host "$bpm BPM"
    Start-Sleep -Seconds 1
    $t++
}
