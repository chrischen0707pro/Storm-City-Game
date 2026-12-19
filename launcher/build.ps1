# Builds "Storm City.exe" with the C# compiler that comes with Windows.
# -Test makes a copy that reads pretend updates from this PC (localhost) instead of GitHub.
param([switch]$Test)
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = "$here\Storm City.exe"; $extra = @()
if ($Test) { $out = "$here\test\Storm City.exe"; $extra = '/define:TEST'; New-Item -ItemType Directory -Force "$here\test" | Out-Null }
# Every version needs its own part in the change log, so the build stops if this one is missing.
$log = Join-Path (Split-Path -Parent $here) 'CHANGELOG.md'
$ver = [regex]::Match([IO.File]::ReadAllText("$here\Launcher.cs"), 'AssemblyVersion\("(\d+\.\d+)').Groups[1].Value
if (-not (Select-String -Path $log -Pattern ("^## Version " + [regex]::Escape($ver) + "( |$)") -Quiet)) { Write-Error "CHANGELOG.md has nothing for version $ver. Add it first."; exit 1 }
$pics = Get-ChildItem "$here\look\*.png" | ForEach-Object { "/resource:" + $_.FullName + "," + $_.Name }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ $extra "/win32icon:$here\icon.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/out:$out" "$here\Launcher.cs" "$here\Updater.cs" "$here\Names.cs" "$here\Look.cs" "$here\Changes.cs" "/resource:$log,CHANGELOG.md" $pics
