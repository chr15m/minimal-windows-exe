This is a minimal template for compiling executables on Windows (`.exe`) without installing any development tools or dependencies.

You can use this to get up and running fast creating your own Windows programs. It uses the built-in .NET Framework compiler (`csc.exe`) and PowerShell, which are pre-installed by default on modern Windows systems.

The `compile.bat` script uses a simple naming convention.
It compiles every `.cs` file it finds into a `.exe` and uses the `.png` with the same name for the icon.
To create a new exe just create `.cs` file with a `.png` icon of the same name and `compile.bat` will automatically find and build it.

## Contents

- `hello-cli.cs`: A simple command-line application.
- `hello-window.cs`: A basic Windows Forms window.
- `hello-systray.cs`: A system tray application with a custom dark UI, context menu, and "Run at Startup" registry integration.

## Usage

**Compile all applications** by double-clicking `compile.bat`, or running it from the terminal:

```cmd
compile.bat
```

This will:

- Automatically generate `.ico` files from matching `.png` files using PowerShell.
- Compile each `.cs` file into a standalone `.exe` with its icon embedded.

**Clean build artifacts:**

```cmd
compile.bat clean
```
