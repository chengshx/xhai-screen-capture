#Requires -Version 5.1
<#
.SYNOPSIS
  发布 便捷截屏小工具（xhai-screen-capture）v0.13.0 的 Windows x64 自包含单文件版本到 dist\win-x64\XhaiScreenCapture.exe。
.DESCRIPTION
  - Release + win-x64 + self-contained（目标机器无需安装 .NET 运行时）；
  - 单文件、压缩、原生库随包自解压（WPF/WinForms 单文件必需 IncludeNativeLibrariesForSelfExtract）；
  - 不生成调试符号，输出目录仅保留 XhaiScreenCapture.exe。
#>
param(
    [switch]$SkipVerify
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root 'src\XhaiScreenCapture.App\XhaiScreenCapture.App.csproj'
$outputDir = Join-Path $root 'dist\win-x64'

function Resolve-Dotnet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $userDotnet = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
    if (Test-Path $userDotnet) {
        if (-not $env:DOTNET_ROOT) { $env:DOTNET_ROOT = Split-Path -Parent $userDotnet }
        return $userDotnet
    }
    throw '未找到 dotnet。请安装 .NET 10 SDK，或将 dotnet 加入 PATH / 安装到 %USERPROFILE%\.dotnet。'
}

$dotnet = Resolve-Dotnet
Write-Host "[publish] dotnet: $dotnet"
Write-Host "[publish] project: $project"
Write-Host "[publish] output:  $outputDir"

if (Test-Path $outputDir) {
    Remove-Item -Recurse -Force $outputDir
}
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

$publishArgs = @(
    'publish', $project,
    '-c', 'Release',
    '-r', 'win-x64',
    '--self-contained', 'true',
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:EnableCompressionInSingleFile=true',
    '-p:DebugType=None',
    '-p:DebugSymbols=false',
    '-o', $outputDir
)

Write-Host "[publish] dotnet $($publishArgs -join ' ')"
& $dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish 失败，退出码 $LASTEXITCODE"
}

$exe = Join-Path $outputDir 'XhaiScreenCapture.exe'
if (-not (Test-Path $exe)) {
    throw "发布输出缺少 $exe"
}

$files = @(Get-ChildItem -LiteralPath $outputDir -File)
$exeItem = Get-Item -LiteralPath $exe
$sha = [System.Security.Cryptography.SHA256]::Create()
$stream = [System.IO.File]::OpenRead($exe)
try { $hash = ([System.BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-', '') } finally { $stream.Dispose(); $sha.Dispose() }
Write-Host ("[publish] 输出文件数: {0}" -f $files.Count)
Get-ChildItem -LiteralPath $outputDir -File | ForEach-Object {
    Write-Host ("[publish]   {0}  {1:N1} MB" -f $_.Name, ($_.Length / 1MB))
}
Write-Host ("[publish] XhaiScreenCapture.exe 大小: {0:N2} MB ({1} bytes)" -f ($exeItem.Length / 1MB), $exeItem.Length)
Write-Host "[publish] SHA256: $hash"

# 自包含单文件目录中不应残留 runtimeconfig.json / deps.json / pdb（否则说明不是单文件发布）。
foreach ($unexpected in @('XhaiScreenCapture.runtimeconfig.json', 'XhaiScreenCapture.deps.json', 'XhaiScreenCapture.pdb')) {
    if (Test-Path (Join-Path $outputDir $unexpected)) {
        throw "发布目录出现非单文件产物: $unexpected"
    }
}

if (-not $SkipVerify) {
    # 干净环境启动冒烟：清空 DOTNET_ROOT 并把 PATH 缩到最小，确认自包含单文件可直接运行。
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $exe
    $psi.Arguments = '--version-probe'
    $psi.UseShellExecute = $false
    $psi.WorkingDirectory = $env:TEMP
    $psi.EnvironmentVariables.Remove('DOTNET_ROOT')
    $psi.EnvironmentVariables.Remove('DOTNET_ROOT_X64')
    $psi.EnvironmentVariables['PATH'] = "$env:SystemRoot\System32;$env:SystemRoot"
    $proc = [System.Diagnostics.Process]::Start($psi)
    if (-not $proc.WaitForExit(3000)) {
        $proc.Kill()
        $proc.WaitForExit()
        Write-Host '[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）'
    } elseif ($proc.ExitCode -ne 0) {
        throw "最小环境下启动失败，退出码 $($proc.ExitCode)"
    } else {
        Write-Host '[publish] 冒烟验证：进程在最小环境下启动并退出（通过）'
    }
}

Write-Host '[publish] 完成'
