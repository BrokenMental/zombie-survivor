#requires -Version 7.4
# An isolated FBX viewer. This never opens or rewrites the game's Arena scene.
[CmdletBinding()]
param([string]$Unity='C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe',
      [switch]$Inspect)
$ErrorActionPreference='Stop'
$base=(Resolve-Path "$PSScriptRoot/../..").Path
$dest="$base/Builds/Suite501"
if(Test-Path "$dest/Walkthrough"){throw 'Preserve the existing Walkthrough before rebuilding.'}
$files='Visitor.fbx','Suite.fbx','Surfaces.json'
foreach($file in $files){if(!(Test-Path "$dest/$file")){throw 'Run studio.py with export first.'}}
& "$base/tools/ValidationStorage.ps1" -Run {
    param($work)
    $src="$work/Study"
    $assets="$src/Assets"
    New-Item "$assets/Editor" -ItemType Directory | Out-Null
    Copy-Item "$base/Packages","$base/ProjectSettings" -Destination $src -Recurse
    # Built-in Unity 1.0.0 module, only for the scratch player's JPEG captures.
    $manifest="$src/Packages/manifest.json"
    $json=Get-Content $manifest -Raw | ConvertFrom-Json -AsHashtable
    $json.dependencies['com.unity.modules.imageconversion']='1.0.0'
    $json | ConvertTo-Json -Depth 20 | Set-Content $manifest
    Set-Content "$src/review-project" '501'
    foreach($file in $files){Copy-Item "$dest/$file" $assets}
    foreach($file in 'PrototypeRenderer.asset','PrototypeRenderer.asset.meta','PrototypePipeline.asset','PrototypePipeline.asset.meta'){
        Copy-Item "$base/Assets/_Game/Data/$file" $assets
    }
    $renderer="$assets/PrototypeRenderer.asset"
    $yaml=(Get-Content $renderer -Raw).Split('--- !u!114 &11400001')[0]
    $yaml -replace '(?s)  m_RendererFeatures:.*?  postProcessData:', "  m_RendererFeatures: []`n  m_RendererFeatureMap:`n  postProcessData:" | Set-Content $renderer
    $pipe="$assets/PrototypePipeline.asset"
    (Get-Content $pipe -Raw).Replace('m_ShadowDistance: 95','m_ShadowDistance: 15') | Set-Content $pipe
    $settings="$src/ProjectSettings/ProjectSettings.asset"
    (Get-Content $settings -Raw).Replace('productName: Zombie Survivor','productName: Suite 501 Study').Replace('m_ActiveColorSpace: 0','m_ActiveColorSpace: 1') | Set-Content $settings
    $log="$work/editor.log"
    if($Inspect){Set-Content "$dest/inspect.txt" $work}
    do {
        Copy-Item "$PSScriptRoot/PreviewBuild.cs" "$assets/Editor" -Force
        Copy-Item "$PSScriptRoot/SuiteViewer.cs" $assets -Force
        $editor=Start-Process $Unity -WindowStyle Hidden -PassThru -Wait -ArgumentList "-batchmode -nographics -noaudio -quit -projectPath `"$src`" -executeMethod Suite501.PreviewBuild.Run -logFile `"$log`""
        $ok=$editor.ExitCode -eq 0
        if($ok){
            $test=Start-Process "$src/Player/Seaview501.exe" -WindowStyle Hidden -PassThru -ArgumentList "-noaudio -screen-fullscreen 0 -screen-width 960 -screen-height 576 -studyCheck `"$work`" -logFile `"$work/test.log`""
            if(!$test.WaitForExit(90000)){throw 'Review player timeout'}
            $ok=$test.ExitCode -eq 0 -and (Test-Path "$work/angle5.jpg") -and !(Select-String 'Exception:|Shader error' "$work/test.log" -Quiet)
        }
        if(!$Inspect){break}
        $token=Join-Path $work ([guid]::NewGuid().ToString('N'))
        Set-Content "$dest/inspect.txt" @($work,$token,"Passed=$ok")
        for($i=0;$i -lt 900 -and !(Test-Path $token);$i++){Start-Sleep 1}
        if(!(Test-Path $token)){throw 'Inspection timed out'}
        $step=Get-Content $token
    } while($step -eq 'retry')
    if(!$ok){throw "Study failed. Inspect $work"}
    if($Inspect -and $step -ne 'keep'){return}
    Copy-Item "$src/Player" "$dest/Walkthrough" -Recurse -Exclude '*DoNotShip*','*DontShip*'
    if($Inspect){Remove-Item -LiteralPath "$dest/inspect.txt"}
}
& "$base/tools/ValidationStorage.ps1"
