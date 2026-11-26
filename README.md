# Hide Cursor

Windows tray app that keeps a pointer visible on the display you record while you use another display.

Right-click the tray icon and choose **Primary display** to select the recording display. The app uses your Windows primary display by default.

- Press **Ctrl+Alt** on the primary display to freeze the fake cursor at your current location and move the real cursor to another display.
- Move off the primary display normally to leave the fake cursor at the edge you crossed.
- Move back onto the primary display or press **Ctrl+Alt** again to snap the real cursor to the fake cursor's exact spot. The fake cursor disappears and normal movement resumes.

## Build and run

Requires Windows 10 or 11 with .NET Framework 4.8. Use two or more displays for cursor handoff.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\publish\HideCursor.exe
```
