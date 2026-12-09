param([switch]$ExerciseTaskbar, [switch]$ExerciseAwake, [switch]$StartAutomatic)
$ErrorActionPreference = 'Stop'
$executable = Join-Path $PSScriptRoot 'TaskbarController.exe'
[void][System.Reflection.Assembly]::LoadFrom($executable)
[OledTaskbar.Native]::SelfTest()
[OledTaskbar.Native]::Diagnose()
if ($ExerciseTaskbar) {
    $initialHidden = [OledTaskbar.Native]::IsHidden()
    try {
        [OledTaskbar.Native]::SetHidden(-not $initialHidden)
        if ([OledTaskbar.Native]::IsHidden() -eq $initialHidden) { throw 'Taskbar round-trip test failed' }
    }
    finally { [OledTaskbar.Native]::SetHidden($initialHidden) }
    if ([OledTaskbar.Native]::IsHidden() -ne $initialHidden) { throw 'Initial state was not restored' }
    'PASS: taskbar switched and original state restored.'
}
if ($ExerciseAwake) {
    $controller = New-Object OledTaskbar.AwakeController
    try {
        $decision = [OledTaskbar.Native]::Decide([OledTaskbar.Native]::Technologies())
        $expectedActive = $decision -eq $false -and [OledTaskbar.AwakeController]::IsUserDesktop()
        $controller.Update($true, $decision, $true)
        if ($controller.Active -ne $expectedActive) { throw 'Keep-awake activation failed' }
        if ($expectedActive) {
            Start-Sleep -Seconds 16
            $idleBefore = [OledTaskbar.AwakeController]::IdleMilliseconds()
            $controller.Update($true, $decision, $true)
            Start-Sleep -Milliseconds 200
            if ($idleBefore -ge 15000) {
                $idleAfter = [OledTaskbar.AwakeController]::IdleMilliseconds()
                if ($idleAfter -gt 2000) { throw 'Idle timer did not refresh' }
                "PASS: idle time refreshed from $idleBefore ms to $idleAfter ms."
            }
            else { 'SKIP: idle refresh threshold was not reached because the desktop received input.' }
            foreach ($display in @($true, $null)) {
                $controller.Update($true, $display, $true)
                if ($controller.Active) { throw 'Keep-awake was not released for an internal or unknown display' }
                $controller.Update($true, $decision, $true)
            }
            $controller.Update($true, $decision, $false)
            if ($controller.Active) { throw 'Keep-awake was not released for an unstable display' }
            $controller.Update($true, $decision, $true)
            $controller.Update($false, $decision, $true)
            if ($controller.Active) { throw 'Keep-awake was not released when disabled' }
        }
    }
    finally { $controller.Dispose() }
    'PASS: keep-awake activation and release checks on the current desktop.'
}
if ($StartAutomatic) {
    Start-Process -FilePath $executable -ArgumentList '--auto' -WindowStyle Hidden
    Start-Sleep -Seconds 6
    [OledTaskbar.Native]::Diagnose()
    Get-Process -Name TaskbarController | Select-Object Id, ProcessName, WorkingSet64
}
