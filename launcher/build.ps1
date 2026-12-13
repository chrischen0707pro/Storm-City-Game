# Builds "Storm City.exe" with the C# compiler that comes with Windows.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$here\icon.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$here\Storm City.exe" "$here\Launcher.cs"
