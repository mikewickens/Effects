# Standalone Juggler Screensaver (D3D11)

A standalone Windows screensaver that renders the ray-traced Juggler animation
using Direct3D 11 — no Unity runtime required.  Produces a single `.scr` file
(~30–50 KB) plus two HLSL shader files.

## Architecture

```
juggler.scr            Win32 host + animation CPU code (C)
shaders/
  juggler_vs.hlsl      Vertex shader — full-screen triangle
  juggler_ps.hlsl      Pixel shader  — full ray-tracer (ported from Unity CG)
```

The renderer draws **one full-screen triangle** per frame.  The vertex shader
generates screen-space UVs and camera ray directions.  The pixel shader
ray-traces 83 spheres (body, limbs, head, juggling globes) with:

- Blinn-Phong lighting
- Chrome globe reflections
- Glass globe refraction (Fresnel)
- Juggling club SDF ray marching
- Checker floor with color cycling and plasma
- Floor reflections + shadows

The CPU side (`juggler_anim.h`) computes all 83 sphere positions each frame
using the same trigonometric animation as the original Unity `JugglerHD.cs`.

## Prerequisites

- **Windows 10/11** with a D3D11-capable GPU (any GPU from 2010+)
- **Visual Studio 2019 or 2022** (Community edition is fine)
  - "Desktop development with C++" workload
- **CMake 3.15+** (bundled with VS, or install separately)

## Building

### Option A: PowerShell script

```powershell
cd Standalone
.\build.ps1
```

### Option B: Manual CMake

```powershell
cd Standalone
cmake -S . -B build -G "Visual Studio 17 2022" -A x64
cmake --build build --config Release
```

Output: `build/Release/juggler.exe` + `build/Release/juggler.scr` + `build/Release/shaders/`

### Option C: Direct MSVC (no CMake)

From a "Developer Command Prompt for VS":

```cmd
cd Standalone
cl /O2 /DWIN32 /D_CRT_SECURE_NO_WARNINGS /Fe:juggler.scr juggler_scr.c ^
   d3d11.lib dxgi.lib d3dcompiler.lib user32.lib gdi32.lib /link /SUBSYSTEM:WINDOWS
```

## Running

### As a standalone window (test mode)

```
juggler.exe
```

Press **Escape** to quit.

### As a screensaver

```
juggler.scr /s        Full-screen screensaver mode
juggler.scr /p 12345  Preview mode (parent HWND)
juggler.scr /c        Configuration dialog
```

## Installing as Windows Screensaver

1. Copy `juggler.scr` and the `shaders/` folder to `C:\Windows\System32\`
2. Right-click desktop → **Personalize** → **Lock screen** → **Screen saver settings**
3. Select **juggler** from the dropdown

Or use the registry:

```powershell
Copy-Item juggler.scr "$env:SystemRoot\System32\"
Copy-Item -Recurse shaders "$env:SystemRoot\System32\shaders"
Set-ItemProperty "HKCU:\Control Panel\Desktop" -Name SCRNSAVE.EXE -Value "$env:SystemRoot\System32\juggler.scr"
```

## File sizes

| File | Approx. size |
|---|---|
| juggler.scr | ~30–50 KB |
| juggler_vs.hlsl | ~1 KB |
| juggler_ps.hlsl | ~15 KB |
| **Total** | **~50–70 KB** |

Compare to the Unity build: ~150 files, ~30 MB total.

## Customisation

Edit these values in `juggler_scr.c` → `juggler_init()`:

| Parameter | Default | Description |
|---|---|---|
| `glassSpheres` | 0 | 0 = chrome, 1 = glass, 2 = checkered |
| `cubeGlobes` | 3 | 0 = sphere, 1 = cube, 2 = club, 3 = cycle all |
| `colorCycle` | 1 | Floor color cycling on/off |
| `plasmaFloor` | 0 | Plasma floor effect on/off |
| `speed` | 1.0 | Animation speed multiplier |

## Porting notes

- The shader is vanilla HLSL — the Unity `CGPROGRAM` wrapper and `UnityCG.cginc`
  include have been removed.  All math is identical to the original.
- The animation code is a line-by-line port of `JugglerHD.cs` from C# to C.
- The camera transform and light position are hard-coded to match the
  JugglerHD_Rig prefab values.  Adjust in `RenderFrame()` if needed.
- Text overlays (scroller, sky text) are not included in this port.
  They would require a font rendering solution (e.g. stb_truetype).
