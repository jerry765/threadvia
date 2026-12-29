param(
    [string]$Output = (Join-Path $PSScriptRoot 'dist\Threadvia.exe')
)
$ErrorActionPreference = 'Stop'
$SourceDir = $PSScriptRoot
$Version = '1.0.4258.31'
$Sdk = Join-Path $PSScriptRoot "sdk\$Version"
$Compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $Compiler)) {
    throw 'The 64-bit .NET Framework C# compiler is required.'
}
$Resources = @(
    'lib/net462/Microsoft.Web.WebView2.Core.dll'
    'lib/net462/Microsoft.Web.WebView2.WinForms.dll'
    'runtimes/win-x64/native/WebView2Loader.dll'
    'LICENSE.txt'
    'NOTICE.txt'
)
if ($Resources | Where-Object { -not (Test-Path -LiteralPath (Join-Path $Sdk ([IO.Path]::GetFileName($_)))) }) {
    New-Item -ItemType Directory -Force -Path $Sdk | Out-Null
    $Package = Join-Path $Sdk 'webview2.nupkg'
    $Url = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$Version/microsoft.web.webview2.$Version.nupkg"
    Write-Host "Restoring Microsoft.Web.WebView2 $Version from NuGet..."
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $Package
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $Zip = [IO.Compression.ZipFile]::OpenRead($Package)
    try {
        foreach ($Path in $Resources) {
            $File = $Zip.GetEntry($Path)
            [IO.Compression.ZipFileExtensions]::ExtractToFile($File, (Join-Path $Sdk $File.Name), $true)
        }
    } finally {
        $Zip.Dispose()
        Remove-Item -LiteralPath $Package
    }
}
$Output = [IO.Path]::GetFullPath($Output)
New-Item -ItemType Directory -Path (Split-Path -Parent $Output) -Force | Out-Null
$Flags = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/langversion:5',"/out:$Output")
foreach ($ref in @('System','System.Core','System.Web','System.Web.Extensions','System.Drawing','System.Windows.Forms','System.IO.Compression','System.IO.Compression.FileSystem','System.Xml','System.Xml.Linq','System.Data','Microsoft.CSharp')) {
    $Flags += "/reference:$ref.dll"
}
foreach ($dll in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll')) {
    $Flags += "/reference:$Sdk\$dll"
}
foreach ($file in $Resources) {
    $file = [IO.Path]::GetFileName($file)
    $Flags += "/resource:$Sdk\$file,$file"
}
$Flags += "/resource:$SourceDir\index.html,index.html"
$Flags += "/resource:$SourceDir\LICENSE,Threadvia.LICENSE"
$Flags += "/win32icon:$SourceDir\threadvia.ico"
$Flags += @("$SourceDir\Host.cs", "$SourceDir\Data.cs", "$SourceDir\History.cs")
& $Compiler @Flags
if ($LASTEXITCODE -ne 0) { throw "Build failed (csc $LASTEXITCODE)." }
Get-Item -LiteralPath $Output | Select-Object FullName, Length
