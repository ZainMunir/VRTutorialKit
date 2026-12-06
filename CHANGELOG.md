# Changelog
All notable changes to this project will be documented in this file.

Tag commits with 
```
git tag vX.X.X [HASH]
```
where hash is optional (takes current commit without it) like
```
git tag v0.0.0 decbc73d833677b4e0b04b8e9964533bcfd87b24
```

Get commits since tag with 
```
git log vX.X.X..HEAD --oneline --no-decorate
```
like 
```
git log v0.0.0..HEAD --oneline --no-decorate
```

## v0.7.0
**Breaking.** Moves the tutorial's step orchestration onto beats: each step's `TutorialStepController` now runs a `BeatDirector`, and `TutorialSubStep` is removed in favour of `EventBeat` (`subSteps` and `isOrdered` are gone). Removes `BeatCondition`; beats use `ConditionSourceBase`, whose `IsConditionMet` is now read-only. `TutorialManager`'s callbacks are now events. Adds the beat sequencer (`BeatDirector`, `EventBeat`, `BranchBeat`, `ConditionBeat`, `AllOfBeat`, `ConditionalEvent`), guidance escalation, and session logging with an uploader (`TutorialSessionLog`, `InteractionSessionLog`, `BeatSessionLog`). Also adds the number pad and multi-hand steps, held-object interactions, doors and drawers, and skippable configs

1f11cb7 update: package version
75aec6d remove: TutorialSubStep and beat migration tool; add beat logging to sample scene
51bbcdb remove: tutorial substep leftovers and migration data from prefabs
6573cd3 migrate: tutorial interaction prefabs onto beats
d77f6b7 add: tutorial beat bridge + migration tool
1da249a refactor: beats use ConditionSourceBase, add ConditionBeat, read-only condition state
d0d0d3a add: beat sequencer (from VREmergency), guidance escalation, beat telemetry
49ff952 fix: multi-hand extra sphere persisting, text
cdf5a6d add: placementzone new mesh bowl shape
bf833f4 add: multihand step + exclusive socket, manualconditionsource, hovervisual fix
26a8771 wip: making multi-handed step
1f874a8 add: interactions with an object while held
d2f806e fix: warnings about file locations
5b67d22 add: extra log types
dd6c61c add: option to set skippable for configs
3bccc54 add: better ux for numpad
67d801d add: tutorial and general interaction logging
006829b add: re-establish samples folder link
18a8fbc add: number pad input step
f30bc7e add: continuous uploader, working at vercel endpoint, working in build
1ddeba0 add: init of session logging, local upload working
36982a7 add: triggerEvent access gameobject
a9b1200 add: respawn logic additions from outsourced
7041e6e change: grab text disappears on grab
5b6e3cd change: make door not interactable until in front of it / add small walls to reduce accidental teleport
b6cbfb6 add: simple interactable with attach point for doors/drawers
d43bbd9 add: target tag trigger event, nicer editor visuals for layers/tags
4323a24 add: promote transform tweens, haptics and glue from the apps
c4dcb36 fix: wrong repo's commit hashes
89267d6 changelog: entry v0.6.0

## v0.6.0
**Breaking.** Splits the package into two assemblies: `ecda.vrtoolkit` (reusable VR building blocks) and `ecda.vrtutorialkit` (the tutorial, which references it). Renames `IConditionSource` → `ConditionSourceBase`, `ProgressProvider` → `IProgressProvider`, `Target` → `ArrowTarget`, and the editor assembly to `ecda.vrtoolkit.Editor`. Also adds the licence and third-party notices

8b0ea5d update: package version
ca23d52 fix: outline, editor control for rig, button registration
2779a5e add: shared editor preview animation functionality
ec34d4a add: readme, licenses, third party notices
4ce5c1a refactor: full separation between core and tutorial
29b5464 refactor: component names correctness
cbd7394 add: assembly references
e09116f add: restructure scripts, separate tutorial from core
958b0f0 refactor: hygiene changes, pull out substep from change material, button action inspector fix
a13ba55 fix: forgot to update version number
686bb9e add: teleport fade, fix controls changes not applying to first step
be748dd change: disable labels on grabbable object after complete, change default config to outsourced
b4ebb0e change: blink to teleport, reduce icons on teleport controller visual
ffc3979 changelog: entry v0.5.0

## v0.5.0
Updates XR Interaction Toolkit 3.3.0 → 3.6.0. Also adds hands to the rig, handed grabs, nested sockets and guidance lines

```
de71ff9 add: hands react to ui hover
31aa597 fix: missing namespace
4a7bbd8 add: singleton base class
1b7b275 add: SlidingAnimator preview
3de2a7f fix: handedgrab overriding default attach point
d8d165b fix: progress driven effect grab progressprovider component
a5a819a add: nestedsockets mechanisms
5d11bb8 add: reduce logs, hinge preview
f37b959 add: utilities for handedness
3226fd4 breaking: handed grab interactable replaced in shape
4a73ab4 add: hands to rig
5492243 fix: missing meta file
3435134 add: handed attachpoint
e1b07fd add: allow specificity in hovervisual
46194b3 add: make events public
d6a6c3d add: DynamicUI public functionality
b9f011b add: breaking change of socketfilterbytag
c958f8b fix: guidance line build error
36a7367 add: guidance line package and move move folders
2377d1e add: actionwhilegrabbed and basic associated step
ecb9a5f refactor: moving files around and removing redundant bits
```

## v0.4.0
Localisation with English, Dutch. Version used (mostly) in Outsourced during course

```
f87abbb add: hider uses onEnable and onDisable instead of Start
dcae6f2 add: dutch translations and make it the default
af1b339 add: prevent teleport under tables
6aafb70 fix: grabmovement arrows flipping multiple times
df69084 add: all text uses localisation table now
4e494ae fix: add dependency
7280e58 add: localization package to test
c018e90 fix: int to float size, startOnEnable false
e0265a9 add: ability to set bouncing arrow size
80ee265 add: progressprovider to actiononallconditions
fe03fa0 fix: actionafterdelay multiple uses
698063c add: stacked conditional events and orientation action
cc67b27 add: general gaze action
3c5ef71 add: tags to respawn functionality
644995e add: bouncing arrow mechanism and targets, action after delay
097de98 add: ability to run something before scene change
95ff5d6 fix: disabling socketinteractabletag prevents mount
7b2974a add: separate out tutorial controls from rigcontroller
6ad8e9c add: flip arrows in grab movement + set placement as target after delay
6b77ac0 change: cuboid -> cube
0186a15 add: limit teleportable area
f25a613 add: change some wording and plane backing to UI
778b4a9 add: changes to rig
469c020 add: revert to old shader with new method
4c32e1b add: potential alternative to inconsistent outlining
2533342 update: make triggerenterevents reusable elsewhere
6fdef66 add: use new door prefab for doors task too
b23dfa7 add: hidden objects exploring task
f973f6b add: unhighlight with helper
e82f2a7 add: new way of handling socket filtering
909cdaf add: dynamic update to interactionHighlighter
020f353 add: allow setting linkedobjects in highlighter
7c6c9db add: variations of steps with teleport on both hands
74f8df5 add: fix attempts for scene transitions breaking
95d874e fix: hovervisual and highlightobject conflict
fe8fe57 add: improve hover visual to use all materials
a1eee30 add: improve hinge animator
8f2d62d fix: layering of arrow when not in overlay
faa69e6 add: videos for each step
c7b0466 add: hide controller button
157ba6d add: guide arrows in grabfarmove and different second door
c896709 fix: teleport anchor and gaze target bugs
98471c1 changelog: entry v0.3.0
```

## v0.3.0
Guiding arrows, new steps (gaze, recenter, variations of movement and grab) and reworked tooltips

### Commits
```
13b3e0d add: color interpolation effect for gaze step
c676a46 add: grab movement step
e522f28 add: change how tooltips are handled
a0862a8 add: make all tooltips right handed and flip for left instead
7667336 add: basic both controller movement steps
2da800c add: re-center step
18dd70f add: recenter tooltip
3fdbd70 add: far grab step
7c755d7 add: changed navigation between scenes
10421fd add: tutorial config selector ui
41926f0 refactor: file locations
1b97e68 add: gaze interaction step
d25705b add: guiding arrows based on target position
98075c5 add: locomotion endings closer to table
463bbba add: new table
193f6f9 fix: outline stuff unconnected
06ca15a changelog: entry v0.2.0
```

## v0.2.0
First versions of many vr interactions with placeholder video visuals, tested in other project

### Commits
```
6825a9c fix: regenerate guids for quickoutline
157a842 refactor: move quickoutline into package
224664f add: respawn objects if far away
b3c6ded add: outlined objects interaction v1
9f0da93 update: prefabs and grab interaction
c19732f update: separate collider trigger
cf98f2d add: door interaction v1
e89a69c add: dynamic text ui
793bfb8 move: ui into runtime
71a9c51 wip: door interaction
0f3aac4 init: quick outline unity package
4a4bb60 fix: held or socketed objects not removed fully
8261923 add: socket interaction v1
bde5f62 add: skip tutorial option
bcdaaaf add: smooth movement interaction v1 similar to teleport
b3f5e06 add: teleport interaction v1
a319e3e add: ui interaction step v1 complete
5d859d0 fix: video performance issues
e393bd6 wip: ui interaction step
759c78f wip: grab tutorial step
bb86c75 fix: missing material
17782cc add: substep system for managing step completion
3a7af5e wip: rig controller to choose active movement controls
631c98f fix: missing model
371e82b fix: missing theme.tss
44958b1 fix: missing panel settings
4e7fcd5 add: exit scene UI and fix missing prefab
a4b2f42 add: fading transition when exiting
d617390 fix: sample path
05e15b5 add: basic interaction prefab for grab
526d8ef add: video in ui
bb75e8e add: move tooltip logic into tooltipcontroller
d85e434 add: UI interactions
2de6a55 change: de-duplicate template scene assets
a00d8c1 fix: namespace curly brace wrong indentation
5913b0e fix: move dynamic portions into samples
5b3b954 add: all tooltips and build tested
aeabee4 add: dynamic tooltip based on tutorial step
5ad4f3c init: main scene
ce9b9b1 changelog: entry v0.1.0
```

## v0.1.0
Basic package structure following unity documentation and import tested in other project via git url

### Commits
```
b7c169a change: version and add author
a181c37 add: more structure from unity website
decbc73 init: structure
```