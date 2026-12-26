param([switch]$Preview)
$ErrorActionPreference = 'Stop'
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $csc)) { throw 'The .NET Framework x64 compiler is required.' }
Push-Location -LiteralPath $PSScriptRoot
try {
    [IO.Directory]::CreateDirectory("$PSScriptRoot\dist") | Out-Null
    Add-Type -AssemblyName System.Drawing
    # Generate the icon at each target size from two usage arcs.
    $ico = [IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\dist\helper.ico"))
    $bits = [IO.MemoryStream]::new()
    try {
        $sizes = @(16,20,24,32,40,48,64,128,256)
        $ico.Write([uint16]0); $ico.Write([uint16]1); $ico.Write([uint16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        foreach ($size in $sizes) {
            $bmp = [Drawing.Bitmap]::new($size,$size)
            $g = [Drawing.Graphics]::FromImage($bmp)
            $g.SmoothingMode = 'AntiAlias'
            $g.ScaleTransform($size/64,$size/64)
            $g.FillEllipse([Drawing.Brushes]::MidnightBlue,0,0,64,64)
            $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(94,225,185),7)
            $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
            $g.DrawArc($pen,9,9,46,46,45,268)
            $pen.Color = [Drawing.Color]::FromArgb(134,179,255)
            $g.DrawArc($pen,21,21,22,22,45,205)
            $g.Dispose(); $pen.Dispose()
            $stream = [IO.MemoryStream]::new()
            $bmp.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
            $ico.Write([byte]($size%256)); $ico.Write([byte]($size%256)); $ico.Write([uint16]0)
            $ico.Write([uint16]1); $ico.Write([uint16]32)
            $ico.Write([int]$stream.Length); $ico.Write([int]$offset)
            $offset += $stream.Length
            $stream.WriteTo($bits)
            $bmp.Dispose(); $stream.Dispose()
        }
        $ico.Write($bits.ToArray())
    } finally { $ico.Dispose(); $bits.Dispose() }
    $flags = @('/nologo','/optimize+','/codepage:65001','/platform:x64','/warnaserror',
        '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:System.Management.dll')
    $src = @('src\CodexHelper.cs','src\HappLink.cs','src\Feed.cs','src\Paths.cs','src\Widget.cs','src\MiniWidget.cs','src\WindowsStartup.cs')
    & $csc @flags /target:winexe /win32icon:dist\helper.ico /out:dist\CodexHelper.exe @src
    if ($LASTEXITCODE) { throw 'Build failed' }
    & $csc @flags /target:exe /main:Test /out:dist\Test.exe @src tests\Test.cs tests\CheckHapp.cs tests\Preview.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    & .\dist\Test.exe
    if ($LASTEXITCODE) { throw 'Tests failed' }
    if ($Preview) {
        & .\dist\Test.exe --preview
        if ($LASTEXITCODE) { throw 'Preview failed' }
    }
} finally { Pop-Location }
