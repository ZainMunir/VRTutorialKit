# VR Tutorial Kit

A modular VR tutorial package for basic interactions, built on the XR Interaction Toolkit.

## Structure

The package ships two assemblies. The tutorial depends on the toolkit; never the reverse.

| Assembly | Location | What it is |
|---|---|---|
| `ecda.vrtoolkit` | `Runtime/Toolkit/` | Reusable VR building blocks: sockets, grabs, respawn, hinges, sliders and transform tweens, highlights, guidance arrows and escalation, conditions and progress, beats and beat directors, rig and fade, haptics, scene transitions, hands, callouts, UI Toolkit helpers |
| `ecda.vrtutorialkit` | `Runtime/Tutorial/` | The tutorial itself: manager, config and steps, the step controllers (each step runs a beat director) and the step prefabs |
| `ecda.vrtoolkit.Editor` | `Editor/` | Inspector drawers and authoring tools for the toolkit |
| `ecda.vrtoolkit.Tests.Editor` | `Tests/Editor/` | EditMode tests; only compiled when the Test Framework is present |

A project that only wants the interaction building blocks can reference `ecda.vrtoolkit`
alone and ignore the tutorial half.

### Logging

Kit code logs through `KitLog` (`Info`, `Warn`, `Error`), never `Debug.Log` directly. It writes
`[Type] objectName: message`, so every line says which component on which object logged it, and
clicking it selects that object. `Info` is stripped from release builds; warnings and errors
always log. Code without an object to pass (static or editor code) gives a tag instead:
`KitLog.Warn(nameof(MyClass), "...")`. The `KitLogUsageTests` EditMode test fails on any direct
`Debug.Log` outside `ThirdParty/`.

For the console's double-click to open the line that logged rather than `KitLog` itself, enable
**Strip logging callstack** in the Console window's menu.

#### Info logs in a build

`Info` calls are compiled in only when one of these is defined: `UNITY_EDITOR`,
`DEVELOPMENT_BUILD` or `KITLOG_INFO`. To keep them in a build:

- **Development build:** tick **Development Build** in the build profile. This also turns on the
  rest of development-build behaviour (the development console, script debugging, profiler
  connection).
- **Release build with info logs:** add `KITLOG_INFO` as a scripting define symbol, then rebuild:
  - for every build: **Project Settings → Player → Other Settings → Script Compilation →
    Scripting Define Symbols**
  - for one build profile only: the **Scripting Defines** list in that profile
    (**File → Build Profiles**)

  Remove it again for the final build. The define has to be present when the code compiles, so
  changing it triggers a recompile.

On a Quest, read the logs with `adb logcat -s Unity`, or with Android Logcat
(**Window → Analysis → Android Logcat**) if that package is installed.

## Dependencies

Declared in `package.json`:

- XR Interaction Toolkit 3.6.0
- Input System 1.16.0
- XR Core Utils 2.5.3
- Localization 1.5.9

Also required, and **not** resolvable through `package.json` because it is a sample rather
than a package: the XR Interaction Toolkit **Starter Assets** sample, imported into the
consuming project's `Assets/`. `RigController` needs it for `ControllerInputActionManager`
and `DynamicMoveProvider`.

## Unity Asset Store dependencies

These are vendored into `Runtime/Toolkit/ThirdParty/`. See `Third Party Notices.md` for the
full terms — note that **Guidance Line requires credit** in any published experience.

[SceneAttribute](https://assetstore.unity.com/packages/tools/utilities/scene-attribute-reference-scenes-in-inspector-316227)
- v1.0 is copied with slight modifications into the package, in accordance with the license it offers

[Quick Outline](https://assetstore.unity.com/packages/tools/particles-effects/quick-outline-115488#reviews)
- v1.1 is copied with slight modifications into the package, under the MIT licence of its
  GitHub release
- Its shaders and materials back the two renderer features below; its `Outline.cs` is unused,
  superseded by `SimpleOutline`

[Guidance Line](https://assetstore.unity.com/packages/tools/game-toolkits/guidance-line-303873)
- v1.0 is copied into the package

## Project setup

Two steps, both required before `SimpleOutline` / `HighlightObject` will show anything:

1. Add an **`Outline` layer** under `Project Settings > Tags and Layers`. `SimpleOutline`
   moves objects onto it to mark them for the outline pass, and logs an error if it is absent.
2. Add the `Outline Fill` and `Outline Mask` renderer features to the existing render
   pipeline (`Assets/Settings/Project Configuration/Android Preset`). The two feature assets
   ship at `Runtime/Toolkit/Art/`.

## Samples

Import **Tutorial Assets** from the Package Manager for a working tutorial scene.

## Beats

A beat is one moment in a sequence: "grab the cup", "play the intro line", "place both spheres".
A `BeatDirector` runs beats one after another. Each tutorial step is one director (on the step's
`StepController`), and the same components work for any scripted scene.

### Building a sequence

1. Add a `BeatDirector` to an object, and one child object per beat, each with a beat component.
2. Right-click the director and choose **Wire Children In Order**. It sets the director's
   **Start Beat** to the first child, each beat's **Next** to the child after it, and ticks
   **Is End** on the last one. It skips `BranchBeat`s; wire those by hand.
3. Or wire by hand: **Start Beat** on the director, **Next** on each beat, **Is End** on the last.
   A beat with no **Next** that isn't ticked **Is End** logs an error when reached, since it is
   almost always a missing wire.

Beats don't have to be children of the director. It also picks up every beat it can reach from
**Start Beat**, so a sequence can point at beats inside other prefabs.

The director starts itself on `Start`. Untick **Auto Start** to start it from an event with
`Begin()` instead. `onBeforeStart` fires before the first beat is entered, `onFinished` after the
last one is exited.

### Every beat has

- **Next** and **Is End**, as above.
- **Active During Beat**: objects turned off when the director starts, on when this beat is
  entered, and off again when it is exited (untick **Deactivate On Exit** to leave them on). Use
  it for the beat's interactables, teleport anchors and guidance. A `GuidanceEscalation` with
  **Start On Enable** in this list runs only while the beat is active.
- **Locked During Beat**: `GrabbableGroup`s locked when this beat is entered and unlocked when it
  is exited, such as the objects to put down while the player makes a choice. The beat locks in its own
  name, so it never lifts a lock the group has from elsewhere.
- **Events**: `onEnter` (after Active During Beat is turned on, before the beat starts waiting),
  `onCompleted`, and `onExit` (before Active During Beat is turned off). Use them for whatever the
  beat changes, such as playing its line or enabling a component, so the sequence shows it in one
  place. A `BranchBeat` passes straight through: its `onEnter` and `onExit` fire together, and
  `onCompleted` never does.
- `Complete()`, to finish the beat. Call it from any UnityEvent, such as a condition's `onAction`.
  Calling it again does nothing. **Complete Beat** in the component's menu does the same.

### Beat types

| Component | Completes when | Use for |
|---|---|---|
| `EventBeat` | something calls `Complete()`, or straight after `onEnter` with **Complete On Enter** | Beats finished from outside, such as by a line ending or a button press, and setup-only beats |
| `ConditionBeat` | its condition (any `ConditionSourceBase`) is met; at once if it already is | Waiting for a gaze, an orientation, a button press, the player being in an area (`ActionOnPlayerInVolume`) or a tween to finish, several at once with `ActionOnAllConditions` or any one of several with `ActionOnAnyCondition`, or anything else through `ManualConditionSource` set from an event |
| `AllOfBeat` | every beat in **Parts** has completed. All parts are entered together | Tasks that can be done in any order. Parts don't need **Next** |
| `BranchBeat` | at once: it checks its condition and goes to **If True** or **If False** (**Invert** swaps them) | Choices. Its **Next** is ignored |

`ConditionalEvent` isn't a beat: it fires `onTrue` or `onFalse` when `Evaluate()` is called, for
a one-off check inside any event.

`ConditionStateEvents` isn't a beat either: it follows a condition both ways, raising `onMet`,
`onUnmet` and `onChanged(bool)` whenever the state changes, and the current state when it's turned
on. Use it for things that should undo themselves when the condition stops being met, such as a
pad that turns while the player is on a balcony (`ActionOnPlayerInVolume`) and turns back when
they leave: bind `onChanged` to `HingeAnimator.SetState`. Put it on the object it drives.

`Nudge` isn't a beat either: its `Play()` raises `onPlay` only while the nudge is active, at most
once per **Cooldown** and up to **Max Plays** times. Point one event (a refused grab, say) at
several nudges, each in the Active During Beat of the beat it belongs to, and only the current
beat's line plays.

### Locking grabs

`GrabbableToggle` keeps its own setting (`SetGrabbable`) apart from locks. `Lock(reason)` and
`Unlock(reason)` work per reason, and the object is grabbable only while its setting is on and no
reason locks it. A lock that lands while a hand holds the object makes the hand let go; wire
`onDroppedByLock` to `RespawnableObject.Respawn` to send it back. With **Reachable While Locked**,
hands can still hover a locked object, so `RefusedGrabEvent` can hear a grab attempt, and a
`HoverVisual` with **Highlight Only While Grabbable** ticked doesn't brighten it.

`GrabbableGroup` locks every toggle under it. Toggles join when they wake up, so objects
instantiated under it later join too, and they stay members while held.

### Worth knowing

- A beat completes once. If something completes a beat before the director reaches it (a door
  opened early, say), the director passes straight over it. A sequence that loops back to a
  beat skips it for the same reason; use a new beat for each repeat.
- A run of beats that complete on enter and lead back to each other is stopped after 256 steps
  and logged as a cycle.
- **Log Graph** in the director's menu prints every beat reachable from **Start Beat**.
- **Skip Current Beat** in the director's menu completes the current beat. With
  `BeatDirectorDebug` in the scene, **N** does the same for the most recently started director
  (editor and development builds only).
- `BeatSessionLog` records directors, beats, branches, guidance and nudges (see
  [What gets logged](#what-gets-logged)). In the editor, each beat activating and completing is
  also logged to the console.


## Session telemetry

`SessionLogger` writes one JSON Lines file per session to `Application.persistentDataPath/sessions`. Add
`SessionUploader` to the same GameObject to also POST finished sessions to a telemetry server.
Uploaded files move to `sessions/uploaded/`. A request that gets no response at all is retried
once after a second. Files that still fail stay where they are and are retried on the next launch
or session end.

### API key

The uploader sends `X-Api-Key`, which must match the server's `INGEST_KEY`. Keep it out of
version control with a key file in the consuming project:

1. Copy `Assets/Resources/SessionUploaderKey.example.txt` to `Assets/Resources/SessionUploaderKey.txt`
   (create both if your project has neither; any `Resources` folder works).
2. Replace the contents with the key. The whole file is the key: no quotes, no comments.
   Surrounding whitespace and newlines are trimmed.
3. Add the key file to the project's `.gitignore`:
   ```
   /Assets/Resources/SessionUploaderKey.txt
   /Assets/Resources/SessionUploaderKey.txt.meta
   ```

The key file is the only place the key is read from; there is no inspector field, so it can't end
up in a scene or prefab. Without the file, the uploader logs a warning at startup and uploads
nothing. Sessions stay on disk and are uploaded on the first launch after the file is added.

The key still ships inside the build, so anyone with the APK can extract it. It keeps random
traffic out, nothing more. A `401 unauthorized` in the console means the key doesn't match
`INGEST_KEY` on the server.

### Grab directly from headset

- `adb pull /sdcard/Android/data/com.ECDA.VRTutorial/files/sessions LOCAL_PATH`

### Other settings

- **Endpoint:** use `https://`. An `http://` endpoint (e.g. a laptop server on the LAN) also needs
  `Player Settings > Other Settings > Allow downloads over HTTP` set to `Always allowed`.
- **Live Upload:** also uploads the running session every `Live Upload Interval` seconds
  (minimum 10), so a dashboard can follow it. The session is uploaded again when it ends, and
  that final upload is the one the server keeps.

### Carrying state across scenes

The tutorial and the experience after it each keep their own log. `ParticipantProfile` carries
what the tutorial learned about the participant into the experience.

- **Tutorial scene:** a `SessionLogger` with `Persist Across Scenes` off, so it only logs the
  tutorial, and a `ParticipantProfile` on its own GameObject.
- **Experience's first scene:** its own `SessionLogger`, with `Persist Across Scenes` on if the
  experience spans several scenes, and another `ParticipantProfile`. Coming from the tutorial,
  the tutorial's profile survives and this one removes itself; run on its own, the experience
  still has a blank profile.

Every session's `session_start` line carries the profile, and a `participant_profile` line is
written whenever it changes. `linkId` is random and joins the tutorial and experience logs;
`participantNumber` is what the participant typed, to match against a survey.

Session ids are `yyyyMMdd_HHmmss_<8 random hex>`. A non-persistent uploader holds a
`SceneTransitionController` scene change, for up to `Timeout Seconds`, while an upload is in
flight.

### What gets logged

Three components write the events below. None needs wiring; add them and they find what they
listen to.

- **`TutorialSessionLog`** (tutorial scene, next to `TutorialManager`): the tutorial's flow. It
  ends the session when the tutorial is exited with Finish or Skip, so the tutorial's log runs
  from start to that button and nothing after it.
- **`InteractionSessionLog`** (any scene with a `SessionLogger`, including the experience):
  what the participant does in the scene. Each group of events has its own checkbox
  (interactions, locomotion, conditions, respawns, UI), checked when the event happens, so they can
  also be switched at runtime. Disabling the component mutes all of them.
- **`BeatSessionLog`** (any scene with beat directors, including the tutorial): directors and
  beats, branches and conditional events, and guidance escalation. Each group has its own
  checkbox, read when the component is enabled.

`SessionLogger` itself writes the session, scene and language events, so every session has them
whichever components are present.

`SessionLogEvent` stays available for one-off moments that neither covers. It accepts a string,
bool, int or float, passed from the event or typed in the Inspector, and stores every value in
`detail` as text.

Every line is `{"t": <seconds since app start>, "utc": "<ISO 8601>", "event": "<name>", "data": {...}}`.
Names are GameObject or asset names. Durations are in seconds; `-1` means the start was not
seen.

| Event | `data` | Written by |
|---|---|---|
| `session_start` | `profile`, `project`, `appVersion`, `device`, `scene`, `locale`, `isEditor` | `SessionLogger` |
| `session_end`, `app_paused`, `app_resumed` | none | `SessionLogger` |
| `app_focus_lost`, `app_focus_gained` | none; written when the Quest system menu opens and closes, and around every pause (in the Editor, also when the Game view loses focus) | `SessionLogger` |
| `scene_loaded` | `scene` | `SessionLogger` |
| `locale_changed` | `locale` (e.g. `en`, `nl`), only when the language is switched | `SessionLogger` |
| `participant_profile` | `participantNumber`, `linkId` | `ParticipantProfile` |
| `tutorial_started` | `config`, `stepCount` | `TutorialSessionLog` |
| `config_selected` | `config`, `stepCount` | `TutorialSessionLog` |
| `step_started` | `index`, `step`, `direction` (`first`, `next`, `previous`, `skip`, `config_changed`) | `TutorialSessionLog` |
| `step_completed` | `index`, `step`, `seconds` on the step | `TutorialSessionLog` |
| `tutorial_all_steps_completed` | `seconds` since `tutorial_started` | `TutorialSessionLog` |
| `tutorial_exited` | `reason` (`finished`, `skipped`), `lastStepIndex`, `lastStep`, `seconds` | `TutorialSessionLog` |
| `director_started` | `director`, `startBeat` | `BeatSessionLog` |
| `director_finished` | `director`, `beats` entered, `seconds` | `BeatSessionLog` |
| `beat_entered` | `beat`, `type`, `director`, `order` across the session, `passthrough` | `BeatSessionLog` |
| `beat_completed` | `beat`, `seconds` since entered | `BeatSessionLog` |
| `beat_exited` | `beat`, `next`, `seconds` since entered | `BeatSessionLog` |
| `beat_branch` | `beat`, `condition`, `met`, `next` | `BeatSessionLog` |
| `conditional_evaluated` | `source`, `condition`, `met` | `BeatSessionLog` |
| `guidance_started` | `guidance` | `BeatSessionLog` |
| `guidance_escalated` | `guidance`, `level` (from 1), `provider`, `seconds` since started | `BeatSessionLog` |
| `guidance_stopped` | `guidance`, `level` reached, `seconds` | `BeatSessionLog` |
| `nudge_played` | `nudge`, `plays` so far | `BeatSessionLog` |
| `grab` | `target`, `hand` (`left`, `right`, `none`), `via` (`near`, `far`, `poke`, `gaze`) | `InteractionSessionLog` |
| `release` | `target`, `hand`, `via`, `seconds` held, `canceled` | `InteractionSessionLog` |
| `socket_placed` | `target`, `socket` | `InteractionSessionLog` |
| `socket_removed` | `target`, `socket`, `seconds` in socket, `canceled` | `InteractionSessionLog` |
| `activate`, `deactivate` | `target`, `hand` | `InteractionSessionLog` |
| `respawn` | `target`, `cause` (`left_volume`, `idle`, `direct`) | `InteractionSessionLog` |
| `condition_met`, `condition_lost` | `source`, `type` (e.g. `ActionOnGaze`) | `InteractionSessionLog` |
| `button_pressed` | `source`, `action` (input action name) | `InteractionSessionLog` |
| `trigger_entered` | `trigger`, `matched` | `InteractionSessionLog` |
| `ui_pressed` | `element`, `type` (e.g. `Button`, `Toggle`), `text`, `panel`, `hand`, `via` (`far`, `poke`, `gaze`), `system` (`uitk`, `ugui`), `enabled` | `InteractionSessionLog` |
| `ui_changed` | `element`, `type`, `text`, `panel`, `value` (UI Toolkit only) | `InteractionSessionLog` |
| `recenter` | `distance` the camera jumped | `InteractionSessionLog` |
| `move_started`, `turn_started` | `provider`, `position` | `InteractionSessionLog` |
| `teleport`, `snap_turn`, `move_ended`, `turn_ended`, `locomotion` | `provider`, `position` after, `distance`, `angle`, `seconds` | `InteractionSessionLog` |

`canceled` is true when the selection ended because something was disabled or destroyed, e.g. a
step's interaction prefab being replaced, rather than let go. `locomotion` covers providers
without their own name, such as grab-move and climb. Teleports don't also log a grab of the
floor or anchor.

UI events cover UI Toolkit panels (the kit's own) and uGUI canvases. `element` is the UXML name
or GameObject name, which stays the same in every language; `text` is what the participant saw,
and for a radio group's `ui_changed` the option they picked. `panel` is the UXML asset a
`UIDocument` shows (its GameObject's name when it has none), or the root canvas's GameObject.
A press with `enabled` false hit a control that was switched off, such as Next before the step
was done. On UI Toolkit panels a press is written when the pointer goes down on the control
(trigger pulled or poke contact), before the control acts on it, so it comes ahead of what it
caused and `enabled` is the state the participant saw; a press that slides off before release
is still written. uGUI presses are written on a completed click. `hand` is `none` and
`via` empty when no XR interactor made the press, e.g. the mouse in the editor. `ui_changed` is
only written for the control just pressed, or the group around it, so values set by code are
left out; sliders, which change while dragged, and typed text are not covered. `button_pressed`
is a controller button, not UI.
