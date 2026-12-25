# SELENE — Unity City Lab

Standalone prototype. The main Three.js SELENE and Visual Lab folders are not dependencies and are not changed.

## Run

1. Install Unity Hub and a Unity 6.0 LTS editor (project version 6000.0.80f1 or newer compatible patch).
2. In Hub select Add → Add project from disk and choose this folder.
3. Open Assets/Scenes/CityLab.unity and press Play, or choose SELENE → Play City Lab.
4. Mouse click to lock the cursor. ESC unlocks. Build via SELENE → Build Windows prototype.

### Controls
- WASD walk / drive; mouse look; Shift runs; Space jumps or brakes.
- E enters a stopped nearby vehicle; E exits when stopped and clear of obstacles.
- V switches driving camera; R resets the character or vehicle; T toggles day/night; Y pauses solar time.

### Prototype content
Deterministic 224×224 m street district, sixteen blocks, two parks, procedural textured façades, sidewalks, streetlights, trees, road markings, 32 walking residents and ten vehicles (six types). The vehicles are primitive custom meshes with rigidbody collisions and grip, not BeamNG-grade deformation. Nighttime lighting and fog, first-person movement and sprinting, and vehicle boarding/exiting are implemented in source.

### Scope and validation
This is a new Unity sandbox, not a Unity port of the main SELENE. No external assets, network service, paid packages or original game saves. Visuals are procedurally authored, not photorealistic scans. The user PC did not have a Unity Editor installation detected at creation; source inspection can verify the structure, but compiling, Play mode, visual quality and frame rate require the editor. Do not represent these as passed until tested.

### Playtest checklist
- Start in the city; verify ground collisions and movement / running / jumping and mouse look.
- Walk to each of six parked types; enter, drive, reverse, brake, steer and exit.
- Verify traffic and residents move, traffic can stop for obstacles, and collision response is stable.
- Test day/night, camera switching, build, and FPS in one repeatable loop.
