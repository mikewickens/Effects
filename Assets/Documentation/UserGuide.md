# DemosceneFramework — User Guide

## What is DemosceneFramework?

DemosceneFramework is a **real-time visual effects engine** for Unity that lets you create, sequence, and play back stunning GPU and CPU-driven visual effects entirely within the Unity Editor. It comes with **34 ready-to-use effects** and a full editor toolset for building your own.

### Use Cases

| Use Case | Description |
|---|---|
| **Game Intros** | Create captivating intro sequences for your game with animated text, particle effects, and procedural visuals |
| **Demo Reels** | Build looping showcase presentations with smooth transitions between effects |
| **Special Effects** | Use individual effects as standalone VFX elements — plasma, fractals, tunnels, starfields, and more |
| **Live Visuals / VJ** | Real-time procedural visuals that respond to music with audio-synced playback |
| **Splash Screens** | Professional animated splash screens with custom branding text |
| **Music Videos** | Sync effects to music using the timeline scheduler for frame-perfect audio-visual sequences |
| **Screensavers / Ambient** | Create looping ambient visual displays for installations or digital signage |
| **Prototyping** | Rapidly prototype shader effects using the built-in templates |

### What's Included

- **34 built-in effects** spanning ray-marching, fractals, plasma, particle systems, retro demoscene, and more
- **4 transition styles** that auto-cycle between effects (CinematicFade, TunnelSuck, GlitchWipe, Iris)
- **3 creation templates** (Shader, CPU Pixel, Compute Shader) for building your own effects
- **Full editor toolset** — create, manage, and sequence effects without writing any code
- **Audio sync support** — lock the timeline to music for beat-perfect playback
- **Built-in render pipeline** support (Unity 2022.3+)

---

## Requirements

- **Unity 2022.3** or later (LTS recommended)
- **Built-in Render Pipeline** (not URP or HDRP)
- **Shader Model 3.5+** support on the target GPU

---

## Quick Start (5 Minutes)

### Step 1 — Create a New Scene

1. In the Unity menu bar, click **DemoSystem > New Scene**
2. Choose a save location (e.g., `Assets/Scenes/MyDemo.unity`)
3. A new scene is created with:
   - A **Main Camera** (black background, with the rendering hook attached)
   - A **DemoSystem** GameObject (with the DemoManager component)

### Step 2 — Add Effects

1. Click **DemoSystem > Effect Manager** (or press the menu shortcut)
2. The **DemoSystem** window opens with three tabs: **Create New**, **Existing Effects**, and **Timeline**
3. Go to the **Existing Effects** tab
4. Select any effect from the list on the left (e.g., `Effect1`)
5. Click the green **"Add to DemoSystem"** button
6. Repeat for additional effects (e.g., `Effect11`, `Effect7`)

### Step 3 — Build the Timeline

1. Switch to the **Timeline** tab in the DemoSystem window
2. Click the blue **"Rebuild Timeline"** button — this auto-calculates start/end times with proper transition overlaps
3. **Save the scene** (Ctrl+S)

### Step 4 — Play

1. Press **Play** in Unity
2. Your effects play in sequence with smooth transitions between them
3. The demo loops automatically when it reaches the end

---

## Menu Reference — DemoSystem

All tools are accessed from the **DemoSystem** menu in Unity's top menu bar.

### DemoSystem > New Scene

Creates a brand-new Unity scene pre-configured for the DemosceneFramework.

**What it does:**
- Creates a fresh scene with default GameObjects
- Configures the Main Camera (solid black background, adds `DemoCameraRenderHook`)
- Creates a `DemoSystem` GameObject with the `DemoManager` component
- Prompts you to save the scene to a location of your choice

**When to use:** Starting a new demo, intro, or effect showcase from scratch.

---

### DemoSystem > Effect Manager

Opens the **DemoSystem editor window** — the central hub for managing effects.

The window has **three tabs**:

#### Tab 1 — Create New

Create a brand-new effect from a template.

| Field | Description |
|---|---|
| **Effect Name** | The name of your new effect (e.g., `MyPlasma`). Auto-generates a valid C# class name. |
| **Template** | Choose from three templates (see below) |

**Templates:**

| Template | Best For | How It Works |
|---|---|---|
| **Shader Effect** | Fullscreen procedural visuals (plasma, tunnels, fractals, color cycling) | Creates a `.cs` script + `.shader` file. Renders via `Graphics.Blit` with a custom shader. |
| **CPU Pixel Effect** | Retro-style effects that manipulate individual pixels | Creates a `.cs` script. Renders to a `Texture2D` pixel buffer then blits to screen. |
| **Compute Shader Effect** | Particle systems, simulations, massively parallel effects | Creates a `.cs` script. Uses `ComputeShader` for GPU computation. |

**Step-by-step to create a new effect:**
1. Type a name (e.g., `NeonTunnel`)
2. Select a template (e.g., `Shader Effect`)
3. Review the auto-generated **Class Name** and **Scene ID**
4. Click **"Create Effect"**
5. Unity compiles the new script, then:
   - The effect is automatically added as a child of the DemoSystem GameObject
   - The effect is added to the timeline
   - The script opens in your code editor so you can customize it

#### Tab 2 — Existing Effects

Browse, configure, add, and remove effects.

**Left panel** — scrollable list of all effect scripts in the project:
- ✓ = effect is added to the DemoSystem in the current scene
- Click any effect to select it

**Right panel** — details for the selected effect:

*If the effect is in the scene:*
- **Description** — what the effect does (shown in italic blue text)
- **Settings** — all public fields exposed in the Inspector (speed, playDuration, colors, etc.)
- **Select in Hierarchy** — highlights the effect's GameObject
- **Open Script** — opens the source code
- **Remove from DemoSystem** — removes the GameObject but keeps the script files
- **Delete Effect** — removes from scene AND optionally deletes the `.cs` and `.shader` files

*If the effect is NOT in the scene:*
- Click the green **"Add to DemoSystem"** button to add it
- The effect is placed as a child of the DemoSystem GameObject and added to the timeline

#### Tab 3 — Timeline

View and edit the playback timeline.

**Transition Settings** (at the top):
- **Transition Duration** — how long crossfades last (in seconds). Set to `0` for hard cuts.
- Info box showing available transition styles

**Timeline Event Table:**

| Column | Description |
|---|---|
| **Effect** | Dropdown to select which effect plays in this slot |
| **Start (s)** | When this effect starts playing (seconds from beginning) |
| **End (s)** | When this effect stops playing |
| **Order** | Render order (higher = drawn on top). Default: 200 |
| **X** | Delete this timeline entry |

Missing effects are highlighted in red.

**Buttons:**

| Button | What It Does |
|---|---|
| **Add Effect to Timeline** | Adds any effects in the scene that aren't yet in the timeline |
| **Sort by Start Time** | Reorders timeline entries chronologically |
| **Rebuild Timeline** | Recalculates all start/end times based on each effect's `playDuration`, with proper transition overlap. Also adds missing effects and removes stale entries. **Use this after adding or removing effects.** |
| **Remove Missing Effects** | Removes timeline entries for effects that no longer exist in the scene (only shown when orphans are detected) |
| **Clear All** | Removes all timeline events and playlist entries (with confirmation) |

---

### DemoSystem > Create New Effect...

Shortcut that opens the Effect Manager window directly to the **Create New** tab.

---

### DemoSystem > Rebuild Timeline

Recalculates the entire timeline without opening the editor window. Same as clicking "Rebuild Timeline" in the Timeline tab.

**What it does:**
1. Scans the DemoSystem hierarchy for all effects
2. Adds any effects missing from the timeline
3. Removes entries for effects no longer in the hierarchy
4. Recalculates start/end times with transition overlaps
5. Rebuilds the playlist to match

**When to use:** After adding or removing effects, or if the timeline feels out of sync.

---

### DemoSystem > Select DemoManager

Selects the DemoManager GameObject in the hierarchy and pings it. Quick way to find it when the hierarchy is complex.

---

### DemoSystem > List All Effects

Logs a formatted list of all effects in the current scene to the Console window. Shows each effect's Scene ID and Display Name.

---

### DemoSystem > Create DemoManager

Creates a new DemoManager in the current scene. Use this if you're working in an existing scene that doesn't have one yet.

**What it does:**
- Creates a `DemoSystem` GameObject with the `DemoManager` component
- Adds `DemoCameraRenderHook` to the Main Camera (if one exists)
- Only works if no DemoManager exists yet (grayed out otherwise)

---

## DemoManager Inspector Settings

When you select the DemoSystem GameObject, the Inspector shows the DemoManager component with these settings:

### Playback

| Setting | Default | Description |
|---|---|---|
| **Auto Advance** | ✓ | Automatically move to the next effect when the current one's duration expires |
| **Loop Playlist** | ✓ | Loop back to the beginning when all effects have played |
| **Transition Duration** | 0.8s | How long crossfade transitions last. Set to 0 for hard cuts. |

### Timeline Scheduler

| Setting | Default | Description |
|---|---|---|
| **Use Timeline Scheduler** | ✓ | Use absolute-time scheduling (recommended). When off, uses simple sequential playlist. |
| **Start Time Offset** | 0 | Jump into the timeline at a specific time (useful for testing individual effects) |
| **Timeline Events** | (list) | The list of effects and their start/end times |

### Render Settings

| Setting | Default | Description |
|---|---|---|
| **Render Size** | 1920 × 1080 | Resolution of the effect render textures |
| **Show Overlay** | ✓ | Show scene info overlay during playback |

### Audio

| Setting | Default | Description |
|---|---|---|
| **Demo Music** | (none) | Drag an AudioClip here to sync effects to music |
| **Play Music On Start** | ✓ | Automatically play the music clip when the demo starts |
| **Music Volume** | 0.8 | Master volume for the music track |

---

## Keyboard Controls (During Play Mode)

| Key | Action |
|---|---|
| **Space** or **→** (Right Arrow) | Skip to the next effect in the timeline |
| **← (Left Arrow)** | Jump to the previous effect (playlist mode) |
| **R** | Restart the timeline from the beginning |
| **A** | Toggle auto-advance on/off |

---

## How Effects Work

Every effect implements the `IDemoScene` interface and follows this lifecycle:

```
Init() → Resize() → [UpdateScene() → RenderToTexture()] × N → Release()
```

1. **Init()** — Called once when the effect is registered. Load shaders, create buffers.
2. **Resize(width, height)** — Called when the render resolution changes.
3. **UpdateScene(deltaTime)** — Called every frame while the effect is active. Update animation state.
4. **RenderToTexture(target)** — Called every frame to draw the effect into a RenderTexture.
5. **Release()** — Called when the effect is unloaded. Clean up GPU resources.
6. **Reset()** — Called when the effect loops back to the start.

### Effect Properties

Each effect has these configurable fields in the Inspector:

| Property | Default | Description |
|---|---|---|
| **Speed** | 1.0 | Playback speed multiplier (0.1–10×) |
| **Play Duration** | 8.0s | How long this effect plays before transitioning to the next |
| **Description** | (varies) | What the effect does (shown in the Effect Manager) |

---

## Included Effects Reference

### Ray-Marched / 3D Effects

| Effect | Description |
|---|---|
| **Effect 2** | 3D ray-traced juggler scene with reflective balls and lightfield |
| **Effect 21** | Ray-marched icosahedron gem on reflective checker floor |
| **Effect 22** | 3D dot-spiral helix with floor reflections and glow |
| **Effect 26** | Ray-marched infinite torus lattice with interlocked rings |
| **Effect 27** | Ray-marched metaballs with orbiting blob centers |
| **Effect 28** | Ray-marched rotating cube with plasma background |
| **Effect 29** | Procedural terrain flyover with noise heightmap and shading |
| **Effect 33** | Ray-marched tunnel with floating morphing cube |
| **Effect 34** | Ray-traced Amiga juggler with PBR area lights and bloom |

### Plasma / Color Effects

| Effect | Description |
|---|---|
| **Effect 10** | CPU classic plasma with multi-wave color sine interference |
| **Effect 11** | CPU plasma with moving spherical lens distortion |
| **Effect 15** | EGA-palette retro plasma with dithered wave interference |
| **Effect 23** | Multi-palette plasma field with cosine color grading |
| **Effect 24** | Electric field lines from moving charged ions with glow |

### Shader / GPU Effects

| Effect | Description |
|---|---|
| **Effect 7** | Julia set fractal background with rotating 3D torus point cloud |
| **Effect 20** | Rotating zooming XOR-checker pattern with moire distortion |
| **Effect 25** | Layered sine-wave ribbon curves with hue-shifted coloring |
| **Effect 32** | Animated hexagonal grid with beat-synced bloom |

### Retro / Demoscene Style

| Effect | Description |
|---|---|
| **Effect 3** | CPU spiral tunnel of animated bob sprites with sine motion |
| **Effect 4** | CPU bob-sprite tunnel with multi-path sinusoidal trajectories |
| **Effect 5** | CPU lightning-ring tunnel with expanding radius and glow |
| **Effect 6** | CPU kaleidoscopic plasma with symmetry folds and spirals |
| **Effect 8** | Copper-bar sine-wave text scroller with raster bars |
| **Effect 9** | CPU scrolling credits text with lightning border effects |
| **Effect 12** | CPU rotating zooming XOR pattern with color-mapped lookup |
| **Effect 14** | Rotating layered raster bars with HSV color cycling |

### Particle / Animation Effects

| Effect | Description |
|---|---|
| **Effect 1** | Animated vector text with 3D rotation, glow and particle effects |
| **Effect 13** | CPU animated equalizer bars with peak indicators |
| **Effect 16** | CPU random-walk particles with additive glow trails |
| **Effect 17** | Procedural fireworks with multi-explosion particle bursts |
| **Effect 18** | CPU 3D starfield with perspective projection and swirl |
| **Effect 19** | CPU bouncing wireframe shapes with color trail fadeout |

### 3D Object Effects

| Effect | Description |
|---|---|
| **Effect 30** | CPU 3D supersphere with pulsing fire-wave layers and glow |
| **Shared Effect** | 3D supersphere with fire-wave layers, camera orbit, and bloom |

### Post-Processing Effects

| Effect | Description |
|---|---|
| **Effect 31** | Kaleidoscope post-process filter on SharedEffect source |

---

## Transitions

When one effect ends and the next begins, the framework applies a smooth visual transition. The transition type **auto-cycles** through four styles:

| Transition | Visual |
|---|---|
| **CinematicFade** | Classic crossfade/dissolve between effects |
| **TunnelSuck** | Swirling tunnel warp that pulls the old effect away |
| **GlitchWipe** | Digital glitch/corruption wipe |
| **Iris** | Circular iris close/open (classic cinema style) |

**Configuring transitions:**
- Set **Transition Duration** in the DemoManager Inspector or the Timeline tab
- Timeline events **overlap** by the transition duration for seamless blending
- Set duration to `0` for instant hard cuts (no transition)
- Transitions happen automatically — you don't need to configure which type is used

---

## Syncing to Music

1. Import an audio clip into your project (WAV, MP3, OGG)
2. Select the DemoSystem GameObject
3. In the Inspector, drag the audio clip to the **Demo Music** field
4. Set **Play Music On Start** to ✓
5. Adjust **Music Volume** as needed
6. Set up your timeline events to match the music:
   - Use the **Start Time Offset** field to test specific sections
   - Effects auto-sync to the audio clock for precise timing

When music is assigned, the timeline scheduler locks to the audio DSP clock for sample-accurate synchronization. Without music, it uses Unity's game time.

---

## Creating Your Own Effects — Step by Step

### Method 1 — Using the Effect Manager (Recommended)

1. Open **DemoSystem > Create New Effect...**
2. Enter a name (e.g., `NeonTunnel`)
3. Choose a template:
   - **Shader Effect** — best for most visual effects
   - **CPU Pixel Effect** — for pixel-level manipulation
   - **Compute Shader Effect** — for parallel computation
4. Click **Create Effect**
5. The script opens in your editor — customize the generated code
6. Save, return to Unity, and the effect is ready to play

### Method 2 — Manual Creation

1. Create a new C# script in `Assets/Scripts/DemoSystem/Scenes/`
2. Extend the `CustomEffect` base class:

```csharp
using UnityEngine;

namespace DemoSystem.Scenes
{
    public class MyEffect : CustomEffect
    {
        protected override void OnInit()
        {
            EffectMaterial = LoadShader("DemoSystem/MyEffect");
        }

        protected override void OnRender(RenderTexture target)
        {
            EffectMaterial.SetFloat("_Time2", Time);
            Graphics.Blit(null, target, EffectMaterial);
        }

        protected override void OnUpdate(float dt) { }
        protected override void OnResize(int w, int h) { }
        protected override void OnRelease() { }
        protected override void OnReset() { }
    }
}
```

3. Create a matching shader file (if using the Shader template)
4. Open **DemoSystem > Effect Manager**, find your effect in the **Existing Effects** tab, and click **Add to DemoSystem**
5. Click **Rebuild Timeline** in the Timeline tab

### Key Properties Available in CustomEffect

| Property | Type | Description |
|---|---|---|
| `Time` | float | Elapsed time (scaled by `speed`) |
| `Width` | int | Current render width |
| `Height` | int | Current render height |
| `EffectMaterial` | Material | The effect's rendering material |
| `speed` | float | Speed multiplier (configurable in Inspector) |
| `playDuration` | float | How long the effect plays (configurable in Inspector) |

### Helper Methods

| Method | Description |
|---|---|
| `LoadShader(name)` | Loads a shader by name and creates a Material |

---

## Workflow Tips

### Testing a Single Effect
1. Set **Start Time Offset** in the DemoManager Inspector to jump directly to a specific time
2. Or press **Space** / **→** during play to skip forward

### Reordering Effects
1. Open the **Timeline** tab
2. Manually edit the **Start** and **End** times
3. Or rearrange effects and click **Rebuild Timeline** to auto-calculate

### Adjusting Effect Duration
1. Select the effect in the **Existing Effects** tab
2. Change the **Play Duration** field in the settings panel
3. Click **Rebuild Timeline** to update the timeline

### Removing an Effect
1. Select it in the **Existing Effects** tab
2. Click **Remove from DemoSystem** (keeps source files) or **Delete Effect** (removes everything)
3. Click **Rebuild Timeline** to close any gaps

### Performance Tips
- Lower the **Render Size** (e.g., 1280×720) for better performance on older hardware
- CPU pixel effects are slower at higher resolutions — consider using Shader templates instead
- Ray-marched effects (Effect 21, 26, 27, 28, 33, 34) are GPU-intensive — test on target hardware

---

## Troubleshooting

| Problem | Solution |
|---|---|
| **Black screen after first effect** | Click **DemoSystem > Rebuild Timeline**, save the scene, and replay |
| **Effect not appearing** | Check that it's added as a child of the DemoSystem GameObject and exists in the Timeline tab |
| **No transitions** | Ensure **Transition Duration** > 0 in the DemoManager Inspector |
| **Effects out of order** | Click **Sort by Start Time** or **Rebuild Timeline** in the Timeline tab |
| **Music not playing** | Verify the AudioClip is assigned, **Play Music On Start** is checked, and volume > 0 |
| **Missing effect (red highlight)** | The effect was removed from the scene but is still in the timeline. Click **Remove Missing Effects** |
| **Console shows errors on play** | Check for compile errors in your custom effect scripts |

---

## Project Structure

```
Assets/
├── Scripts/
│   ├── DemoSystem/
│   │   ├── DemoManager.cs          ← Central playback coordinator
│   │   ├── CustomEffect.cs         ← Base class for custom effects
│   │   ├── IDemoScene.cs           ← Interface all effects implement
│   │   ├── DemoCameraRenderHook.cs ← Camera rendering bridge
│   │   └── Scenes/                 ← All effect scripts (Effect1–34, SharedEffect)
│   └── Editor/
│       ├── DemoSystemEditorWindow.cs  ← Effect Manager window
│       └── DemoSystemMenuItems.cs     ← Menu bar commands
├── Shaders/
│   ├── DemosceneTransition.shader  ← Transition shader (4 styles)
│   └── *.shader                    ← Individual effect shaders
└── Scenes/
    └── *.unity                     ← Your demo scenes
```

---

## License & Credits

DemosceneFramework © 2026. All effects, shaders, and editor tools included.
