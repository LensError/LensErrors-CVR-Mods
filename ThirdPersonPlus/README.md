# ThirdPersonPlus

[![Download](https://img.shields.io/badge/Download-Latest-blue?style=for-the-badge)](https://github.com/LensError/lenserrors-cvr-mods/releases/latest/download/ThirdPersonPlus.dll)

Desktop third-person overhaul for ChilloutVR: free-orbit camera, over-the-shoulder positions, smoother camera motion, third-person shortcuts, and a true 1:1 head. Desktop only, VR is untouched.

## Features
- **Free orbit**: while walking or sprinting empty-handed in third person, the camera orbits freely and your avatar turns toward the direction you move, so you see it from the front or side. The body holds its heading when you stop. Holding an object, sitting, flying, or swimming uses the normal body-locked camera, and leaving orbit turns the body to face where the camera was looking.
- **Camera positions**: Left, Center, or Right over the shoulder, or Front looking back at your avatar. Front disables free orbit.
- **Camera motion**: damped vertical pivot (stairs and small steps only), plus a subtle pull-back and FOV bump at speed.
- **Shortcuts**: Ctrl+T third-person toggle, middle-click zoom, and an optional modifier key for scroll-to-toggle.
- **True desktop head**: head and neck follow your view 1:1 instead of the game's clamped look-at. While orbiting, the head follows the camera within a natural neck range and faces forward when the camera is behind you.

## Controls
| Action | Input |
|---|---|
| **Cycle camera position** (Left, Center, Right, Front) | `Ctrl+Y` |
| **Toggle third person** | `Ctrl+T` |
| **Zoom in / restore distance** | Middle click (ignored while holding an object) |
| **Scroll-to-toggle third person** | Scroll, with the modifier key held |

## Settings
Configured in the **Mods** hub of [LumenicMenu](https://github.com/LensError/Lumenic-CVR-Menu), or in the **LensError's Mods** page of the Quick Menu when LumenicMenu is not installed.

| Setting | Default | Description |
|---|---|---|
| Enabled | On | Master switch for the whole mod |
| Free orbit | On | Orbit camera and movement-facing body while walking empty-handed |
| Body turn speed | 720 deg/s | How fast the avatar turns toward your movement |
| Camera position | Right | Left, Center, Right, or Front |
| Shoulder offset | 0.45 m | Sideways camera distance for Left and Right |
| Camera height | 0.05 m | Vertical camera offset |
| Vertical damping | 0.12 s | Smooths stairs and steps, 0 turns it off |
| Speed pull-back | 0.35 m | Extra camera distance at speed |
| Speed FOV bump | 6 deg | Extra field of view at speed |
| Full-effect speed | 7 m/s | Speed at which pull-back and FOV reach full strength |
| Ctrl+T toggle | On | Ctrl+T toggles third person |
| Middle click zoom | On | Middle click zooms in and restores |
| Scroll modifier key | Left Shift | Key required for scroll-to-toggle, None keeps vanilla |
| True desktop head | On | Head and neck follow your view 1:1 |
| Head weight | 100% | How closely the head matches your view |
| Head clamp | 0% | Limits how far the head may turn from the body |
| Neck share | 35% | Share of the turn done by the neck |
| Raw 1:1 head in third person | Off | Looks broken: the head can turn backwards or spin while orbiting |
| Remove first-person view limits | Off | Opens the first-person look range to 360 degrees, can tangle with free orbit |

## Notes
- [LumenicMenu](https://github.com/LensError/Lumenic-CVR-Menu) is optional. Without it the settings live in the Quick Menu.
