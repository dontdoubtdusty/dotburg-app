# Makes the wiki's screenshots (resources/wiki-images/*.png) by running the game with its test flags.
# Each picture is the bare town at 8x (--pic), except "window", "inspect" and "overview", which are the whole window.
# Run after `dotnet build -c Release` whenever the look of the town changes:  powershell -File make-wiki-images.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $repo 'bin\Release\net10.0\Dotburg.exe'
if (-not (Test-Path $exe)) { throw "Build first: dotnet build -c Release (no $exe)" }
$out = Join-Path $PSScriptRoot 'wiki-images'
New-Item -ItemType Directory -Force $out | Out-Null
$tmp = Join-Path ([IO.Path]::GetTempPath()) 'dotburg-wiki-shots'
New-Item -ItemType Directory -Force $tmp | Out-Null

# name = the flags that set the scene
$shots = [ordered]@{
    city     = '--units 400 --season 1 --phase 0.5'
    hamlet   = '--units 4 --phase 0.5'
    fire     = '--units 150 --fire'
    festival = '--units 150 --fest'
    market   = '--units 150 --event market'
    comet    = '--units 150 --event comet --phase 0.02'
    flood    = '--units 150 --event flood'
    storm    = '--units 150 --wx storm'
    snow     = '--units 150 --season 3 --wx snow'
    night    = '--units 200 --phase 0.9'
    war      = '--units 200 --war'
    plague   = '--units 150 --sick plague'
    hungry   = '--units 150 --hungry'
    works    = '--units 120 --works'
    hero     = '--units 150 --event hero'
    window   = '--units 200 --chat'
    inspect  = '--units 200 --ticks 4000 --seed 3 --inspect 7'
    overview = '--units 200 --ticks 20000 --seed 3 --overview 3'
}

# Runs one scene and keeps the picture it made.
foreach ($name in $shots.Keys) {
    $shot = Join-Path $tmp "$name.png"
    $flags = "--fresh --shot `"$shot`" --pic " + $shots[$name]
    Start-Process -FilePath $exe -ArgumentList $flags -WorkingDirectory (Split-Path $exe) -Wait -WindowStyle Hidden
    $src = if ($name -in 'window', 'inspect', 'overview') { $shot } else { Join-Path $tmp "$name-pic.png" }
    if (Test-Path $src) { Copy-Item $src (Join-Path $out "$name.png") -Force; "made $name" } else { "FAILED $name" }
}
