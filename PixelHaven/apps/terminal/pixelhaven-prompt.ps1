# PixelHaven Cozy RPG PowerShell Prompt
function global:prompt {
    $e = [char]27
    $leaf = Split-Path -Leaf (Get-Location).Path
    if (-not $leaf) { $leaf = (Get-Location).Path }
    $player = if ($env:PIXELHAVEN_PLAYER) { $env:PIXELHAVEN_PLAYER.ToUpper() } else { 'P1' }
    $gitBranch = ""
    if (Test-Path ".git" -ErrorAction SilentlyContinue) {
        try { $head = Get-Content ".git\HEAD" -TotalCount 1 -ErrorAction SilentlyContinue; if ($head -match 'ref: refs/heads/(.+)') { $gitBranch = " [$($Matches[1])]" } } catch {}
    }
    $timeStr = (Get-Date).ToString("HH:mm")
    $hpBadge = if ($?) { "$e[38;2;100;226;198mHP OK$e[0m" } else { "$e[38;2;255;122;144mHP -1$e[0m" }
    Write-Host ""
    Write-Host "$e[38;2;255;209;102m[*]$e[0m $e[38;2;255;122;144m$player$e[0m $e[38;2;130;177;255m$leaf$e[0m" -NoNewline
    if ($gitBranch) { Write-Host "$e[38;2;195;155;255m$gitBranch$e[0m" -NoNewline }
    Write-Host " $e[38;2;120;116;166m|$e[0m $hpBadge $e[38;2;120;116;166m|$e[0m $e[38;2;184;179;216m$timeStr$e[0m"
    return "$e[38;2;100;226;198m>$e[0m "
}
