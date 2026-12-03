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
| 3 | Moon battle | Leaf-catching |
| 4 | Tea-steeping | Stone-skipping |
| 5 | | Tea-steeping |
| Epilogue | | Moon battle |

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

Each has clear rules, a visible goal and a win/loss state. The returning version runs the same code with a different config asset. The characters talk while the player plays: see "Talking while playing" below.

### Talking while playing

Two mechanisms put the story inside the games. Both are written in Yarn.

**Steps.** A stepped minigame is played one step at a time from dialogue. `<<minigame_step id index [choice]>>` starts the minigame if it is not running, plays that one step (a throw, a cup, a round of the battle) and waits for it to end. The minigame stays set up between steps, so ordinary conversation, with choices, happens in the dialogue box between them. When a step ends it sets:

| Variable | Meaning |
| --- | --- |
| `$step_result` | `"great"`, `"ok"` or `"fail"` |
| `$step_score` | the step's score: skips in a throw, damage dealt in a round, 1 for a cup made and 0 for one that went wrong |
| `$minigame_over` | the minigame is no longer running |
| `$minigame_won` | the minigame ended in a win |

Each stepped minigame also sets its own variables (`StepVariables`): the battle sets `$moon_phase`, `$my_roll`, `$their_roll`, `$their_move`, `$hearts_me`, `$hearts_them`, `$cancelled` and `$played_along`; tea sets `$tea_verdict` (`"good"`, or `"weak"`, `"strong"` or `"spilled"` for the cup that went wrong). `<<end_minigame>>` tears the minigame down (camera and overlay put back) and clears any asides, so the closing conversation happens in the normal scene. The optional `choice` argument passes a Yarn choice to the minigame: the battle takes the move's id, stone-skipping takes `known` to skip Someone's demonstration. Leaf-catching is not stepped; it still runs with `<<start_minigame>>`.

**Asides.** Short lines spoken during play that never pause it. A minigame raises a named event (`Talk("flying")`); `MinigameTalk` turns it into the Yarn node `{talkPrefix}_{event}`, with the event verbatim and lowercase, and a second Yarn runner speaks that node as a subtitle-style line out of the way of the play area. A node is an aside if its header says `tags: aside`; with `tags: aside must` it queues behind the aside that is playing instead of being dropped. Only one plays at a time. A missing node is silent, so a writer adds a line without touching code. Asides have no choices (a test enforces it), so the player only ever answers at pauses. `<<wait_asides>>` holds the conversation until no aside is playing or queued, so news told in asides is finished before the next line. The events each minigame raises are in [DevNotes.md](DevNotes.md).

### Leaf-catching

Chapter 1. Leaves fall from the maple tree for about 60 seconds. The player moves left and right and presses interact to catch a leaf inside the catch zone. HUD shows leaves caught against a target of 10 and a countdown timer. Win by reaching the target in time; otherwise lose, with a retry. The companion calls out leaves as they fall, and after every third catch and at the halfway point; these are asides (`Ch1_Leaves_*`).

Chapter 3 version: fewer leaves, a sideways wind, smaller target and timer, and no callouts from the companion apart from one line at the halfway point (`Ch3_Leaves_halfway`, a `must` aside).

Implementation: `LeafSpawner` instantiates pooled leaf prefabs at random positions across the canopy width. `LeafMotion` applies downward velocity, sine-wave sway and a constant wind vector. Leaves below the ground line return to the pool. The catch zone is a trigger collider in front of the player.

Config: `spawnInterval`, `fallSpeed`, `windStrength`, `targetCount`, `timeLimit`, `companionCalloutsEnabled`, `talkPrefix`.

### Stone-skipping

Chapters 2 and 4. Three throws, one step each, and every throw has its own layout of the river. Someone throws one stone to show how before the player's first throw in Chapter 2, unless the player says they already know. Up and down tilt the throw between 5° and 45°; holding interact builds power, which stops at full; releasing throws. Around 15° skips best; steeper throws arc higher but skip less. The stone skips along the river in shrinking arcs. A rock or a log of driftwood drifting with the current stops a stone that lands on it, and a sunken branch knocks down one that passes too low. Only the skips before an obstacle count.

Chapter 2 (`stones`): throw 1 has one rock, throw 2 two logs of driftwood, throw 3 a sunken branch and two rocks. Win when the three throws add up to 7 skips or any single throw reaches 4. A throw of 4 or more is a "great" step, any skips are "ok", none is "fail". If the three throws fall short, Someone says "Again?" and all three start over.

Chapter 4 version (`stones_fast`): a faster, choppier river (higher `waterSpeed`), a narrower good angle (`angleTolerance`), one more obstacle in each layout, a target of 6, and no demonstration. A loss offers "Again." or "Leave it."; leaving it counts as done.

Implementation: no water physics. `SkipThrow` gives quality from the angle and skips = round(power × quality × `maxSkips`). `StonePath` lays out the arcs (each `decay` times shorter and lower than the last, the first one's length set by power and its height by angle) and walks them against the obstacles. `StoneFlight` animates the result with a splash at each touch. A fixed wide camera holds the whole flight, and stays for the talk after the last throw until `<<end_minigame>>`.

Config: `maxSkips`, `targetTotal`, `singleThrowWin`, angle range and ideal, `angleTolerance`, `powerFillRate`, arc lengths, `decay`, `waterSpeed`, `throws` (three `ThrowSetup`s, each a list of obstacles), `companionDemo`, `talkPrefix`.

### Moon battle

Chapter 3 (`battle`) and the epilogue (`battle_pip`). A pretend fantasy battle, played one round per step from dialogue, with a crayon-drawn overlay on the real scene: the moon in its phase, the die, hearts and the moves.

Each side has 3 hearts. The moon changes phase every round (new, crescent, half, full, and round again) and each move suits one phase. On the player's turn, a Yarn choice of three made-up moves (Lunar Spear, Pumpkin Shield, Shadow Step) rolls a d6, plus 2 when the move suits the phase. 4 or more hits for 1 heart and 7 or more for 2. The opponent then picks the move that suits the phase (Bat Swarm, Harvest Glare, Cloak of Leaves; under a crescent, the first) and rolls the same way. A round's step result is "great" for 2 hearts dealt, "ok" for 1 and "fail" for none.

Chapter 3: the opponent is Someone, who cancels the first of the player's hits ("Nope. Cloak of moon-proofing."). The battle loops on a loss ("Best of three.", hearts and moon reset, a different line each time), so the chapter's battle always ends on a win, and the making-up follows: "We were both wrong." "Good. A draw." Leaf-catching follows in the same park.

Epilogue version: the opponent is Pip on the snowy hill, who does not cancel anything. A fourth move, "Make up a rule", skips the roll and always hits for 1; choosing it at least once sets `$played_along`. There is no loss loop: win or lose, `$epi_played_along` picks the closing passage (see [Story.md](Story.md)).

Implementation: `BattleRules` holds the rules (rounds, hearts, rolls) with no scene and takes its die as a function so tests can fix the rolls. `MoonBattleMinigame` plays a round as a step and `MoonBattleView` shows it. `BattleArt` paints the overlay.

Config: `hearts`, `dieSides`, `phaseBonus`, `hitOn`, `critOn`, `playerMoves`, `opponentMoves` (each a `BattleMove`: id, label, the phase it suits, whether it bends the rules), `opponentBends`, `loopOnLoss`, `seed`, `opponent`, `talkPrefix`.

### Tea-steeping

Chapters 4 and 5. A close view of Wren's kitchen table. Hold interact to pour (the narrator's paws tilt the kettle), watch the tea darken, press interact to lift the leaves out. A cup succeeds if the steep time lands in the window shown by the tea's colour. Pouring past full by more than `spillMargin` spills the cup. Leaving the leaves in for `overSteepTime` judges the cup too strong without a press.

Chapter 4 is three cups in one sitting, one step each. Someone's hoof slides each cup in, taps the table while it waits, and steadies the narrator's cup the first time they over-pour, which counts as saved; after that an over-pour spills. Cups 1 and 2 are single cups with a steep window of 3 to 5 seconds. Cup 3 is two cups at once, his and the narrator's, with windows of 3 to 5 and 3.4 to 4.8 seconds; left and right choose the cup and interact acts on it. A cup that goes wrong is poured again on its own, and earlier cups stay done, so the game is never lost. The news of the job overseas is told in asides while cup 2 steeps; the answer is asked at the pause after it (see [Story.md](Story.md)).

Chapter 5 version: the player brews alone, with no hoof, so nobody steadies a spill. There is one level, a single cup with a window of 3.4 to 4.8 seconds and a subtler colour cue (`colorCueStrength` 0.6). Two cups are laid out (`cupsShown`) but only one is made. The second cup is left untouched, which the story treats as the scene's ending, not a failure.

Implementation: per cup, a sequence of Pouring, Steeping (colour interpolated with `Color.Lerp`, scaled by `colorCueStrength`) and Judged. `TeaCup` holds a cup's rules, `TeaHands` the paws and the hoof.

Config: `pourRate`, `spillMargin`, `overSteepTime`, `timerScale`, `levels` (each a `TeaLevel`: the steep window, and an optional second cup with its own window), `cupsShown`, `companionHands`, `hoofSavesSpill`, `colorCueStrength`, `darkestAt`, `talkPrefix`.

## User interface

Kept minimal so the environment and characters fill the screen.

- Dialogue box with selectable choices
- Context prompts that appear only when needed
- Minigame HUD: timer, target count, hearts or cups as required
- Asides: a small line of speech near the speaker, out of the play area, that advances by itself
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
├── Data/Minigames/       LeafCatching_Ch1, LeafCatching_Ch3, LeafCatching_TestQuick, StoneSkipping_Ch2, StoneSkipping_Ch4, TeaSteeping_Ch4, TeaSteeping_Ch5, MoonBattle_Ch3, MoonBattle_Epilogue
├── Dialogue/             Leaving.yarnproject, Shared.yarn (variables every chapter uses), Chapter1.yarn, Chapter2.yarn, Chapter3.yarn
├── Input/                LeavingInput.inputactions (Move, Jump, Interact)
├── Prefabs/Minigames/    Leaf
├── Scenes/
│   ├── Chapter1.unity, Chapter2.unity, Chapter3.unity
│   └── Tests/LeafCatching_Test.unity
├── Scripts/
│   ├── Camera/           EstablishingShot, DialogueCamera
│   ├── Core/             ChapterState, ChapterProgress, ChapterTransition (opening fade-in; sleep and load the next chapter)
│   ├── Dialogue/         DialogueBridge, AsideChannel, AsidePresenter
│   ├── Editor/           SceneKit, Chapter1SceneBuilder, Chapter2SceneBuilder, Chapter3SceneBuilder
│   ├── Minigames/
│   │   ├── Framework/    MinigameBase, MinigameController, MinigameConfig, MinigameTalk, StepResult, MinigameTestRunner
│   │   ├── LeafCatching/ LeafCatchingMinigame, LeafSpawner, LeafMotion, LeafCatchingHud, LeafCatchingConfig
│   │   ├── StoneSkipping/ StoneSkippingMinigame, StoneSkippingConfig, ThrowSetup, Obstacle, SkipThrow, StonePath, ThrowAim, StoneFlight, StoneSkippingHud
│   │   ├── TeaSteeping/  TeaSteepingMinigame, TeaSteepingConfig, TeaLevel, TeaCup, TeaHands, TeaSteepingHud
│   │   └── MoonBattle/   MoonBattleMinigame, MoonBattleConfig, BattleRules, BattleMove, MoonPhase, MoonBattleView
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

- `<<start_minigame>>` runs the chapter's minigame (or a named one, `<<start_minigame battle>>`), waits for it to end, and sets `$minigame_won`. Used for leaf-catching.
- `<<minigame_step id index [choice]>>` plays one step of a stepped minigame and sets `$step_result`, `$step_score`, `$minigame_over`, `$minigame_won` and the minigame's own variables.
- `<<end_minigame>>` puts a stepped minigame away and clears the asides.
- `<<wait_asides>>` waits until no aside is playing or queued.
- `<<skip_minigame>>` stands in for a minigame that is not built: sets `$minigame_won` and the chapter's minigame-complete flag. No chapter uses it now.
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
    │   │   ├── MoonBattle/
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
| 2 | Oct 22, 2026 | Chapters 1 to 3 as one connected build. Stone-skipping in Chapter 2 and the moon battle in Chapter 3 (originally planned as map-tracing). Two Cinemachine setups in a Chapter 2 scene. |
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
