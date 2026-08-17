# SimRacing Controller

Turns a **Fanatec pedal set + an Xbox controller** into one clean virtual Xbox
controller that racing games actually understand — no wheelbase required.

Built for: Fanatec CSL Elite pedals (throttle / brake load cell / clutch) that
show up as a USB device but get misread by games ("scuffed" axes), plus an
Xbox One controller for steering and buttons.

```
CSL Elite pedals ──DirectInput──┐
                                ├─► calibrate + curves + merge ─► ViGEm ─► virtual Xbox 360 pad
Xbox One pad ─────XInput────────┘                                          (seen by GTA V, AC, …)
```

## What it does

- Reads the raw pedal axes via DirectInput and the Xbox pad via XInput.
- Per-pedal **calibration** (min/max wizard), **invert**, **deadzone**,
  **response curve** (exponent — progressive curves make the load cell brake
  much easier to modulate) and **smoothing** (kills jitter).
- Merges everything into one **virtual Xbox 360 controller** through the
  [ViGEmBus](https://github.com/nefarius/ViGEmBus) driver. Steering comes from
  the Xbox stick, throttle/brake from your feet.
- Two output modes:
  - **Triggers** (default): pedals → LT/RT. Works in GTA V/Online and most games.
  - **Sticks**: pedals → stick Y axes for 16-bit precision. Best for sims like
    Assetto Corsa where you assign axes per function.
- Game **profiles** (JSON): Default, Assetto Corsa, GTA 5/Online are created on
  first launch; edit and save your own in the UI.

## Repository layout

```
simracing_controller/
├─ SimRacingController.sln
├─ src/
│  ├─ SimRacingController.Core/      # platform-neutral pipeline: calibration,
│  │                                 # curves, smoothing, merging, profiles, loop
│  ├─ SimRacingController.Devices/   # Windows I/O: DirectInput pedals, XInput
│  │                                 # pad, ViGEm virtual pad sink
│  └─ SimRacingController.App/       # WinForms tray app + --console headless mode
├─ tests/SimRacingController.Core.Tests/   # xUnit, 38 tests
├─ profiles/                         # reference profile templates (generated)
└─ docs/SETUP.md                     # install & usage guide (start here)
```

## Building

| Target | Where | Command |
|---|---|---|
| Core + tests | any OS | `dotnet test tests/SimRacingController.Core.Tests` |
| Devices | any OS (`EnableWindowsTargeting`) | `dotnet build src/SimRacingController.Devices` |
| App (WinForms) | Windows (or any OS via `EnableWindowsTargeting`) | `dotnet build src/SimRacingController.App` |
| Release publish | any OS | see below |

```bash
dotnet publish src/SimRacingController.App -c Release -r win-x64 \
  --self-contained true -p:PublishSingleFile=true -o publish/win-x64
```

The publish is **self-contained**: the target PC needs no .NET runtime, only
the ViGEmBus driver (see [docs/SETUP.md](docs/SETUP.md)).

## Requirements on the gaming PC

- Windows 10/11
- [ViGEmBus driver](https://github.com/nefarius/ViGEmBus/releases) (the thing
  that creates virtual Xbox controllers)
- Fanatec pedals connected via USB, Xbox controller paired/connected

## Quick start

1. Install ViGEmBus, then run `SimRacingController.exe`.
2. Pick the pedal device (Fanatec is pre-selected), press **Start**.
3. Calibrate each pedal once: **Stop** → **Calibrate…** → press the pedal
   through its full travel a few times → **Stop capture** → **Accept**.
4. Load a profile (GTA 5 Online / Assetto Corsa) and press **Start** before
   launching the game.

Full details and troubleshooting: [docs/SETUP.md](docs/SETUP.md).

## Known caveats

- The physical Xbox pad stays connected next to the virtual one. Games that
  merge all controllers (GTA V) accept input from both — just leave the
  physical pad untouched while driving (steering happens on the *virtual* pad,
  which mirrors it).
- The clutch pedal is read and can be calibrated, but is not mapped to the
  virtual pad by default (pad-style games run automatic).
- DirectInput is non-exclusive: other software can still see the raw pedals.
