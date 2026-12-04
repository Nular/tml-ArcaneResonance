# build_locked.ps1
# 编译锁：所有 worktree 都打包到同一个 Mods\ArcaneResonance.tmod，所以同一时刻只允许一个编译。
# 用法：powershell -ExecutionPolicy Bypass -File tools\build_locked.ps1 [-Project <目录>]
# 锁文件：%TEMP%\ArcaneResonance.build.lock，内容两行：持有者目录、开始时间（ISO 8601）。
# 超过 30 分钟的旧锁视为失效，会被清掉。
# 结束时打印：耗时（秒）、dotnet 相关进程的峰值内存合计（MB）。
# shortcut: 峰值内存按 500ms 采样 dotnet/MSBuild/VBCSCompiler 的工作集合计，不含采样间隙内的尖峰；要精确值时改用 Job Object。

param(
	[string]$Project = (Get-Location).Path,
	[int]$StaleMinutes = 30,
	[int]$PollSeconds = 5
)

$lockPath = Join-Path $env:TEMP 'ArcaneResonance.build.lock'
$ownerText = $Project
$haveLock = $false

function TryTakeLock {
	try {
		$stream = [System.IO.File]::Open($lockPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::Read)
		$bytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($ownerText + "`r`n" + (Get-Date).ToString('o') + "`r`n")
		$stream.Write($bytes, 0, $bytes.Length)
		$stream.Close()
		return $true
	} catch [System.IO.IOException] {
		return $false
	}
}

function ClearStaleLock {
	if (-not (Test-Path $lockPath)) { return }
	$info = Get-Item $lockPath -ErrorAction SilentlyContinue
	if ($null -eq $info) { return }
	if (((Get-Date) - $info.LastWriteTime).TotalMinutes -gt $StaleMinutes) {
		Write-Host "旧锁超过 $StaleMinutes 分钟，视为失效，清除。"
		Remove-Item $lockPath -Force -ErrorAction SilentlyContinue
	}
}

try {
	$waitWatch = [System.Diagnostics.Stopwatch]::StartNew()
	while (-not $haveLock) {
		ClearStaleLock
		if (TryTakeLock) {
			$haveLock = $true
		} else {
			$holder = (Get-Content $lockPath -ErrorAction SilentlyContinue) -join ' | '
			Write-Host ("等待编译锁（已等 {0:N0} 秒），当前持有者：{1}" -f $waitWatch.Elapsed.TotalSeconds, $holder)
			Start-Sleep -Seconds $PollSeconds
		}
	}
	Write-Host ("拿到编译锁，等了 {0:N0} 秒。目录：{1}" -f $waitWatch.Elapsed.TotalSeconds, $Project)

	$buildWatch = [System.Diagnostics.Stopwatch]::StartNew()
	$procNames = @('dotnet', 'MSBuild', 'VBCSCompiler')
	$peakBytes = 0
	$proc = Start-Process -FilePath 'dotnet' -ArgumentList @('build', '--no-incremental') -WorkingDirectory $Project -NoNewWindow -PassThru
$null = $proc.Handle # keep the handle so ExitCode is readable after exit
	while (-not $proc.HasExited) {
		$sumBytes = 0
		foreach ($item in (Get-Process -Name $procNames -ErrorAction SilentlyContinue)) { $sumBytes += $item.WorkingSet64 }
		if ($sumBytes -gt $peakBytes) { $peakBytes = $sumBytes }
		Start-Sleep -Milliseconds 500
	}
	$proc.WaitForExit()
	$buildWatch.Stop()
	Write-Host ("编译结束：退出码 {0}，耗时 {1:N1} 秒，dotnet 相关进程峰值内存合计 {2:N0} MB（含本机其它 dotnet 进程）" -f $proc.ExitCode, $buildWatch.Elapsed.TotalSeconds, ($peakBytes / 1MB))
	$finalCode = $proc.ExitCode
} finally {
	if ($haveLock) { Remove-Item $lockPath -Force -ErrorAction SilentlyContinue }
}
exit $finalCode