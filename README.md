# Cozy Mini Garden

An interactive 3D miniature terrarium garden built in **Unity 6 (6000.6.6f1, URP 17.6.0)** for the Computer Graphics course project.

## Team Members
- **Member 1:** `Sumeja Limani` — Student ID: `1008245`
- **Member 2:** `Anesa Salihi` — Student ID: `1008179`

**Deadline:** December 25, 2026 (23:59)

---

## Project Highlights & Scripts

### New Scripts (`Assets/Scripts/`)
| File | Purpose |
|------|---------|
| `ProceduralHillMesh.cs` | Generates a mossy dirt hill inside the glass box from a 4×4 bicubic Bézier patch with Inspector-editable `subdivisions` and `controlHeights`. |
| `WindmillSpinner.cs` | Smoothly rotates a hierarchical windmill (`Base → Hub → Blades`) using `Time.deltaTime` and a public `degreesPerSecond` speed. |
| `GardenCameraController.cs` | Smoothly orbits using `Quaternion.Slerp` (right-drag + scroll wheel) and toggles between **Perspective** and top-down **Orthographic** view (`P` key or UI button). |
| `ClickBounce.cs` | Uses `Physics.Raycast` (Input System) so clicking pebbles/acorns with a `Rigidbody` makes them bounce gently inside the glass box. |
| `ProceduralCheckerboard.cs` | Generates a procedural checkerboard `Texture2D` at runtime for the windowsill surface. |
| `ScrollingWaterUV.cs` | Scrolls UV offsets over time to animate a tiny stream inside the garden. |
| `GardenUIManager.cs` | Handles the Start/Reset menu, Perspective/Orthographic camera toggle button, and eased opening/closing of the glass lid (`Animator` trigger or smooth pivot rotation). |

### Custom URP HLSL Shaders (`Assets/Shaders/`)
| File | Shader Name | Purpose |
|------|-------------|---------|
| `WetRiverStone_BlinnPhong.shader` | `CozyGarden/WetRiverStone_BlinnPhong` | Implements **Lambert diffuse + Blinn-Phong specular** with shadow reception and additional point/spot lights. |
| `GlassFresnel.shader` | `CozyGarden/GlassFresnel` | Transparent, slightly emissive **Fresnel** shader for the glass garden walls and lid. |

### Editor Tool (`Assets/Editor/`)
- `CozyGardenSetup.cs` adds the menu item **`Tools → Build Cozy Mini Garden Base Scene`**.
- Running it creates **`Assets/Scenes/CozyGardenBase.unity`** (leaving `Main.unity` untouched) with the windowsill, Fresnel glass box & hinged lid, 4×4 Bézier hill, scrolling stream, spinning windmill hierarchy, 3-light rig (Directional, Point lantern, shadow-casting Spot), firefly/rain particle placeholders, clickable river pebbles, camera controller, and wired UI buttons.

### Existing Project Assets (Already in Repo)
- **`Assets/Scenes/Main.unity`** — Main scene built by the team with garden layout, lantern, spot light, and post-processing volume.
- **`Assets/Scripts/`** — `CameraOrbit.cs`, `FireflyPath.cs` (cubic Bézier De Casteljau path), `GardenPlacer.cs`, `GardenPlant.cs`, `HillMesh.cs` (Perlin noise mesh), `PlayerController..cs`, `WindmillSpin.cs`.
- **`Assets/Character/`** — Imported Mixamo character (`character.fbx`, Idle & Walking animations, `GradenAnimator.controller`).
- **`Assets/Prefabs/`** — `Acorn.prefab`, `Mushroom.prefab`, `Plant.prefab`, `Stone.prefab`.

---

## How to Run Locally
1. Open the project folder in **Unity Hub** using **Unity 6 (6000.6.6f1)**.
2. To inspect the new automated base scene, click **`Tools → Build Cozy Mini Garden Base Scene`** in the top menu bar. It saves and opens `Assets/Scenes/CozyGardenBase.unity`.
3. Press **Play**:
   - **Right-drag** to orbit, **scroll** to zoom.
   - Press **`P`** or click **View: Orbit (Persp)** to toggle **Top-Down Orthographic** view.
   - **Left-click** any river pebble to make it bounce.
   - Click **Open Glass Lid** to smoothly open/close the glass cover.
   - Click **Reset Garden** to reload the scene.

---

## WebGL & GitHub Pages Release Checklist
- [ ] Open **`Edit → Project Settings → Player → Web (HTML5) → Publishing Settings`**.
- [ ] Enable **Decompression Fallback** (currently disabled in `ProjectSettings.asset`: `webGLDecompressionFallback: 0`).
- [ ] Open **`File → Build Profiles`**, ensure the active scene (`Main.unity` or `CozyGardenBase.unity`) is checked in the Scene List.
- [ ] Build the WebGL output directly into **`docs/`** so GitHub Pages serves `docs/index.html`.
- [ ] Verify the live GitHub Pages site loads cleanly in a browser (test camera orbit, glass lid, pebbles, lighting, and particles).
- [ ] Record the **2–3 minute demo video** and add the **10-slide presentation** to `/Docs`.
- [ ] Commit, push, and create a GitHub Release tagged **`v1.0`** before **December 25, 2026, 23:59**.
