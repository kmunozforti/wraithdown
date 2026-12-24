# WraithDown Hardened Installer (.bat)

## What is this?
A simple, robust installer script that creates desktop and Start Menu shortcuts for WraithDown v1.0.4 without requiring complex packaging tools or admin privileges.

## Why .BAT instead of .EXE?
- **Zero dependencies**: No external installers needed (no Inno Setup, WiX, etc.)
- **No UAC prompts**: Works with standard user permissions only  
- **Transparent installation**: Easy to inspect and modify if needed
- **Fast execution**: Creates shortcuts in seconds

## How it works:
1. User downloads `WraithDown-Setup.bat` from GitHub releases
2. Double-clicks the file - Windows executes batch commands directly
3. Creates two shortcut files on Desktop and Start Menu pointing to portable exe
4. Done! Launch WraithDown from either location

## For future .EXE installer:
If you want a true self-extracting .exe installer later, use IExpress via PowerShell or create an NSIS script - but the current .bat approach is more robust for this use case since it requires no special Windows features and works everywhere.

---
**WraithDown v1.0.4**: Offline Markdown Studio with Ghostwriter AI ✨👻