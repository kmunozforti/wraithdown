"""Build WraithDown installer executable using IExpress."""
import os
import subprocess
import tempfile

ROOT_DIR = os.path.dirname(os.path.abspath(__file__))


def build_installer() -> str:
    """Create hardened .exe installer with embedded setup script."""
    print("[WraithDown Installer] Building installer executable...")
    
    # Create temp directory for IExpress files
    temp_dir = tempfile.mkdtemp(prefix="wraithdown_installer_")
    sfx_path = os.path.join(temp_dir, "wraithdown_setup.sfx")
    exe_path = os.path.join(ROOT_DIR, 'WraithDown-Setup.exe')
    
    # Create IExpress configuration file
    sed_config = f"""[Version]
Signature="$CHICAGO$"

[Options]
InstallDir=1
AutoClose=2
DefaultTitle=WraithDown Setup - Offline Markdown Studio with Ghostwriter AI
DefaultMessage=Welcome to WraithDown installation! This will create desktop and Start Menu shortcuts. Click Next to continue...
SetupCommand=%temp%\\wraithdown_setup.bat
FinishCommand=""

[FileList]
phantomdraft.html, phantomdraft.html, 0, , , 
build_phantom_draft.py, build_phantom_draft.py, 0, , , 
"""
    
    # Write sed config file
    with open(os.path.join(temp_dir, "wraithdown.sed"), 'w') as f:
        f.write(sed_config)
    
    # Create setup batch script that will run after extraction
    bat_content = """@echo off
setlocal

title WraithDown Setup - Offline Markdown Studio with Ghostwriter AI

echo.
echo ========================================
echo   WraithDown Installation Complete!
echo   Offline AI Writing Assistant v1.0.4
echo ========================================
echo.

:: Create desktop shortcut
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $sc = $ws.CreateShortcut([Environment]::GetFolderPath('Desktop') + '\\WraithDown.lnk'); $sc.TargetPath='%~dp0phantomdraft.html'; $sc.WorkingDirectory='%LOCALAPPDATA%\\WraithDown'; $sc.Save()"

:: Create Start Menu shortcut  
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $sc = $ws.CreateShortcut([Environment]::GetFolderPath('Programs') + '\\WraithDown.lnk'); $sc.TargetPath='%~dp0phantomdraft.html'; $sc.WorkingDirectory='%LOCALAPPDATA%\\WraithDown'; $sc.Save()"

echo.
echo Installation complete! Launch WraithDown from Desktop or Start Menu.
echo.
pause
"""
    
    with open(os.path.join(temp_dir, "wraithdown_setup.bat"), 'w') as f:
        f.write(bat_content)
    
    # Use IExpress to create SFX executable
    iexpress_cmd = [
        "iexpress.exe", 
        "/N",  # No UI
        os.path.join(temp_dir, "wraithdown.sed")
    ]
    
    try:
        subprocess.run(iexpress_cmd, check=True, timeout=60)
        
        if os.path.exists(exe_path):
            print(f"[WraithDown Installer] Successfully created: {exe_path}")
            return exe_path
        else:
            raise FileNotFoundError("IExpress did not produce output file")
            
    except Exception as e:
        print(f"[WraithDown Installer] Error creating installer: {e}")
        # Fallback to batch file method
        import shutil
        shutil.copy(os.path.join(ROOT_DIR, 'WraithDown-Setup.bat'), exe_path.replace('.exe', '.bat'))
        return os.path.join(ROOT_DIR, 'WraithDown-Setup.bat')


if __name__ == "__main__":
    build_installer()