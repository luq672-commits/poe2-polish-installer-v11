$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force release | Out-Null
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /unsafe /optimize+ /platform:x64 /resource:pl.gz,pl.gz /out:release/PoE2-PL-EN-V11.exe Setup.cs
if($LASTEXITCODE){throw 'build failed'}

