# Leaving (working title)

Developer: Hung Nguyen. Senior project, Fall 2026.

Source of truth for design: *Hung Nguyen Final Proposal - Fall 2026* (dated Sept 24, 2026). This file summarises that proposal and records the project structure. Nothing here is implemented unless the [Changelog](Changelog.md) says so.

## Idea

Leaving is a 2.5D narrative game about two people who meet under the same maple tree every autumn. Low-poly 3D environments, 2D character sprites, a small story-focused world.

It is for players who enjoy quiet narrative games such as Night in the Woods (Infinite Fall), Oxenfree (Night School Studio) and A Short Hike (Adam Robinson-Yu).

There is no large world to explore. Each chapter is one visit, built around one simple activity the two characters share. Over the chapters the friendship changes, the visits grow more distant, and the player comes to understand that one of them will leave.

The story is told from one character's point of view. The companion is never fully explained: the game does not confirm whether he is a real person, a memory or something symbolic. That uncertainty is intended and must read as deliberate.

### Pillars

1. **Quiet over busy.** Framing, sound, pacing and what is left unsaid carry the story as much as dialogue does.
2. **Each chapter is a small, complete visit** that still moves the relationship forward.
3. **Activities change meaning when they return.** The same minigame comes back harder, quieter or lonelier.
4. **Linear story.** Dialogue choices colour a conversation but lead to the planned ending.
5. **Ambiguity is kept.** The companion's nature is never resolved.

## Structure

Six sequential chapters: five autumn chapters and an epilogue set years later. The epilogue plays directly from the end of Chapter 5.

| Chapter | Minigame, first appearance | Minigame, returning version |
| --- | --- | --- |
| 1 | Leaf-catching | |
| 2 | Stone-skipping | |
| 3 | Map-tracing | Leaf-catching |
| 4 | Tea-steeping | Stone-skipping |
| 5 | | Tea-steeping |
| Epilogue | | Map-tracing |

Known locations: the hillside with the maple tree (Chapter 1), the river below it (Chapter 2), the neighborhood the main character grew up in (Chapter 3), and a train station for the departure scene in Chapters 4 and 5.

Every chapter is made of a few small areas the player walks between. At the edge of an area a prompt offers the way on ("Go down to the river"); the screen fades and the player arrives in the next area.

| Chapter | Areas, in order | Someone is in |
| --- | --- | --- |
| 1 | The hill, the bedroom | The hill |
| 2 | The path, the river bank, the old bridge, the bedroom | The river bank |
| 3 | The bus stop, the street, the park, the bedroom | The park |
| 4 | Wren's lane, her kitchen, the river, the station, the bedroom | The lane, the kitchen, the river and the station |
| 5 | The hill, Wren's kitchen, the station, the bedroom | Nowhere |

A chapter ends at home. The player's bedroom is one more area in every chapter, reached by a "Go home" exit. Before the chapter is finished the bed gives a "not tired yet" line; afterwards the player sleeps, the screen fades, and the next chapter opens from black. Chapters 4 and 5 can also end on the train: once the chapter is finished, boarding it runs `<<depart>>`, which works like sleeping. Chapter 5 leads to the epilogue ("Years later"), which ends on the card "Leaving" and returns to the title screen. The game opens on the title screen; New game plays the prologue first.

The full story, the sub-plot and the memories are in [Story.md](Story.md).

The bedroom changes from night to night. It always has the bed, a window to look out of, a photo of the two children under the maple, a drawing Someone made, and the main character's old bus ticket. The pressed leaf from Chapter 1 joins it in Chapter 2 and the skipping stone from Chapter 2 in Chapter 3.

The Chapter 1 hill looks out over a valley at sunset: a river, a forest turned gold by autumn, and a single house with its lights on.

In every chapter the player can:

- Move the main character around a small outdoor area
- Interact with objects and the companion to start conversations, with dialogue choices
- Play the chapter's minigame
- Finish the chapter and move to the next through a transition sequence

Progress saves when a chapter is completed (`SaveSystem`, one JSON file in the persistent data folder): the finished chapters, where to continue, and the choices later chapters remember. The title screen offers Continue, New game and a chapter list that opens each chapter once the one before it is finished. Esc or Start pauses a chapter.

## Movement

The proposal specifies "standard 2D/2.5D movement controls" in a small outdoor area. The references set the feel:

| Game | What we take |
| --- | --- |
| Night in the Woods | Side-on movement with a light, expressive character; a small place the player crosses repeatedly |
| Oxenfree | Unhurried walking pace, 2D characters in a scene with depth, conversation as the main activity |
| A Short Hike | Relaxed, low-pressure tone; a compact space that is pleasant to move around in |

Baseline for the prototype:

- Left and right movement along the ground, following the slope of the hillside
- Jump with variable height: hold for a full jump of 1.4 units, tap for a short hop. Coyote time and jump buffering make the timing forgiving
- Short acceleration and deceleration ramps so the walk feels soft, not robotic
- 2D sprite in a 3D scene, facing the camera, flipped by direction
- Interact prompt appears near objects and the companion (for example "E Talk")
- Keyboard and gamepad through the same Input System actions

Jumping is an addition to the proposal, which only asks for standard 2D/2.5D movement. Still to decide: whether there is a run, and whether the player can move in depth or only along a fixed path.

## Minigames

Each has clear rules, a visible goal and a win/loss state. The returning version runs the same code with a different config asset.

### Leaf-catching

Chapter 1. Leaves fall from the maple tree for about 60 seconds. The player moves left and right and presses interact to catch a leaf inside the catch zone. HUD shows leaves caught against a target of 10 and a countdown timer. Win by reaching the target in time; otherwise lose, with a retry. The companion calls out leaves as they fall.

Chapter 3 version: fewer leaves, a sideways wind, smaller target and timer, and no callouts from the companion.

Implementation: `LeafSpawner` instantiates pooled leaf prefabs at random positions across the canopy width. `LeafMotion` applies downward velocity, sine-wave sway and a constant wind vector. Leaves below the ground line return to the pool. The catch zone is a trigger collider in front of the player.

Config: `spawnInterval`, `fallSpeed`, `windStrength`, `targetCount`, `timeLimit`, `companionCalloutsEnabled`.

### Stone-skipping

Chapter 2. Someone throws one stone to show how; then the player has five. Up and down tilt the throw between 5° and 45°; holding interact builds power, which stops at full; releasing throws. Around 15° skips best; steeper throws arc higher but skip less. The stone skips along the river in shrinking arcs. A rock or a log of driftwood drifting with the current stops a stone that lands on it, and a sunken branch knocks down one that passes too low. Only the skips before an obstacle count. Win when total skips reach 12 or any single throw reaches 4. Lose when the stones run out, with a retry.

Chapter 4 version: faster, choppier river (higher `waterSpeed`), a narrower good angle (`angleTolerance`), three stones, more obstacles, no demonstration.

Implementation: no water physics. `SkipThrow` gives quality from the angle and skips = round(power × quality × `maxSkips`). `StonePath` lays out the arcs (each `decay` times shorter and lower than the last, the first one's length set by power and its height by angle) and walks them against the obstacles. `StoneFlight` animates the result with a splash at each touch. A fixed wide camera holds the whole flight.

Config: `maxSkips`, `targetTotal`, `singleThrowWin`, `stoneCount`, angle range and ideal, `angleTolerance`, `powerFillRate`, arc lengths, `decay`, `waterSpeed`, the obstacle list, `companionDemo`.

### Map-tracing

Chapter 3. A hand-drawn childhood map with a dotted guide line between landmarks. The player holds the mouse button or gamepad trigger and traces the route. An accuracy meter fills while the trace stays near the guide. Win by finishing with at least 70% accuracy before the timer ends. Unlimited retries.

Epilogue version: faded map, no guide line, no timer, no loss state. The player traces from memory, and the accuracy selects which of two short closing dialogue variations plays.

Implementation: the map is a UI Image. The route is an ordered list of Vector2 waypoints in map space. Each frame while tracing, the pointer position is sampled, appended to the trace (LineRenderer) and measured against the nearest route segment. Accuracy is the fraction of samples inside `tolerance`. The route is finished when the trace has passed within tolerance of every waypoint in order. The epilogue compares final accuracy to one threshold to choose a Yarn node, so no earlier trace needs saving.

Config: `tolerance`, `timeLimit`, `guideVisible`, `hasLossState`, `mapFadeAmount`.

### Tea-steeping

Chapter 4. Hold a button to pour until the cup is full, watch the tea darken, press to remove the leaves. A cup succeeds if the steep time lands in the target window shown by the tea's colour. Two cups in a row must succeed; a miss on either restarts the pair.

Chapter 5 version: the player brews alone. Two cups are laid out but only one must succeed. The colour cue is subtler and the window slightly shorter. The second cup is left untouched, which the story treats as the scene's ending, not a failure.

Implementation: per cup, a sequence of Pouring, Steeping (colour interpolated with `Color.Lerp`, scaled by `colorCueStrength`) and Judged.

Config: `pourRate`, `steepWindowMin`, `steepWindowMax`, `timerScale`, `cupsRequired`, `cupsShown`, `colorCueStrength`. Chapter 5 sets `cupsRequired` to 1 and keeps `cupsShown` at 2.

## User interface

Kept minimal so the environment and characters fill the screen.

- Dialogue box with selectable choices
- Context prompts that appear only when needed
- Minigame HUD: timer, target count or accuracy meter as required
- Pause menu with settings and chapter select
- Under consideration: adjustable text speed and a colourblind-friendly palette

Readability is tested informally with classmates and friends.

## Technical design

### Tools

| Tool | Proposal | In this project today |
| --- | --- | --- |
| Unity | 6.3 LTS | 6000.6.4f1 |
| Cinemachine | 3.1 | 6.6.0 |
| Timeline | 1.8 | 6.6.0 |
| Yarn Spinner for Unity | 3.0 | 3.2.8, from the GitHub repository |
| Input System | yes | 1.20.0 |
| Unity Test Framework | not stated | 1.8.0 |
| Render pipeline | not stated | URP 17.6.0 |
| Blender | 5.2 LTS | external |
| Language | C# 9.0 | |
| Version control | Git 2.51 and GitHub | Git 2.55, local repository, no GitHub remote yet |
| Target | Windows PC | |

The versions installed differ from the proposal. Either the project is moved to the proposed versions or the difference is explained in the final report.

### Architecture

- **Scenes.** One Unity scene per chapter. A chapter-transition system moves between them.
- **Areas.** Within a chapter scene, each area is a root object with an `Area` component (name, walkable range). `AreaManager` keeps one area active. An `AreaExit` beside an `Interactable` asks it to travel: fade out, switch areas, move the player, cut the camera, fade in. The player, cameras, HUD, dialogue and chapter state sit outside the areas. Dialogue state is shared across a chapter's areas.
- **Chapter state.** An enum per chapter: `NotStarted`, `InProgress`, `Completed`. A chapter is finished when its dialogue-complete flag and minigame-complete flag are both true. The transition system checks those two booleans before the player can advance.
- **Dialogue.** Yarn Spinner provides branching nodes and variables. A Yarn command such as `<<start_minigame>>` starts the chapter's minigame.
- **Minigame framework.**
  - `MinigameBase`, an abstract MonoBehaviour, owns the state machine (`Idle`, `Active`, `Won`, `Lost`), exposes `Begin()`, and raises the C# event `OnFinished(bool won)` when it leaves `Active`.
  - `MinigameController`, one per chapter scene, loads the chapter's config, calls `Begin()` on the Yarn command, and sets the minigame-complete flag when `OnFinished` reports a win.
  - `MinigameConfig`, a ScriptableObject, holds the tunable numbers for one chapter's version of a minigame.
  - Each minigame has its own test scene so win and loss states can be tested with any config before it is wired into a chapter.
- **Save.** Local file, serialised with `JsonUtility`. The data is a flat list of completed-chapter IDs. Saves happen only at chapter boundaries.
- **Camera.** Cinemachine and Timeline for reusable shots and scripted transitions. At least two shot types: a wide establishing shot and a closer dialogue shot. Chapters 2 and 3 have three cameras: the follow camera, a wide establishing shot that holds for three seconds when the chapter opens, and a closer shot while talking to Someone.
- **Lighting.** Baked lightmaps for the static environments, plus one real-time directional light for the characters.
- **Audio.** Ambient sound and a basic music layer. Music comes from licensed or royalty-free libraries.

## Project structure

### Current state

Game content lives in `Assets/_Game/`. The other folders under `Assets/` come from Unity's "Get Started" tutorial template and are not used by the game.

```
Assets/_Game/
├── Art/
│   ├── Animations/       Player/ (controller; Idle, Walk, Jump, Fall clips) and Companion/ (controller; Idle clip)
│   ├── Environments/     Chapter 1 hill, valley and river; one ground mesh per area for Chapters 2 and 3; roof
│   ├── Materials/        greybox colours; Sky and SkyDusk
│   ├── Sprites/          Leaf; Characters/ (player and companion frames); Background/ (sun, glow); UI/ (panel)
│   └── Textures/         generated Grass, Earth, Bark, Sky, SkyDusk
├── Data/Minigames/       LeafCatching_Ch1, LeafCatching_Ch3, LeafCatching_TestQuick, StoneSkipping_Ch2
├── Dialogue/             Leaving.yarnproject, Shared.yarn (variables every chapter uses), Chapter1.yarn, Chapter2.yarn, Chapter3.yarn
├── Input/                LeavingInput.inputactions (Move, Jump, Interact)
├── Prefabs/Minigames/    Leaf
├── Scenes/
│   ├── Chapter1.unity, Chapter2.unity, Chapter3.unity
│   └── Tests/LeafCatching_Test.unity
├── Scripts/
│   ├── Camera/           EstablishingShot, DialogueCamera
│   ├── Core/             ChapterState, ChapterProgress, ChapterTransition (opening fade-in; sleep and load the next chapter)
│   ├── Dialogue/         DialogueBridge
│   ├── Editor/           SceneKit, Chapter1SceneBuilder, Chapter2SceneBuilder, Chapter3SceneBuilder
│   ├── Minigames/
│   │   ├── Framework/    MinigameBase, MinigameController, MinigameConfig, MinigameTestRunner
│   │   ├── LeafCatching/ LeafCatchingMinigame, LeafSpawner, LeafMotion, LeafCatchingHud, LeafCatchingConfig
│   │   └── StoneSkipping/ StoneSkippingMinigame, StoneSkippingConfig, Obstacle, SkipThrow, StonePath, ThrowAim, StoneFlight, StoneSkippingHud
│   ├── Player/           PlayerMovement, PlayerAnimation, Interactor, Interactable
│   ├── UI/               InteractPrompt, ScreenFader
│   └── World/            Area, AreaExit, AreaManager
└── Tests/
    ├── Editor/           scene structure and Yarn-node tests; the Leaving > Tests menu
    └── Play/             area travel, fader and chapter transition, and sleeping through the built chapters
```

Scenes are generated from the menu **Leaving > Build**, one builder per chapter: `Chapter1SceneBuilder` (also the leaf-catching test scene), `Chapter2SceneBuilder`, `Chapter3SceneBuilder`. What they share is in `SceneKit`. Rebuilding replaces the scene file, so hand edits to a scene are lost on rebuild; change the builder, or stop using it once the Blender environment replaces the greybox. Existing assets (sprites, materials, configs, prefab) are kept, so placeholder art can be swapped in place.

A ground mesh is kept once created, like every other generated asset. To change an area's ground profile, delete its mesh in `Art/Environments/` and rebuild.

Tests run from **Leaving > Tests** (or the Test Runner window); the menu writes a summary to `Library/LeavingTestResults.txt`. The EditMode tests check the built Chapter 1, 2 and 3 scenes: a start area outside and a bedroom with its bed, window and that chapter's keepsakes, a link to the next chapter that is in build settings, bedroom prompts that do not overlap, exits that arrive inside their target, every area reachable and with a way back, and every Yarn node named by an interactable, a `<<jump>>` or a `visited()` check present, and `<<sleep>>` only in bed nodes after the finished check. The PlayMode tests drive travel between areas built in memory, check the fader and chapter transition in memory, then load the built chapter scenes, use every exit and check the player lands on the target area's ground, watch the dialogue camera through a conversation and a minigame, and use each bed before and after finishing the chapter.

After adding a new `.yarn` file, reimport `Dialogue/Leaving.yarnproject` (right-click, Reimport) if its nodes are not found. The project did not pick up `Chapter2.yarn` until it was reimported.

Replacing a placeholder character: overwrite `Art/Sprites/Characters/Player.png` or `Companion.png` with the real PNG and keep the `.meta` file beside it. The art should face right, with a transparent background and the feet at the bottom edge. The placeholders are 128 x 256 pixels at 146 pixels per unit, which makes the character 1.75 units tall; for a PNG of a different height, set Pixels Per Unit on the sprite to its height in pixels divided by 1.75. Textures in `Art/Textures/` are replaced the same way.

Controls: A/D or arrow keys or left stick to walk. Space or gamepad South to jump. E or gamepad West to interact, advance dialogue and catch leaves. Dialogue choices use arrow keys and Enter, or the mouse.

The backdrop is built from simple shapes under `Environment/Backdrop` in the scene: valley and river meshes, sphere hills, about 420 sphere trees, a house of cubes with a prism roof, and two sprites for the sun. It is laid out for the Chapter 1 camera, which looks level from the hilltop, so the valley floor tilts up towards the distant hills to stay in view.

In dialogue the companion is called "Someone"; the player's lines are labelled "Me". The companion has an idle animation only.

Player animation: the Animator controller has four states, Idle, Walk, Jump and Fall, with no transitions; `PlayerAnimation` plays the state that matches the movement. To replace a placeholder frame, overwrite its PNG (`Player.png` is the idle frame) and keep the `.meta` file. To change the frame count or timing, edit the clip in the Animation window.

Chapter 1 interactions, left to right along the hill: river viewpoint, house viewpoint, stone, leaf pile, Someone, maple tree, bench, sunset viewpoint. The viewpoints have no prop; the prompt appears when the player stands there.

Chapter 1 dialogue structure in `Chapter1.yarn`:

- `Ch1_Someone` is the node the companion runs. It plays `Ch1_Opening` the first time and `Ch1_Hub` after that.
- `Ch1_Hub` lists topics. A topic about an object appears once the player has looked at that object, and disappears once asked.
- `Ch1_Topic_*` nodes hold one topic each and jump back to the hub.
- Object nodes (`Ch1_House`, `Ch1_River`, `Ch1_Stone`, `Ch1_Leaves`, `Ch1_Bench`, `Ch1_Sunset`, `Ch1_Tree`) give different text on a second look.
- Remembered choices: `$ch1_almost_stayed_home` and `$ch1_wants_to_carve` change later lines.

`Chapter2.yarn` and `Chapter3.yarn` follow the same structure with `Ch2_` and `Ch3_` prefixes. Their lines are placeholders.

Each chapter restores the choices saved from earlier chapters when it opens (`$ch1_wants_to_carve` and the like). A chapter opened straight from the editor, with no save, sees them at their defaults.

Yarn commands available in dialogue:

- `<<start_minigame>>` runs the chapter's minigame, waits for it to end, and sets `$minigame_won`.
- `<<skip_minigame>>` stands in for a minigame that is not built yet: sets `$minigame_won` and the chapter's minigame-complete flag. Used for stone-skipping in Chapter 2 and map-tracing in Chapter 3.
- `<<dialogue_complete>>` sets the chapter's dialogue-complete flag.

### Planned layout

All game content goes in `Assets/_Game/`, apart from template and third-party content, so the template folders can be deleted later without touching the game.

```
Assets/
└── _Game/
    ├── Art/
    │   ├── Environments/     low-poly models exported from Blender, one folder per location
    │   ├── Sprites/          the two characters, leaves, stones, cups, map
    │   ├── Materials/
    │   └── Animations/
    ├── Audio/
    │   ├── Ambient/
    │   ├── Music/
    │   └── SFX/
    ├── Data/
    │   └── Minigames/        MinigameConfig assets, one per chapter version
    ├── Dialogue/             Yarn scripts, one per chapter
    ├── Input/                input actions asset
    ├── Prefabs/
    │   ├── Characters/       player, companion
    │   ├── Minigames/        leaf, stone, cup, HUD pieces
    │   ├── Cameras/          Cinemachine camera rigs
    │   └── UI/               dialogue box, prompts, pause menu, chapter select
    ├── Scenes/
    │   ├── MainMenu.unity
    │   ├── Chapter1.unity ... Chapter5.unity
    │   ├── Epilogue.unity
    │   └── Tests/            one standalone test scene per minigame
    ├── Scripts/
    │   ├── Core/             chapter state, chapter transitions, save data
    │   ├── Player/           movement, interaction
    │   ├── Dialogue/         Yarn commands and dialogue view glue
    │   ├── Minigames/
    │   │   ├── Framework/    MinigameBase, MinigameController, MinigameConfig
    │   │   ├── LeafCatching/
    │   │   ├── StoneSkipping/
    │   │   ├── MapTracing/
    │   │   └── TeaSteeping/
    │   ├── Camera/
    │   └── UI/
    ├── Settings/             URP and lighting settings
    └── Timelines/            chapter transition and scripted scene assets
```

### Conventions

- Scripts live in the `Leaving` namespace, with a sub-namespace per folder, for example `Leaving.Minigames`. The exception is `Scripts/Camera/`, which uses `Leaving.Cameras`: a `Leaving.Camera` namespace would hide Unity's `Camera` type from the rest of the game code.
- One assembly definition at `Assets/_Game/Scripts/` so game code compiles apart from template code.
- Tunable numbers live in ScriptableObject configs, not in code.
- Config assets are named by minigame and chapter, for example `LeafCatching_Ch1.asset` and `LeafCatching_Ch3.asset`.
- Every change to the project gets an entry in the [Changelog](Changelog.md).

## Timeline

Budget: about 166 hours over thirteen weeks, 12 to 15 hours a week.

| Checkpoint | Date | Demonstrates |
| --- | --- | --- |
| 1 | Oct 1, 2026 | Chapter 1 hillside, moving and interacting with the maple tree and one other object. Opening conversation in Yarn Spinner with a branch. Leaf-catching, one win and one loss. |
| 2 | Oct 22, 2026 | Chapters 1 to 3 as one connected build. Stone-skipping and map-tracing in their chapters. Two Cinemachine setups in a Chapter 2 scene. |
| 3 | Nov 12, 2026 | Chapters 4 and 5 including the train-station departure. Both versions of tea-steeping back to back. Ambient sound and music in at least three chapters. |
| 4 | Dec 3, 2026 | Full playthrough to the end of the epilogue. Save, quit, reopen, chapter select. All four minigames and six chapters free of blocking bugs. |

The week of Nov 30 holds no new features and is reserved for fixes.

If behind schedule, cut in this order:

1. Extra Cinemachine shot types beyond the two required
2. The returning minigame versions in Chapters 3 and 4
3. Visual and audio polish

Protected: the six chapters, the four base minigames, the chapter-transition system, save and chapter select.

## Out of scope

Listed in the proposal as future enhancements:

- A second playable perspective, or two-player
- Dialogue choices that change the ending
- Mobile or console versions
- More minigames

## Open questions

- Run and depth movement: in or out
- Keep Unity 6000.6.4f1 and Cinemachine 6.6.0, or move to the proposed versions
- Delete the template content under `Assets/` or keep it as reference
- Names of the two characters
- Text speed setting and colourblind palette: commit or drop
