@echo off
chcp 65001 >nul
setlocal
set "BUILD_DIR=%~dp0Build\WebGL"
if not exist "%BUILD_DIR%\index.html" (
  echo [提示] 还未找到 WebGL 导出包: %BUILD_DIR%
  echo 请先在 Unity 6 顶部菜单点击: DualCity ^> 2. Build iPhone WebGL
  pause
  exit /b 1
)
echo ====================================================
echo   DualCityHome 本地预览服务已启动 (端口 8000)
echo   用同一 Wi-Fi 下的 iPhone Safari 访问下面任意一个 IPv4 地址:
echo ====================================================
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr /i "IPv4"') do (
  for /f "tokens=* delims= " %%b in ("%%a") do echo   http://%%b:8000
)
echo ====================================================
echo 按 Ctrl+C 停止服务
python -m http.server 8000 --directory "%BUILD_DIR%"
pause
