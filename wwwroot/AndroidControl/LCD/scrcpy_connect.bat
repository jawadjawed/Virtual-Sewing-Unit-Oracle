@echo off
cd /d C:
cd scrcpy

adb connect 193.167.8.10

scrcpy -s 193.167.8.10:5555 --video-encoder=c2.android.avc.encoder --no-audio

pause