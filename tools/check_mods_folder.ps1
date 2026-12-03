# check_mods_folder.ps1
# 只读检查，不改任何文件。
#
# 背景：worktree 文件夹名如果不是 "...\<名>\ArcaneResonance" 这种嵌套形式（比如直接叫 s3c），
# tModLoader 打包时会按文件夹名当 mod 名，生成一个体积和 ArcaneResonance.tmod 接近、
# 但内部名对不上程序集名的 tmod（进游戏报"模组名称 X 与程序集名称 ArcaneResonance 不匹配"）。
# 这个脚本扫 Mods 目录，把看起来像这种误打包产物的 tmod 列出来，人工确认后手动删。
#
# 用法：pwsh -File tools\check_mods_folder.ps1
# 可选：-ModsDir 指定别的 Mods 目录（默认是本机 tModLoader 的 Mods 目录）。

param(
	[string]$ModsDir = "$env:USERPROFILE\Documents\My Games\Terraria\tModLoader\Mods",
	[string]$OwnModName = 'ArcaneResonance'
)

if (-not (Test-Path $ModsDir)) {
	Write-Error "找不到 Mods 目录：$ModsDir"
	exit 1
}

$enabledJsonPath = Join-Path $ModsDir 'enabled.json'
$knownNames = @($OwnModName)
if (Test-Path $enabledJsonPath) {
	$enabledList = Get-Content $enabledJsonPath -Raw | ConvertFrom-Json
	$knownNames += $enabledList
} else {
	Write-Warning "找不到 enabled.json：$enabledJsonPath（已知 mod 名单不完整，可能漏报或误报）"
}
$knownSet = $knownNames | Select-Object -Unique

$ownTmodPath = Join-Path $ModsDir "$OwnModName.tmod"
$ownSize = 0
if (Test-Path $ownTmodPath) {
	$ownSize = (Get-Item $ownTmodPath).Length
} else {
	Write-Warning "找不到 $OwnModName.tmod，体积比对这一项会跳过"
}

# shortcut: 只按"短名+字母数字"猜分支名（a1、s3c、r5b、codex、copy2 这类），不解析 tmod 内部文件头。
# 真的引入了撞名的短名新 mod 再升级：改成读 tmod 二进制里的 name 字段精确比对。
$branchNamePattern = '^(a|b|c|f|m|r|s)\d{0,2}[a-z]{0,3}\d{0,2}$|^(ui|int|copy\d?|codex)$'
$sizeToleranceRatio = 0.5

$tmodFiles = Get-ChildItem $ModsDir -Filter '*.tmod' -File
$suspects = @()

foreach ($tmodFile in $tmodFiles) {
	$baseName = $tmodFile.BaseName
	if ($knownSet -contains $baseName) { continue }

	$looksLikeBranchName = $baseName -match $branchNamePattern
	# 体积接近这一条只对"短名字"生效：真实 mod 名字一般比分支代号长很多，
	# 不加长度限制会把体积相近的正常 mod（哪怕当前没启用）也报成疑似。
	$sizeCloseToOwn = $false
	if ($ownSize -gt 0 -and $baseName.Length -le 8) {
		$sizeDiffRatio = [math]::Abs($tmodFile.Length - $ownSize) / $ownSize
		$sizeCloseToOwn = $sizeDiffRatio -le $sizeToleranceRatio
	}

	if ($looksLikeBranchName -or $sizeCloseToOwn) {
		$suspects += [PSCustomObject]@{
			文件        = $tmodFile.Name
			体积字节    = $tmodFile.Length
			像分支名    = $looksLikeBranchName
			体积接近本mod = $sizeCloseToOwn
			修改时间    = $tmodFile.LastWriteTime
		}
	}
}

if ($suspects.Count -eq 0) {
	Write-Host "OK：Mods 目录没有发现疑似误打包的 tmod。" -ForegroundColor Green
} else {
	Write-Host "警告：发现 $($suspects.Count) 个疑似误打包的 tmod，人工确认后手动删除：" -ForegroundColor Yellow
	$suspects | Format-Table -AutoSize
}

if (Test-Path $enabledJsonPath) {
	$enabledList = Get-Content $enabledJsonPath -Raw | ConvertFrom-Json
	$suspectEnabled = $enabledList | Where-Object { $_ -ne $OwnModName -and $_ -match $branchNamePattern }
	if ($suspectEnabled) {
		Write-Host "警告：enabled.json 里有疑似分支名条目：$($suspectEnabled -join ', ')" -ForegroundColor Yellow
	}
}
