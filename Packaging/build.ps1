param([switch]$Smoke,[string]$SigningThumbprint="")
function Protect-OmviaFile([string]$File) {
    if (!$SigningThumbprint) { return }
    if ($SigningThumbprint -notmatch '^[0-9a-fA-F]{40}$') {throw 'Invalid certificate thumbprint'}
    $cert=Get-Item -LiteralPath "Cert:\CurrentUser\My\$SigningThumbprint"
    $signature=Set-AuthenticodeSignature -LiteralPath $File -Certificate $cert -HashAlgorithm SHA256
    if ($signature.Status -ne 'Valid' -or (Get-AuthenticodeSignature -LiteralPath $File).Status -ne 'Valid') {throw 'Signing failed'}
}
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
function Invoke-ReleaseStep {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program returned $LASTEXITCODE" }
}
$python = Join-Path $root '.venv\Scripts\python.exe'
if (!(Test-Path -LiteralPath $python)) { throw 'Create the project .venv and sync requirements.txt first.' }
$work = Join-Path $PSScriptRoot 'work'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$archive = Join-Path $work 'inno.tgz'
if (!(Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest 'https://registry.npmjs.org/innosetup/-/innosetup-6.4.1.tgz' -OutFile $archive
}
if ((Get-FileHash -LiteralPath $archive).Hash -ne 'FC36B763A729C8964416552D733F4864AC4A4934D0A6569E20C2FEB4C29B9684') {
    throw 'Compiler archive hash mismatch'
}
Invoke-ReleaseStep 'tar.exe' @('-xf',$archive,'-C',$work)
$compiler = Join-Path $work 'package\bin\ISCC.exe'
if ((Get-AuthenticodeSignature -LiteralPath $compiler).Status -ne 'Valid') { throw 'Invalid Inno Setup compiler signature' }
Invoke-ReleaseStep 'dotnet' @('build','Checks','-c','Release','-warnaserror')
Invoke-ReleaseStep $python @('Packaging\test_logs.py')
Invoke-ReleaseStep 'dotnet' @('build','Native','-c','Release','-o',(Join-Path $work 'compile'),'-warnaserror')
Invoke-ReleaseStep $python @('check_mcp.py','--offline')
$native = Join-Path $work 'native'
if (Test-Path -LiteralPath $native) {
    $actual = (Resolve-Path -LiteralPath $native).Path
    if ($actual -ne (Join-Path $root 'Packaging\work\native') -or (Get-Item -LiteralPath $actual).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {
        throw 'Unexpected publish directory'
    }
    Remove-Item -LiteralPath $actual -Recurse -Force
}
Invoke-ReleaseStep 'dotnet' @('publish','Native','-c','Release','-r','win-x64','--self-contained','true','-o',$native,
    '-p:RuntimeFrameworkVersion=10.0.16','-p:DebugType=None','-p:DebugSymbols=false','-warnaserror')
$practice=Join-Path $work 'practice'
Invoke-ReleaseStep 'dotnet' @('publish','Practice','-c','Release','-r','win-x64','--self-contained','true','-o',$practice,
    '-p:RuntimeFrameworkVersion=10.0.16','-p:DebugType=None','-p:DebugSymbols=false','-warnaserror')
foreach($suffix in 'exe','dll','deps.json','runtimeconfig.json'){
    Copy-Item -LiteralPath (Join-Path $practice ("OmviaPractice."+$suffix)) -Destination $native
}
Protect-OmviaFile (Join-Path $native 'OmviaPractice.exe')
Protect-OmviaFile (Join-Path $native 'Omvia.exe')
Invoke-ReleaseStep $python @('Packaging\stage.py')
$before=$env:LOCALAPPDATA
$env:LOCALAPPDATA=Join-Path $work ('verification-'+[guid]::NewGuid())
try {
Invoke-ReleaseStep (Join-Path $work 'app\runtime\python.exe') @('-I','-B','Packaging\work\app\connect.py','check')
Invoke-ReleaseStep $python @('Packaging\test_safety.py',(Join-Path $work 'app\engine\Omvia.exe'))
} finally { $env:LOCALAPPDATA=$before }
New-Item -ItemType Directory -Force -Path (Join-Path $root 'release') | Out-Null
Invoke-ReleaseStep $compiler @('/Q','Packaging\Omvia.iss')
$setup = Get-Item -LiteralPath 'release\Omvia-Setup-3.0.0-beta.1-x64.exe'
Protect-OmviaFile $setup.FullName
Invoke-ReleaseStep $python @('Packaging\portable.py')
$exportDir=Join-Path $work ('export-'+[guid]::NewGuid())
try {
    $env:LOCALAPPDATA=$exportDir
    Invoke-ReleaseStep (Join-Path $work 'app\runtime\python.exe') @('-I','-B','Packaging\work\app\connect.py','extension')
    Move-Item -LiteralPath (Join-Path $exportDir 'Omvia\Extensions\Omvia.mcpb') -Destination (Join-Path $root 'release\Omvia-3.0.0-beta.1.mcpb') -Force
} finally { $env:LOCALAPPDATA=$before }
if ($Smoke) {
    Invoke-ReleaseStep $python @('Packaging\smoke.py')
    Invoke-ReleaseStep $python @('Packaging\test_portable.py')
}
$lines=Get-Item -LiteralPath $setup.FullName,'release\Omvia-Portable-3.0.0-beta.1-x64.zip','release\Omvia-3.0.0-beta.1.mcpb' | ForEach-Object {
    "$((Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant())  $($_.Name)"
}
Set-Content -LiteralPath (Join-Path $setup.DirectoryName 'SHA256SUMS-3.0.0-beta.1.txt') -Encoding Ascii -Value $lines
Write-Output "Ready: $($setup.FullName)"
