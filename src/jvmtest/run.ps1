param(
    [Parameter(Mandatory = $true)][string]$Raw,
    [string]$Javac = 'javac',
    [string]$Java = 'java'
)
# Cross-check the Android engine on a desktop JVM.
#   .\run.ps1 -Raw ..\..\dist\jvmtest\pcm.raw -Javac C:\path\javac.exe -Java C:\path\java.exe
# The raw file is s16le / 16 kHz / mono (produced by WhaleEar.Test --dump16k on Windows).
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$android = Join-Path $here '..\android\app\src\main\java\com\whaleear\app'
$gen = Join-Path $here 'out\gen'
$classes = Join-Path $here 'out\classes'
Remove-Item -Recurse -Force $gen, $classes -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path (Join-Path $gen 'com\whaleear\app'), $classes | Out-Null

# engine sources come straight from the Android app (single source of truth)
foreach ($f in 'Fft2048.java', 'ShazamSigner.java', 'ShazamSignature.java', 'ShazamClient.java', 'UserAgents.java', 'Strings.java') {
    Copy-Item (Join-Path $android $f) (Join-Path $gen 'com\whaleear\app') -Force
}

$jar = Join-Path $here 'lib\json-20240303.jar'
if (-not (Test-Path $jar)) {
    New-Item -ItemType Directory -Force -Path (Split-Path $jar) | Out-Null
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest -Uri 'https://repo1.maven.org/maven2/org/json/json/20240303/json-20240303.jar' -OutFile $jar
}

$files = @()
$files += Get-ChildItem (Join-Path $here 'src') -Recurse -Filter *.java | ForEach-Object { $_.FullName }
$files += Get-ChildItem $gen -Recurse -Filter *.java | ForEach-Object { $_.FullName }
& $Javac -encoding UTF-8 -cp $jar -d $classes @files
if ($LASTEXITCODE -ne 0) { throw "javac failed" }
& $Java -cp "$classes;$jar" com.whaleear.app.Main $Raw
