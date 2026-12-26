@echo off
setlocal
set "app=CS2_Recoil_Pattern_Reader_And_Recorder_V0.3.10.exe"
if not exist "%~dp0%app%" (
  echo RecoilLabs was not found. Extract the full ZIP and run Launch.cmd from its top folder.
  pause
  exit /b 1
)
start "" /D "%~dp0" "%~dp0%app%"
