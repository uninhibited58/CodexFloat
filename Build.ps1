param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force dist | Out-Null
& "$fw\csc.exe" /nologo /target:winexe /optimize+ /utf8output /win32icon:monitor.ico /out:dist\CodexFloat.exe /reference:System.Web.Extensions.dll /reference:Microsoft.CSharp.dll /reference:System.Xaml.dll /reference:"$fw\WPF\WindowsBase.dll" /reference:"$fw\WPF\PresentationCore.dll" /reference:"$fw\WPF\PresentationFramework.dll" /resource:monitor.ico,monitor.ico /resource:v5\Panel.xaml,Panel.xaml /resource:v5\Center.xaml,Center.xaml v5\App.cs v5\Events.cs
if($LASTEXITCODE){throw '编译失败'}
if($Test){
 $p=Start-Process .\dist\CodexFloat.exe -ArgumentList '--test' -PassThru -Wait -WindowStyle Hidden
 $dir=Join-Path $env:LOCALAPPDATA 'CodexFloat\SelfTest'
 if($p.ExitCode){Get-Content "$dir\error.txt";throw '测试失败'}
 Get-Content "$dir\test.txt"
}
