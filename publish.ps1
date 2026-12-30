#Requires -Version 5.1
<#
.SYNOPSIS
  发布 便捷截屏小工具（xhai-screen-capture）v0.24.0 的 Windows x64 自包含单文件版本到 dist\win-x64\XhaiScreenCapture.exe，
  生成便携版 zip（dist\XhaiScreenCapture-<版本>-portable-win-x64.zip：exe + portable.txt + 便携版说明.txt）、
  编译 Inno Setup 安装包（dist\XhaiScreenCapture-Setup-<版本>.exe）并生成在线更新清单 dist\latest.json（version/url/sha256/size/notes/minVersion/force/publishedAt）。
.DESCRIPTION
  - Release + win-x64 + self-contained（目标机器无需安装 .NET 运行时）；
  - 单文件、压缩、原生库随包自解压（WPF/WinForms 单文件必需 IncludeNativeLibrariesForSelfExtract）；
  - 不生成调试符号，输出目录仅保留 XhaiScreenCapture.exe；
  - 使用 Inno Setup 6（ISCC.exe）编译安装包后，以最终安装包计算 sha256/size 并写入 dist\latest.json。
#>
param(
    [switch]$SkipVerify,
    [string]$Notes = '',
    [string]$MinVersion = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root 'src\XhaiScreenCapture.App\XhaiScreenCapture.App.csproj'
$outputDir = Join-Path $root 'dist\win-x64'

function Get-Sha256Hex([string]$path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $stream = [System.IO.File]::OpenRead($path)
    try { return ([System.BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-', '') } finally { $stream.Dispose(); $sha.Dispose() }
}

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

# ---- v0.20 便携版 zip：自包含单文件 exe + 空 portable.txt 标记 + 便携版说明.txt ----
$csprojText = Get-Content -LiteralPath $project -Raw -Encoding UTF8
$versionMatch = [regex]::Match($csprojText, '<Version>\s*([^<]+?)\s*</Version>')
if (-not $versionMatch.Success) {
    throw '无法从 csproj 读取 <Version>'
}
$version = $versionMatch.Groups[1].Value.Trim()
$distDir = Join-Path $root 'dist'
$portableZip = Join-Path $distDir ("XhaiScreenCapture-{0}-portable-win-x64.zip" -f $version)
$stageDir = Join-Path $env:TEMP ("XhaiScreenCapture-portable-stage-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null
try {
    Copy-Item -LiteralPath $exe -Destination (Join-Path $stageDir 'XhaiScreenCapture.exe') -Force
    # portable.txt 必须为空文件（仅作为存在性标记）。
    [System.IO.File]::WriteAllBytes((Join-Path $stageDir 'portable.txt'), [byte[]]@())
    $note = @"
便捷截屏小工具 v$version 便携版说明
====================================
1. 解压即用：本压缩包内为自包含单文件 XhaiScreenCapture.exe，无需安装 .NET 运行时，直接双击运行即可。
2. 数据位置：只要 exe 同目录保留 portable.txt 空标记文件，程序就会把全部用户数据保存到 exe 同目录的 XhaiScreenCapture-data\ 目录中（包括 settings.json、app.log、history\、pins\、actions\ 等），不会写入 %APPDATA% 或 %LOCALAPPDATA%。
3. 便携标记：请勿删除 portable.txt；如果删除它再运行，同一个 exe 将按安装版路径使用 %APPDATA%\XhaiScreenCapture 与 %LOCALAPPDATA%\XhaiScreenCapture。
4. 清理/迁移：关闭程序后，直接删除整个解压目录即可完成清理；把整个目录（连同 XhaiScreenCapture-data\）复制到 U 盘或另一台电脑即可迁移设置、历史与贴图。
5. 开机自启：便携版若开启开机自启，仍写入当前 exe 的完整路径；移动目录后请重新保存设置。
"@
    $utf8Bom = New-Object System.Text.UTF8Encoding($true)
    [System.IO.File]::WriteAllText((Join-Path $stageDir '便携版说明.txt'), $note, $utf8Bom)

    if (Test-Path -LiteralPath $portableZip) {
        Remove-Item -LiteralPath $portableZip -Force
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($stageDir, $portableZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
} finally {
    if (Test-Path -LiteralPath $stageDir) {
        Remove-Item -LiteralPath $stageDir -Recurse -Force
    }
}

# 校验 zip 根目录清单：恰好 XhaiScreenCapture.exe、portable.txt、便携版说明.txt 三个文件，且 portable.txt 为 0 字节。
$zip = [System.IO.Compression.ZipFile]::OpenRead($portableZip)
try {
    $entryNames = @($zip.Entries | ForEach-Object { $_.FullName } | Sort-Object)
    $expectedNames = @('portable.txt', 'XhaiScreenCapture.exe', '便携版说明.txt') | Sort-Object
    if (($entryNames -join '|') -ne ($expectedNames -join '|')) {
        throw ("便携版 zip 文件清单不符合预期: " + ($entryNames -join ', '))
    }
    $markerEntry = $zip.Entries | Where-Object { $_.FullName -eq 'portable.txt' }
    if ($markerEntry.Length -ne 0) {
        throw "portable.txt 必须为空文件，实际 $($markerEntry.Length) 字节"
    }
    $zipExeEntry = $zip.Entries | Where-Object { $_.FullName -eq 'XhaiScreenCapture.exe' }
    if ($zipExeEntry.Length -ne $exeItem.Length) {
        throw "zip 内 exe 大小与发布产物不一致: $($zipExeEntry.Length) != $($exeItem.Length)"
    }
} finally {
    $zip.Dispose()
}

$zipItem = Get-Item -LiteralPath $portableZip
$shaZip = [System.Security.Cryptography.SHA256]::Create()
$zipStream = [System.IO.File]::OpenRead($portableZip)
try { $zipHash = ([System.BitConverter]::ToString($shaZip.ComputeHash($zipStream))).Replace('-', '') } finally { $zipStream.Dispose(); $shaZip.Dispose() }
Write-Host ("[publish] 便携版 zip: {0}" -f $portableZip)
Write-Host ("[publish] 便携版 zip 大小: {0:N2} MB ({1} bytes)" -f ($zipItem.Length / 1MB), $zipItem.Length)
Write-Host ("[publish] 便携版 zip 文件清单: {0}" -f (($expectedNames | Sort-Object) -join ', '))
Write-Host "[publish] 便携版 zip SHA256: $zipHash"

# ---- v0.23：编译 Inno Setup 安装包并生成 dist\latest.json（sha256/size 取最终 Setup exe） ----
$issPath = Join-Path $root 'installer\xhai-screen-capture.iss'
$iscc = 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
if (-not (Test-Path -LiteralPath $iscc)) {
    $isccCmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if (-not $isccCmd) {
        throw '未找到 Inno Setup 6 的 ISCC.exe（C:\Program Files (x86)\Inno Setup 6\ISCC.exe 或 PATH）。'
    }
    $iscc = $isccCmd.Source
}
if (-not (Test-Path -LiteralPath $issPath)) {
    throw "缺少安装脚本 $issPath"
}
Write-Host "[publish] ISCC: $iscc"
& $iscc $issPath
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup 编译失败，退出码 $LASTEXITCODE"
}
$setupExe = Join-Path $distDir ("XhaiScreenCapture-Setup-{0}.exe" -f $version)
if (-not (Test-Path -LiteralPath $setupExe)) {
    throw "未生成安装包 $setupExe"
}
$setupItem = Get-Item -LiteralPath $setupExe
$setupSha = Get-Sha256Hex $setupExe
Write-Host ("[publish] 安装包: {0}  大小: {1:N2} MB ({2} bytes)  SHA256: {3}" -f $setupExe, ($setupItem.Length / 1MB), $setupItem.Length, $setupSha)

if ([string]::IsNullOrWhiteSpace($Notes)) {
    $Notes = "便捷截屏小工具 v$version 更新：设置体验修复（切换界面语言 / 外观主题 / 界面字体即时预览，取消或关闭彻底还原不写盘；热键被占用不再阻塞保存，保存时自动留空禁用并提示，可重新录制）；工具栏两行左对齐紧挨排列、保存/完成/取消右对齐贴第二行右端；颜色组新增自定义颜色选择器（HSV / HEX / RGB、最近 5 色、持久化）；全功能 Review 与稳定性改进；保持 v0.1–v0.23 全部功能。"
}
$publishedAt = (Get-Date).ToString('yyyy-MM-dd')
$downloadUrl = "https://github.com/chengshx/xhai-screen-capture/releases/download/v$version/XhaiScreenCapture-Setup-$version.exe"
$latestObject = [ordered]@{
    version = $version
    url = $downloadUrl
    sha256 = $setupSha.ToLowerInvariant()
    size = [long]$setupItem.Length
    notes = $Notes
    minVersion = $MinVersion.Trim()
    force = $false
    publishedAt = $publishedAt
}
$latestJson = $latestObject | ConvertTo-Json -Depth 4
$latestPath = Join-Path $distDir 'latest.json'
[System.IO.File]::WriteAllText($latestPath, $latestJson + "`n", (New-Object System.Text.UTF8Encoding($false)))
Write-Host "[publish] latest.json: $latestPath"
Write-Host ("[publish] latest.json version={0} size={1} force=False publishedAt={2} minVersion={3} sha256={4}" -f $version, $setupItem.Length, $publishedAt, $MinVersion.Trim(), $setupSha.ToLowerInvariant())
Write-Host ("[publish] latest.json url: {0}" -f $downloadUrl)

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
