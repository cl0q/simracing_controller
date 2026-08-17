# Setup Guide (Windows gaming PC)

For driving with Fanatec CSL Elite pedals + an Xbox controller, no wheelbase.

## 1. What you need

- Windows 10/11 PC
- Fanatec CSL Elite pedals plugged in via USB (they must show up in
  `joy.cpl` — Windows Game Controllers — even if axes look wrong there)
- Xbox One controller (USB or wireless adapter)
- The **ViGEmBus** driver (free, open source)
- The published `SimRacingController` folder

## 2. Install the ViGEmBus driver

This driver lets the app create a virtual Xbox 360 controller.

1. Download the latest release installer:
   <https://github.com/nefarius/ViGEmBus/releases>
   (file named like `ViGEmBus_*.exe`)
2. Run the installer, follow the steps, **reboot** if it asks.

> If the app ever says *"Could not create the virtual Xbox pad"*, this driver
> is missing or needs a reinstall.

## 3. Install the app

No .NET installation needed — the published folder is self-contained.

1. Copy the whole `publish/win-x64` folder onto the PC (e.g. `C:\Games\SimRacingController`).
2. Run `SimRacingController.exe`.
3. (Optional) Autostart with Windows: press `Win + R`, type `shell:startup`,
   then put a shortcut to `SimRacingController.exe` in that folder.

## 4. First run & calibration (do this once)

1. **Devices** section: the Fanatec pedal device should be pre-selected
   (anything with "Fanatec"/"pedal" in the name). If not, pick it from the
   list and hit **Refresh** if devices were just plugged in.
2. Pick the Xbox pad (Auto = first connected one).
3. Calibrate each pedal once — this fixes the "scuffed axes":
   - Press **Stop** if running, then **Calibrate…** next to *Throttle*.
   - Press the throttle slowly all the way down and release, a few times.
   - Press **Stop capture** → the detected axis + range are shown → **Accept**.
   - Repeat for *Brake* and (if present) *Clutch*.
4. Tune if you want:
   - **DZ** (deadzone): small value at the released end; raise it if the game
     creeps with pedals untouched.
   - **Curve**: >1 = progressive. Recommended for the **load cell brake**
     (1.4–2.0) so light presses don't lock the wheels.
   - **Smooth**: milliseconds of smoothing; raise if values jitter.
5. Press **Save** to store the profile (stored under
   `%AppData%\SimRacingController\profiles`).

Check in Windows (`joy.cpl`): while the app runs there should be an extra
"Xbox 360 Controller for Windows" — its LT/RT (or stick Y) should follow your
pedals smoothly from 0 to 100%.

## 5. Playing

### GTA V / Online

1. Load the **GTA 5 Online** profile (triggers mode), press **Start**.
2. Launch the game. In-game: drive with the controller as usual — the stick
   steers, but throttle and brake now come from the pedals.
3. Note: the game sees *two* controllers (the real pad and the virtual one)
   and merges input from both. Keep the physical pad hands-off while driving.

### Assetto Corsa

1. Load the **Assetto Corsa** profile (sticks mode), press **Start**.
2. In AC: Options → Controls → choose the virtual Xbox 360 pad and assign:
   - Steer → Left stick X
   - Throttle → Right stick Y
   - Brake → Left stick Y
3. Set the in-game filters/gamma to taste; the app's curves already do most
   of the shaping.

### Other games

Any game that supports Xbox controllers works with the triggers mode. If a
game lets you pick axes freely (sims do), the sticks mode gives finer control.

## 6. Headless debug mode

If something misbehaves, run in a terminal:

```bat
SimRacingController.exe --console
SimRacingController.exe --console "C:\path\to\profile.json"
```

Prints live throttle/brake/clutch percentages, loop rate and device errors.
Stop with `Ctrl+C`.

## 7. Troubleshooting

| Symptom | Fix |
|---|---|
| "Could not create the virtual Xbox pad" | Reinstall ViGEmBus, reboot |
| Pedal device not in the list | Replug USB, press **Refresh**, check `joy.cpl` |
| Pedal reacts inverted | Tick **Invert** for that pedal |
| Pedal range is backwards/partial | Re-run **Calibrate…** for that pedal |
| Car creeps without touching pedals | Raise **DZ** for throttle/brake |
| Brake too aggressive | Raise brake **Curve** (e.g. 1.6–2.0) |
| Jittery input | Raise **Smooth** (e.g. 40–60 ms) |
| Game sees two controllers | Expected — leave the physical Xbox pad idle |

## 8. Uninstall

1. Exit the app (tray icon → Exit).
2. Remove the app folder and `%AppData%\SimRacingController`.
3. Uninstall ViGEmBus via Windows Settings → Apps, if no other tool needs it.
