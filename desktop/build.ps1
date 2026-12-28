# Run with PowerShell 7 on Windows x64. Does not install into the game.
[CmdletBinding()]
param([string]$Package,[string]$OutDir)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$version=(Get-Content -LiteralPath "$root/version.txt" -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') {throw 'Unexpected version'}
# Installer releases can change without changing the payload or its ZIP prefix.
$displayVersion=(Get-Content -LiteralPath "$PSScriptRoot/version.txt" -Raw).Trim()
if ($displayVersion -cnotmatch ('^'+[regex]::Escape($version)+'(?:-fix([1-9][0-9]{0,4}))?$')) {
    throw 'Installer version must match the payload version with an optional -fixN suffix'
}
$revision=[int]$Matches[1]
if ($revision -gt 65534) {throw 'Installer revision exceeds the Windows file version limit'}
if (!$Package){$Package="$root/build/OstraCN-$version.zip"}
if (!$OutDir){$OutDir="$root/build"}
$archive=(Resolve-Path -LiteralPath $Package).Path
$directory=[IO.Directory]::CreateDirectory($OutDir).FullName
$output=Join-Path $directory "OstraCN-Setup-$displayVersion.exe"
$sha=(Get-FileHash -LiteralPath $archive).Hash
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try {
    $prefix="OstraCN-$version/"
    $names=@{}
    $longest=0
    foreach ($entry in $zip.Entries) {
        if (!$entry.FullName.StartsWith($prefix,[StringComparison]::Ordinal) -or $entry.FullName -match '[:\\]|(?:^|/)\.\.?(?:$|/)' -or $names.ContainsKey($entry.FullName)) {throw 'Invalid archive'}
        $names[$entry.FullName]=$true
        $longest=[math]::Max($longest,($entry.FullName.Length-$prefix.Length))
    }
    $stream=$zip.GetEntry($prefix+'checksums.json').Open()
    try {$manifest=(Get-FileHash -InputStream $stream).Hash} finally {$stream.Dispose()}
    $stream=$zip.GetEntry($prefix+'setup.ps1').Open()
    try {
        if ((Get-FileHash -InputStream $stream).Hash -cne (Get-FileHash -LiteralPath "$root/installer/setup.ps1").Hash){throw 'Setup script mismatch'}
    }finally{$stream.Dispose()}
}finally{$zip.Dispose()}
$meta=Join-Path $directory ('Bundle-'+[guid]::NewGuid().ToString('N')+'.cs')
$ico=[IO.Path]::ChangeExtension($meta,'ico')
try {
    $source='[assembly: System.Reflection.AssemblyVersion("'+$version+'.0")]'+
        '[assembly: System.Reflection.AssemblyFileVersion("'+$version+'.'+$revision+'")]'+
        '[assembly: System.Reflection.AssemblyInformationalVersion("'+$displayVersion+'")]'+
        'namespace OstraCNSetup { internal static class Bundle {'+
        'internal const string DisplayVersion="'+$displayVersion+'";'+
        'internal const int LongestPath='+$longest+';'+
        'internal const string Version="'+$version+'", SHA256="'+$sha+'", Manifest="'+$manifest+'"; } }'
    [IO.File]::WriteAllText($meta,$source)
    # PNG-compressed, single-frame ICO with the original pixel art.
    $png=[IO.File]::ReadAllBytes("$root\art\byayoi.png")
    if ($png[19] -ne 34 -or $png[23] -ne 34){throw 'Unexpected logo size'}
    $header=[byte[]](0,0,1,0,1,0,34,34,0,0,1,0,32,0)+[BitConverter]::GetBytes($png.Length)+[BitConverter]::GetBytes([int]22)
    [IO.File]::WriteAllBytes($ico,($header+$png))
    $compiler=Join-Path $env:windir 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    & $compiler /nologo /utf8output /target:winexe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ "/out:$output" "/win32manifest:$PSScriptRoot\app.manifest" "/win32icon:$ico" /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/resource:$archive,OstraCN.zip" "/resource:$root\art\preview.png,Cover.png" "$PSScriptRoot\Setup.cs" "$PSScriptRoot\Window.cs" $meta
    if ($LASTEXITCODE) {throw 'Compilation failed'}
    Get-FileHash -LiteralPath $output
}finally{
    foreach($file in $meta,$ico) {
        if([IO.Path]::GetDirectoryName($file) -ceq $directory -and [IO.File]::Exists($file)){ Remove-Item -LiteralPath $file }
    }
}
