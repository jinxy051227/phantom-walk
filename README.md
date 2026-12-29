# Phantom Walk

**歩かずに、歩く感覚を。**  | HMD-only audiovisual walking illusion research prototype.

Can footsteps change perceived heaviness, slope and effort while a seated user remains physically still? This exploratory system combines spectral filtering and a discrete Shepard-tone layer. It does not claim to reproduce physical load, restore walking ability or provide treatment. No human results yet.

## Quick start (Unity)

1. Extract the entire folder. Install Unity Hub and Unity **2022.3.62f2** (Apple Silicon on M3), with Android Build Support, SDK/NDK and OpenJDK. Add the `unity/` folder as a project in Hub. This is a minimal starter project; Unity will generate its settings on import. OpenXR 1.9.1 and XR Management 4.4.0 are provisional pins; use your collaborator's known-working versions if different.
2. Once compilation/import finishes, select **Phantom Walk > Create or Open Lab Scene**. This generates a scene and material and adds the scene to Build Settings. No third-party models or audio downloads are required. Click Play for a non-XR smoke test. Enter starts a trial; arrow keys turn/look; 1–7 rate; Esc stops. Set Player > Active Input Handling to Both to use these desktop keys; restart if prompted.
3. On Quest: File > Build Settings > Android > Switch Platform. In Project Settings > XR Plug-in Management, enable OpenXR on Android, enable Meta Quest Support in the Android OpenXR feature settings, follow Project Validation, and confirm ARM64/IL2CPP, Vulkan, suitable minimum/target SDK per your working Quest configuration. Use your collaborator's working settings rather than overwriting them. The standalone project intentionally does not ship a fabricated XR settings asset. If importing into an existing project instead, copy `Assets/PhantomWalk` (including .meta files); use the menu in a separate scene. Built-in render pipeline recommended.
4. Enable Quest developer mode and USB debugging, connect via USB-C and Build And Run. Do not install a build on a participant before testing it yourself. With a stable chair and supervisor, start seated at rest; gaze at START for 1 s. Trials last 12 s, then rate seven items via head gaze. Look away between ratings to rearm. Look up (>~35° for 0.7 s) while running to abort, or remove headset/close app if needed. Do not stand or move legs. Stop for any discomfort. This gaze action requires neck movement; a supervisor-accessible stop should be added before testing with people who cannot do it.
5. CSV lives in `Application.persistentDataPath/PhantomWalk/` (Quest typically `/sdcard/Android/data/<package>/files/PhantomWalk/`). Use `adb pull` with actual package ID after debugging authorization. Never publish identifiable participant data.

## Audio (already generated)

All ten 48 kHz PCM WAVs are included. To regenerate on Mac:

```sh
python3 -m venv .venv
source .venv/bin/activate
python -m pip install -r requirements.txt
python audio_engine/generate.py
python -m unittest discover -s tests -v
```

Nine combinations: neutral/bright/dark spectral tilt × flat/up/down chroma trend, plus silence. Same procedural impact seeds, 100 steps/min, 12 s, equal digital RMS for audible clips, shared peak cap. Flat has the same tonal layer with stationary pitch, not an untreated natural step. Generated stimuli are original synthetic sounds, not the authors' recordings or exact replication. Device loudness and recognizability require real calibration. No headphones or external devices required in the planned experience.

## Repository layout

- `unity/` — scene generator, runtime visual scene, simple procedural leg animation, audio scheduling, gaze UI, randomized order and CSV logs.
- `audio_engine/` — synthetic footstep generator and exploratory CSV contrasts.
- `tests/` — Python unit tests; `.github/workflows/audio.yml` runs them on push.
- `docs/` — research protocol, references, hardware validation.
- `publish-github.sh` — optional new **private** repository setup; refuses to overwrite an existing repo. Review license and agree on visibility with collaborator before public release.

## Status

Audio generated and Python tests run in the authoring environment. Unity compilation, scene generation, OpenXR configuration, APK build, tracking, comfort, audiovisual timing and speaker output have **not** been validated on device. No full-body tracking, no camera bobbing, no force feedback. This is a research starter, not a finished product. Desktop preview is not evidence of the illusion. See `docs/validation.md` before experimentation.
