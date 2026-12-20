param(
    [Parameter(Mandatory = $true)][string]$BuildTools,
    [Parameter(Mandatory = $true)][string]$Platform,
    [Parameter(Mandatory = $true)][string]$Go,
    [string]$Out = "$PSScriptRoot\..\dist\torvi-android.apk"
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$work = Join-Path $root 'build'
$jar = Join-Path $Platform 'android.jar'
Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$work\gen", "$work\classes", "$work\dex", "$work\lib\arm64-v8a", "$work\lib\armeabi-v7a", "$work\lib\x86_64", "$work\lib\x86" | Out-Null

function Run($exe) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $exe @args 2>&1 | ForEach-Object { "$_" } | Out-Host } finally { $ErrorActionPreference = $prev }
    if ($LASTEXITCODE -ne 0) { throw "$exe failed ($LASTEXITCODE)" }
}

Push-Location (Join-Path $root '..\go')
try {
    $env:CGO_ENABLED = '0'; $env:GOOS = 'linux'
    $env:GOARCH = 'arm64'; Run $Go build -trimpath -ldflags '-s -w' -o "$work\lib\arm64-v8a\libtorvi.so" ./cmd/torvi-android
    $env:GOARCH = 'arm'; $env:GOARM = '7'; Run $Go build -trimpath -ldflags '-s -w' -o "$work\lib\armeabi-v7a\libtorvi.so" ./cmd/torvi-android
    $env:GOARCH = 'amd64'; Run $Go build -trimpath -ldflags '-s -w' -o "$work\lib\x86_64\libtorvi.so" ./cmd/torvi-android
    $env:GOARCH = '386'; Run $Go build -trimpath -ldflags '-s -w' -o "$work\lib\x86\libtorvi.so" ./cmd/torvi-android
} finally {
    Remove-Item Env:GOOS, Env:GOARCH, Env:GOARM -ErrorAction SilentlyContinue
    Pop-Location
}

Run "$BuildTools\aapt2.exe" compile --dir "$root\res" -o "$work\res.zip"
Run "$BuildTools\aapt2.exe" link -o "$work\base.apk" -I $jar --manifest "$root\AndroidManifest.xml" `
    --java "$work\gen" --min-sdk-version 21 --target-sdk-version 35 --version-code 1 --version-name 1.0.0 "$work\res.zip"

$sources = @(Get-ChildItem "$root\src", "$work\gen" -Recurse -Filter *.java | ForEach-Object FullName)
Run javac --release 17 -nowarn -encoding UTF-8 -classpath $jar -d "$work\classes" @sources
$classes = @(Get-ChildItem "$work\classes" -Recurse -Filter *.class | ForEach-Object FullName)
Run "$BuildTools\d8.bat" --release --min-api 21 --lib $jar --output "$work\dex" @classes

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::Open("$work\base.apk", 'Update')
try {
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$work\dex\classes.dex", 'classes.dex') | Out-Null
    foreach ($abi in 'arm64-v8a', 'armeabi-v7a', 'x86_64', 'x86') {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$work\lib\$abi\libtorvi.so", "lib/$abi/libtorvi.so") | Out-Null
    }
} finally { $zip.Dispose() }

Run "$BuildTools\zipalign.exe" -p -f 4 "$work\base.apk" "$work\aligned.apk"

$ks = Join-Path $root 'keystore\torvi.jks'
$pwFile = Join-Path $root 'keystore\password.txt'
if (-not (Test-Path $ks)) {
    New-Item -ItemType Directory -Force (Split-Path $ks) | Out-Null
    $pw = -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 24 | ForEach-Object { [char]$_ })
    Set-Content -Path $pwFile -Value $pw -NoNewline -Encoding ascii
    Run keytool -genkeypair -keystore $ks -storepass $pw -keypass $pw -alias torvi -keyalg RSA -keysize 3072 `
        -validity 10000 -dname 'CN=Torvi' -noprompt
}
$pw = Get-Content $pwFile -Raw
$outFull = [IO.Path]::GetFullPath($Out)
Run "$BuildTools\apksigner.bat" sign --ks $ks --ks-pass "pass:$pw" --ks-key-alias torvi --out $outFull "$work\aligned.apk"
Run "$BuildTools\apksigner.bat" verify $outFull
Remove-Item "$outFull.idsig" -ErrorAction SilentlyContinue
Get-Item $outFull
