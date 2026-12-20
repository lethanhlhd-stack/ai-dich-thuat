@echo off
setlocal
pushd "%~dp0"
set "TRAMMA_CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%TRAMMA_CSC%" set "TRAMMA_CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "ROBO_INITIAL_WORKSPACE="
if exist InitialWorkspace.txt set "ROBO_INITIAL_WORKSPACE=/resource:InitialWorkspace.txt,Robo.InitialWorkspace.txt"
"%TRAMMA_CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /win32manifest:TramMa.manifest /win32icon:Book.ico /resource:Book.ico,Robo.Brand.ico /resource:Book.png,Robo.Brand.png /resource:FluentEmoji-LICENSE.txt,Robo.FluentEmoji-LICENSE.txt %ROBO_INITIAL_WORKSPACE% /out:AIDichThuat.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll /resource:DocumentGlossary.tsv,Robo.DocumentGlossary.tsv @PdfCompile.rsp /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Xml.Linq.dll /r:Microsoft.VisualBasic.dll /r:System.Runtime.WindowsRuntime.dll "/r:%WINDIR%\System32\WinMetadata\Windows.Foundation.winmd" "/r:%WINDIR%\System32\WinMetadata\Windows.Media.winmd" "/r:%WINDIR%\System32\WinMetadata\Windows.Storage.winmd" "/r:%WINDIR%\System32\WinMetadata\Windows.Graphics.winmd" "/r:%WINDIR%\System32\WinMetadata\Windows.Globalization.winmd" "/r:%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\System.Speech\v4.0_4.0.0.0__31bf3856ad364e35\System.Speech.dll" "/r:%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll" Program.cs TranslationWindow.cs ReferenceWindow.cs ReferenceLibrary.cs WorkRules.cs ReaderWindow.cs DocumentReader.cs GlossaryWindow.cs DocumentGlossary.cs GlossaryImport.cs KnowledgeStore.cs LocalDocument.cs DocumentPackage.cs KindleText.cs DocumentLibrary.cs Engine.cs PcTasks.cs PcRequest.cs NumberedRename.cs RoboAssets.cs
set "TRAMMA_BUILD_RESULT=%ERRORLEVEL%"
if not "%TRAMMA_BUILD_RESULT%"=="0" goto finish
:finish
popd
exit /b %TRAMMA_BUILD_RESULT%
