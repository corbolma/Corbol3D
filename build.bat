@echo off
rem Compila Corbol3D.exe usando il compilatore C# incluso in Windows (.NET Framework 4.x)
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
for %%I in ("%CSC%") do set WPF=%%~dpIWPF
cd /d "%~dp0"
rem Traduzioni: ogni lang\*.txt (tranne _template.txt) viene incorporato nell'exe
set LANGRES=
if exist lang for %%F in (lang\*.txt) do if /i not "%%~nF"=="_template" call set LANGRES=%%LANGRES%% /resource:"%%F",Corbol3D.lang.%%~nF.txt
set ICON=
if not exist corbol3d.ico powershell -NoProfile -ExecutionPolicy Bypass -File make-icon.ps1
if exist corbol3d.ico set ICON=/win32icon:corbol3d.ico
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:Corbol3D.exe %ICON% ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll ^
  /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\WindowsBase.dll" /r:"%WPF%\WindowsFormsIntegration.dll" /r:System.Xaml.dll ^
  Corbol3D.cs Viewer3D.cs Model.cs Parts.cs Gif.cs Csg.cs Hull.cs Tabs.cs Print.cs Slicer.cs NetPrint.cs Bambu.cs Printers.cs PrinterForm.cs Export.cs Bom.cs Assistant.cs Ai.cs AiLocal.cs Lang.cs Updater.cs Version.cs CorbolLink.cs CorbolAi.cs CorbolAiForm.cs AiHost.cs %LANGRES%
if errorlevel 1 (
  echo Compilazione fallita.
  exit /b 1
)
echo Creato Corbol3D.exe
