@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0run-fastapi-local.ps1" >> "%~dp0fastapi.cmd.log" 2>&1
