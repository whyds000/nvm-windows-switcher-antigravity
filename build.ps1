$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    Write-Error "未找到 .NET 4.x 编译器: $csc"
    exit 1
}

$src = Join-Path $PSScriptRoot "NvmSwitcher.cs"
$out = Join-Path $PSScriptRoot "nvm切换器.exe"

& $csc /nologo /target:winexe /optimize+ /utf8output `
    /r:System.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    /out:$out $src

if ($LASTEXITCODE -eq 0) {
    Write-Host "编译成功: $out"
} else {
    exit $LASTEXITCODE
}
