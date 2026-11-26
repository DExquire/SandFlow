# SandFlow

A portrait mobile puzzle built around a **CPU fluid simulation**. The screen is packed with sand;
a tank and a pipe sit at the top. You dig tunnels with your finger, hit **RELEASE**, and the liquid
runs down the channels you carved into the cups below. Fill the cups to the target percentage.

Every texture, sprite, icon, sound and mesh is generated procedurally in code — the repository
contains no art files at all.

<!-- Add a gameplay GIF and a "Play in browser" link here once the WebGL build is published. -->

---

## What this project demonstrates

- **A real fluid solver, written from the paper.** Particle-based viscoelastic fluid, Clavet et al.
  2005 — not a particle-system fake.
- **Screen-space fluid rendering.** Metaballs composited from half-resolution render targets, with a
  surface normal derived from the density gradient.
- **Two coupled simulations.** A grid-based sand field and a particle fluid that collide with each
  other, both authored to run on a phone.
- Procedural everything: meshes, SDF-rasterised UI sprites, synthesised audio.
- A complete game shell: 10 levels, stars, coins, a shop, settings, saved progress.

---

## How the fluid works

`Fluid/FluidSim.cs` implements **double density relaxation**:

1. Gravity, then pairwise viscosity (linear σ and quadratic β impulses along the line between particles).
2. Position prediction.
3. Density `ρ = Σ(1−r/h)²` and near-density `ρⁿ = Σ(1−r/h)³`; pressure `P = k(ρ−ρ₀)`, with negative
   pressure damped so the surface holds together — that damping is what reads as surface tension.
   Displacements are applied immediately (Gauss–Seidel), which is what makes it stable at large steps.
4. Step clamping, collisions, and velocity recovered as `(x − x_prev)/dt`.

Neighbours come from a uniform grid (cell = h = 0.18) with counting sort, stored as struct-of-arrays.
Three substeps per frame, up to 3000 particles. Viscosity is per-skin: honey and slime are thicker
than water.

Collision against the sand grid pushes particles out along a gradient computed from empty neighbours
in a 5×5 window, then slides along the axes and rolls back on failure. Cup walls and moving obstacles
are capsules.

### Rendering

`FluidRenderer` builds one dynamic mesh per frame — a quad per particle — and draws it additively
into two half-resolution render targets (`ARGBHalf`, falling back to `ARGB32`) via `GL.LoadOrtho` +
`Graphics.DrawMeshNow`: `rgb = Σ colour·w, a = Σ w` for density, and `r = Σ foam·w`. The kernel is a
soft radial blob `(1−r²)²`.

A world-space quad then runs `LiquidComposite`: a `smoothstep` + `fwidth` density threshold for a
crisp antialiased edge, normals from the density gradient, a depth-based colour ramp, a rim highlight
on the lit side with shadow opposite, specular, **fake refraction** of the background through a
`GrabPass` offset along the normal, animated caustics, and white foam where particles move fast.
Because each particle's colour is averaged in the render target, two liquids blend properly in a cup.

### Sand

`SandGrid` is a 180×320 cell field (0.05 units) kept in an RGBA32 texture — r is sand, g is rock,
b is wetness, a is the original sand region. The texture only uploads on dirty frames. The `Sand`
shader gives smooth edges from a bilinear sample plus threshold, layered banding, grain, darker wet
sand, inner ambient occlusion and a bevel highlight. A second pass of the same shader draws the dark
back wall of everything you have dug out.

---

## Running it

1. Unity Hub → **Add → Add project from disk** → pick the `SandFlow` folder.
2. Open with **Unity 6 (6000.0 LTS)**, Built-in render pipeline. Packages resolve from
   `Packages/manifest.json`.
3. On first import `Assets/Editor/SandFlowSceneSetup.cs` creates `Assets/Scenes/Main.unity` with a
   single `Bootstrap` object, adds it to Build Settings and opens it. If something goes wrong:
   **SandFlow → Rebuild Main Scene**.
4. Press **Play**. Game view at 1080×1920 (portrait) is ideal; 16:9 letterboxes cleanly.

Works with both input backends — Input Manager, Input System, or Both.

**Controls:** drag to dig (the path is interpolated between frames), **RELEASE** opens the valve. You
can keep digging after releasing. Rock cannot be dug. Lava and spikes destroy liquid. Green slime
makes the liquid dirty, and dirty liquid in a cup fails the level.

---

## Layout

```
Assets/
  Editor/SandFlowSceneSetup.cs   scene auto-creation
  Resources/Shaders/             Splat, LiquidComposite, LiquidToon, Sand, Fx
  Scripts/
    Core/       Bootstrap, GameManager, GameInput, SaveSystem, CameraFit, Tween, Haptics
    Fluid/      FluidSim, FluidRenderer, LiquidSkins
    Sand/       SandGrid, Digger
    Levels/     LevelData, LevelLibrary (10 levels), LevelController, LevelObjects
    Rendering/  ProcTex (SDF sprites), Background, FxSystem, RenderUtil
    UI/         UIManager, MenuScreens, HudScreen, UIFactory, UIFx
    Shop/       ShopCatalog, ShopScreen
    Audio/      AudioManager, SynthClips (AudioClip.Create synthesis)
```

`Bootstrap` is the only component in the scene. It builds the camera, every system and the entire UI
at runtime.

---

## Adding a level

Levels are code in `Assets/Scripts/Levels/LevelLibrary.cs`:

```csharp
static LevelDef L11()
{
    LevelDef d = Base("My Level", "Hint shown on failure");
    d.rocks.Add(Shape.R(2f, 7f, 5f, 0.5f));          // rectangle (x, y, w, h)
    d.rocks.Add(Shape.C(6f, 10f, 0.6f));             // circle
    d.hazards.Add(new HazardDef(HazardKind.Lava, 3f, 4f, 2f, 0.5f));
    d.emitters.Add(new EmitterDef(4.5f, 1200));      // pipe x, particle count
    d.cups.Add(new CupDef(6.5f, 2.4f, 55f));         // x, cup bottom, target %
    d.par = 4000;                                     // expected cells dug
    return d;
}
```

Add it to the `switch` in `Get()` and bump `Count`. The world is 9×16 units, origin bottom-left, sand
surface at y = 13.3. Space around cups, pipes, hazards and obstacles is carved out of the sand
automatically.

---

## Tech

Unity 6 (6000.0 LTS) · Built-in render pipeline · `com.unity.inputsystem`, `com.unity.ugui` ·
no imported assets.

## Known limits

The solver is single-threaded C#. Moving it to Burst/Jobs or a compute shader is what would take it
past ~10k particles. Sand is static once carved — no cellular-automaton slumping.

---

Подробный разбор на русском: [README.ru.md](README.ru.md)
