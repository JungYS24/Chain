param([Parameter(Mandatory=$true)][string]$Folder)
$ErrorActionPreference = 'Stop'
$seen = @{}
foreach ($file in Get-ChildItem -LiteralPath $Folder -Filter 'CHAIN-M4-*.csv' -File) {
    $rows = @(Import-Csv -LiteralPath $file.FullName -Encoding UTF8)
    if (!$rows.Count -or $rows[0].session -notmatch '^[a-f0-9]{32}$') {
        Write-Warning "Invalid log: $($file.Name)"
        continue
    }
    $id = $rows[0].session
    if ($seen.ContainsKey($id)) { continue }
    if (@($rows | Where-Object { $_.session -ne $id -or $_.version -notin 'M4.1','M4.2','M4.3','M4.4','M4.5' -or $_.debug -ne '0' }).Count) {
        Write-Warning "Excluded modified, debug or incomplete log: $($file.Name)"
        continue
    }
    $seen[$id] = $true
    $deaths = 0
    foreach ($group in $rows | Group-Object attempt) {
        $attempt = $group.Group
        $returns = @($attempt | Where-Object event -eq 'return')
        $departures = @($attempt | Where-Object event -eq 'depart')
        $end = $attempt | Where-Object { $_.event -in 'death','hibernate' } | Select-Object -Last 1
        $death = $end.event -eq 'death'
        $early = @($returns | Where-Object phase -in 'Active','Sign1','Sign2','Sign3').Count -gt 0
        [pscustomobject]@{
            Session=$id
            Attempt=[int]$group.Name
            Cycle=[int]$attempt[0].cycle
            PreviousDeaths=$deaths
            Departures=$departures.Count
            Returns=$returns.Count
            FirstReturnSeconds=if ($returns.Count) {[double]$returns[0].cycle_s}
            FirstReturnPhase=if ($returns.Count -and $returns[0].phase -match '^[a-zA-Z0-9]+$') {$returns[0].phase}
            BeforeDisaster=$early
            Result=if ($death) {'death'} elseif ($end) {'hibernate'} else {'unfinished'}
            Cause=if ($death -and $end.detail -match '^[a-zA-Z]+$') {$end.detail}
            Room=if ($death) {[int]$end.room}
            X=if ($death) {[double]$end.x}
            Y=if ($death) {[double]$end.y}
            EndSeconds=[double]$attempt[-1].cycle_s
        }
        if ($death) { $deaths++ }
    }
}
