param([switch]$Render,[switch]$Check,[string]$FFmpeg='ffmpeg',[string]$OutputDir='build')
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    if ($OutputDir -notin @('build','tests/out')) {throw 'Invalid output directory'}
    $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $fw 'csc.exe'
    $dest = "$OutputDir\SnowCrystalAGI".Replace("/","\")
    New-Item -ItemType Directory -Path "$dest/media" -Force | Out-Null
    $options = @('/nologo','/codepage:65001','/platform:x64','/optimize+',"/lib:$fw\WPF",
        '/r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,UIAutomationClient.dll,UIAutomationTypes.dll,Microsoft.CSharp.dll,System.Xaml.dll')
    foreach ($name in 'SnowCrystalAGI','Preview') {
        $flag=if ($name -eq 'Preview') {'/define:PREVIEW'} else {'/define:LAUNCHER'}
        & $compiler @options /target:winexe /win32icon:art\App.ico $flag "/out:$dest\$name.exe" src\Player.cs
        if($LASTEXITCODE){throw 'Compilation failed'}
    }
    if ($Render) {
        if ($OutputDir -ne 'build') {throw 'Use build for rendering'}
        $FFmpeg=(Get-Command $FFmpeg -CommandType Application).Source
        $sdk=(dotnet --list-sdks | Select-Object -Last 1)
        if ($sdk -notmatch '^(\S+) \[(.+)\]') {throw 'No .NET SDK'}
        $csc=Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
        foreach($name in 'Film','Title'){
            $output=if($name -eq 'Film'){'Render'}else{'Title'}
            dotnet $csc /nologo /noconfig /nostdlib /optimize+ /platform:x64 "/r:$fw\mscorlib.dll" "/r:$fw\System.dll" "/r:$fw\System.Core.dll" "/r:$fw\System.Drawing.dll" "/out:build/$output.exe" "studio/$name.cs"
            if ($LASTEXITCODE){throw 'Renderer compilation failed'}
        }
        python -B studio/Score.py
        if($LASTEXITCODE){throw 'Score failed'}
        python -B studio/Render.py $FFmpeg
        if ($LASTEXITCODE){throw 'Render failed'}
    } else {
        Copy-Item -LiteralPath SnowCrystalAGI/media/Starlight.mp4 -Destination "$dest/media/Starlight.mp4"
    }
    if ($Check) {
        New-Item -ItemType Directory -Force -Path tests/out | Out-Null
        & $compiler @options /target:exe /main:Checks /out:tests\out\Checks.exe src\Player.cs tests\Check.cs
        if($LASTEXITCODE){throw 'Tests failed to compile'}
        & .\tests\out\Checks.exe
        if($LASTEXITCODE){throw 'Tests failed'}
        if ($OutputDir -eq 'tests/out') {
            & $compiler @options /target:exe /main:Playback "/out:$dest\Playback.exe" src\Player.cs tests\Playback.cs
            if ($LASTEXITCODE){throw 'Playback tests failed to compile'}
        }
    }
} finally {
    Pop-Location
}
