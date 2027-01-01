#requires -Version 7.4
param([string]$Unity='C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe',
      [string]$Blender='C:\Program Files\Blender Foundation\Blender 5.3\blender.exe',
      [switch]$Inspect,[switch]$Survey,[switch]$Rules)
$ErrorActionPreference='Stop'
$base=(Resolve-Path "$PSScriptRoot/../..").Path
$dest="$base/Builds/CoastDusk"
if($Survey -and !$Inspect){throw 'Survey requires interactive inspection.'}
if(Test-Path $dest){throw 'Preserve the previous CoastDusk first.'}
& "$base/tools/ValidationStorage.ps1"
& "$base/tools/ValidationStorage.ps1" -Run {
    param($work)
    Write-Host $work
    $src="$work/Study"
    New-Item $src -ItemType Directory | Out-Null
    Copy-Item "$base/Assets","$base/Packages","$base/ProjectSettings" -Destination $src -Recurse
    New-Item "$src/docs" -ItemType Directory | Out-Null
    Copy-Item "$base/docs/AUDIO_CREDITS.txt" "$src/docs"
    Set-Content "$src/review-project" 'Coast'
    function Invoke-CoastUnity($method,$log,[switch]$Play){
        $argsList="-batchmode -noaudio -projectPath ""$src"" -logFile ""$work/$log.log"" -executeMethod ZombieSurvivor.Editor.$method"
        if(!$Play){$argsList+=' -quit -nographics'}
        $p=Start-Process $Unity -ArgumentList $argsList -WindowStyle Hidden -PassThru -Wait
        if($p.ExitCode){throw "$method failed"}
    }
    if($Survey){
        Set-Content "$src/survey" true
    }
    $step='retry'
    do {
        $ok=$false
        try {
            if($step -eq 'retry'){
                & $Blender --background --factory-startup --offline-mode -noaudio --python-exit-code 1 --python "$PSScriptRoot/studio.py" -- campaign "$src/Assets/_Game/Resources" *> "$work/model.log"
            }
            Copy-Item "$base/Assets/_Game/Scripts/*.cs" "$src/Assets/_Game/Scripts" -Force
            py -3 "$PSScriptRoot/campaign.py" $src
            if($step -eq 'rules' -or ($Rules -and $step -eq 'retry')){
                Invoke-CoastUnity VerifyCoreRules.Run rules -Play
                Invoke-CoastUnity VerifyMovement.Run move -Play
            }
            Invoke-CoastUnity BuildWindows.Build build
            if(!(Test-Path "$src/Builds/Windows-Polish/AUDIO_CREDITS.txt")){throw 'Missing audio credits'}
            if(Test-Path "$src/survey"){
                $start=[DateTime]::UtcNow
                $player=Start-Process "$src/Builds/Windows-Polish/ZombieSurvivor.exe" -WorkingDirectory $src -WindowStyle Normal -PassThru -ArgumentList "-zs-no-save -noaudio -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile ""$work/survey.log"""
                if(!$player.WaitForExit(90000) -or $player.ExitCode){throw 'Player failed'}
                if((Select-String 'Exception:|ReadPixels was called|Shader error|Check gait|Gesture sequence incomplete|Missing attack|Seat resting False' "$work/survey.log" -Quiet) -or
                    !(Select-String 'Coast street ms per frame' "$work/survey.log" -Quiet)){throw 'Check player log'}
                foreach($mark in @('^Seat resting True','^Entry .*stair=True','^Armor 3 shader=ZombieSurvivor/UndeadWear')){
                    if(!(Select-String $mark "$work/survey.log" -Quiet)){throw "Missing survey result $mark"}
                }
                $strike=Select-String '^Strike frame=(\d+) progress=(\S+) armed=True' "$work/survey.log"
                $impact=Select-String '^Impact armed=True damage=[1-9]\d* frame=(\d+)' "$work/survey.log"
                if(!$strike -or !$impact -or $strike.Matches[0].Groups[1].Value -ne $impact.Matches[0].Groups[1].Value){
                    throw 'Strike and damage must share a frame'
                }
                foreach($mark in @('^Lighting 0 night=False','^Lighting 1 night=True','^Turn degrees=')){
                    if(!(Select-String $mark "$work/survey.log" -Quiet)){throw "Missing survey result $mark"}
                }
                $frames=Get-ChildItem "$src/*.bmp"|Where-Object LastWriteTimeUtc -ge $start
                $names=$frames.BaseName
                foreach($name in @('dayCoat','nightCoat','eyeImpact')){
                    if($name -notin $names){throw "Missing frame $name"}
                }
                foreach($kind in 0..9){
                    foreach($phase in 0..2){
                        if("attack${kind}_$phase" -notin $names){throw "Missing attack $kind/$phase"}
                    }
                }
                if($frames.Count -lt 195 -or ($frames|Get-FileHash|Select-Object -ExpandProperty Hash -Unique).Count -lt 175){
                    throw 'Missing or repeated frames'
                }
                if((Select-String '^Blanket ' "$work/survey.log").Count -ne 4 -or
                    (Select-String '^Terrain ' "$work/survey.log").Count -ne 48 -or
                    (Select-String '^Armor ' "$work/survey.log").Count -ne 4 -or
                    (Select-String '^Entry ' "$work/survey.log").Count -ne 14 -or
                    (Select-String '^Digits ' "$work/survey.log").Count -ne 14 -or
                    (Select-String '^Contact ' "$work/survey.log").Count -ne 14 -or
                    (Select-String '^Sole ' "$work/survey.log").Count -ne 24){throw 'Incomplete hand or foot samples'}
            }
            $ok=$true
        }catch{if(!$Inspect){throw};Write-Warning $_}
        if(!$Inspect){break}
        $token=Join-Path $work ([guid]::NewGuid().ToString('N'))
        Set-Content "$work/inspect.txt" @($token,"Passed=$ok")
        for($i=0;$i -lt 900 -and !(Test-Path $token);$i++){Start-Sleep 1}
        if(!(Test-Path $token)){throw 'Inspection timed out'}
        $step=Get-Content $token
        if($step -in 'interactive','verify'){
            if(Test-Path "$src/survey"){Rename-Item "$src/survey" 'survey-complete'}
            $step=if($step -eq 'verify'){'rules'}else{'build'}
        }
    }while($step -in 'retry','build','rules')
    if(!$ok){throw 'Check build log'}
    if(!$Inspect -or $step -eq 'keep'){
        if((Test-Path "$src/survey") -or (Test-Path "$src/survey-manual")){throw 'Rebuild without survey before retaining a player'}
        Copy-Item "$src/Builds/Windows-Polish" $dest -Recurse -Exclude '*DoNotShip*','*DontShip*'
    }
}
& "$base/tools/ValidationStorage.ps1"
