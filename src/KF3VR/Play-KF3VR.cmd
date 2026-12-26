@echo off
rem Killing Floor 3 VR, offline solo. For a shortcut on the desktop. Options: -Headset quest3 or psvr2, -CheckOnly
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Launch-KF3VR.ps1" %*
