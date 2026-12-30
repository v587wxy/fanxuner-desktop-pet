$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$ids = 4,5,6,10,12,14,407,410,413,416,419,422,425,428,670,674,677,681,684
$resources = foreach ($id in $ids) {
    if (!(Test-Path "assets\$id.png")) { throw "Missing assets. Run python tools/extract.py first." }
    "/resource:assets\$id.png,$id.png"
}
New-Item -ItemType Directory -Force dist | Out-Null
& $compiler /nologo /target:winexe /optimize+ /out:dist\Fanxuner.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll @resources Pet.cs
if ($LASTEXITCODE) { throw 'Compilation failed' }
