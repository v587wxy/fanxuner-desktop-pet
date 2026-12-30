$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$ids = Select-String -Path clips.txt -Pattern '(\d+):\d+' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
$resources = foreach ($id in $ids) {
    if (!(Test-Path "assets\$id.png")) { throw "Missing assets. Run python tools/extract.py first." }
    "/resource:assets\$id.png,$id.png"
}
New-Item -ItemType Directory -Force dist | Out-Null
& $compiler /nologo /target:winexe /optimize+ /out:dist\Fanxuner-v0.2.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:clips.txt,clips.txt @resources Pet.cs
if ($LASTEXITCODE) { throw 'Compilation failed' }
# Use the stock Windows PowerShell host for compression, including in embedded shells.
$pack = {
    $ErrorActionPreference = 'Stop'
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $root = (Get-Location).Path
    $path = Join-Path $root 'dist\Fanxuner-v0.2-win-x64.zip'
    $stream = [IO.File]::Create($path)
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create, $true, [Text.Encoding]::UTF8)
        try {
            foreach ($file in 'dist\Fanxuner-v0.2.exe','使用说明.txt','LICENSE') {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $root $file), (Split-Path $file -Leaf))
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
}
& "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command $pack
if ($LASTEXITCODE) { throw 'Packaging failed' }
