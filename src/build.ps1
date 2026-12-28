param([string]$OutDir=$PSScriptRoot,[string]$TestFile="",[string]$Entry="Shtrih.Start")
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
 $fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
 $compiler = "$fx\csc.exe"
 if (-not (Test-Path -LiteralPath $compiler)) { throw "Windows .NET Framework 4.8 required." }
 $out = [System.IO.Path]::GetFullPath($OutDir)
 [System.IO.Directory]::CreateDirectory($out) | Out-Null
 $refs = @("System.Xaml.dll","System.Xml.dll","System.dll","System.Core.dll","System.Security.dll","System.Drawing.dll","System.Windows.Forms.dll","System.Web.Extensions.dll","System.Net.Http.dll","$fx\WPF\PresentationFramework.dll","$fx\WPF\PresentationCore.dll","$fx\WPF\WindowsBase.dll","$fx\WPF\UIAutomationClient.dll","$fx\WPF\UIAutomationTypes.dll")
 $options = @('/nologo','/codepage:65001','/utf8output','/optimize+','/platform:x64','/resource:motion.bin,motion','/resource:Panel.xaml,panel','/win32manifest:app.manifest',"/main:$Entry")
 foreach ($ref in $refs) { $options += "/r:$ref" }
 if (Test-Path -LiteralPath 'Shtrih.ico') { $options += '/win32icon:Shtrih.ico' }
 $files = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs').FullName
 if($TestFile) { $files += $TestFile; $options += '/target:exe'; $name='Test.exe' }
 else { $options += '/target:winexe'; $name='Shtrih.exe' }
 $options += "/out:$out\$name"
 & $compiler @options @files
 if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
 Write-Output "OK $out\$name"
}finally{Pop-Location}
