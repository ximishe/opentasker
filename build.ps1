Write-Host "Kompilacja OpenTasker..." -ForegroundColor Cyan
$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $cscPath)) {
    $cscPath = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
& $cscPath /target:winexe /optimize+ /platform:anycpu /out:OpenTasker.exe /r:System.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll /recurse:src\*.cs
if ($LASTEXITCODE -eq 0) {
    Write-Host "[OK] Skompilowano OpenTasker.exe!" -ForegroundColor Green
} else {
    Write-Host "[BLAD] Blad kompilacji." -ForegroundColor Red
}
