param(
    [ValidateRange(1, 1000)]
    [int]$RunsPerTeam = 6
)
# 在 PowerShell 7 的新进程中执行。不启动 Unity，不写入工程。
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../TrailsOfHanser/Assets/BossTrial/Scripts'
$files = foreach ($file in 'BattleModel', 'Roster', 'SkillPlan', 'BossPatterns', 'TrialRules', 'Variations') {
    Join-Path $source "$file.cs"
}
$files += Join-Path $PSScriptRoot 'BattleRegression.cs'
Add-Type -Path $files
[Hanser.Tests.BattleRegression]::Run($RunsPerTeam)
