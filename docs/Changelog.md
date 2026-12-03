# Changelog

All notable changes to this project are recorded here, newest first.

Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Entries are grouped under Added, Changed, Fixed and Removed.

## [Unreleased]

### Added

- Tea-steeping's pot, glasses and tin have volume (`TeaArt`). They were painted with one flat gradient each and looked printed on the cloth. Now they are lit as round things by the lamp at the upper left: the teapot shaded as a glazed ball, with the window's panes caught in the glaze, the cloth's red bounced up under it, and its knob, spout (with a dark opening) and handle shaded as tubes; the glasses clear in the middle and thick toward their sides, with a dark outer and bright inner line, window reflections down the left, a sheen on the right, a thick foot with the inner floor curving across it and the far rim seen through the near; the saucers with their underside lip in shadow, a sheen on the far rim and a shadowed well; the tin with a metal highlight streak, its lid edge and a darker foot. Shadows fall to the lower right, with a tight contact shadow where each thing meets the cloth.
- Street furniture with its parts (`PropKit`), replacing single blocks everywhere: bus shelters with posts, a roof with a fascia, framed panes, a side panel, a slatted bench on brackets, a timetable case and an advert, and a litter bin beside them (the street and Chapter 3); a bus-stop flag with a bus, BUS STOP, a route number and a timetable case; park benches with cast-iron ends, armrests and slats (the hill, the park, the station); mailboxes with a domed lid, door, handle and flag (Wren's says W. HOLLIS in Chapter 4); Wren's gate of bars; the jetty in separate boards; a departures board with a hood, bezel and clock; the swing on A-frames. The buildings across the road in Chapter 3 have rows of framed windows, sills, string courses, cornices and doors. The station platform has its name board, flower planters and a luggage trolley, and the shelter a fascia, brackets, a notice case and a bin. Chapter 4's river bank has a willow, bushes, reed clumps with bulrushes, rocks in the water and a mooring post; Chapter 2's reeds are reeds, and the old bridge is coursed stone with a coping.
- No empty gaps on the street: between buildings the way through is closed (`StreetKit.CloseGap`), a tall timber side gate with a bush over it where houses stand close, a brick garden wall with coping, a wooden door, a tree, ivy and a shed roof beside the shop; the blank blocks behind the street are now the next street's houses, with roofs and lit windows.
- The memory pictures share the world's look (`MemoryKit`): surfaces from the same textures (check wallpaper, floorboards, panelled wainscot, turf, gravel, paving, brick, planks, a check tablecloth), soft shadows under everyone, window light and lamplight, and the character light falling from head to feet. Wren's kitchen has curtains, a plant on the sill, a shelf of jars, a framed picture and the lamp; her table has turned legs under the cloth; the hilltop has hills, grass and leaves; the river reeds and ripples; the old street real houses; the bedroom a rug, the end of the bed and the floor lamp.
- Lived-in rooms (`FurnitureKit`). Furniture is built from its parts instead of single blocks: a wardrobe with a cornice, plinth and panelled doors; a desk with a pedestal of drawers and brass pulls; chairs with legs, stretcher, cushion and slatted backs; a kitchen table with an apron and turned legs; panelled kitchen cupboards with a plinth; a fridge with a freezer door, chrome handles and feet in plain enamel; a made bed with mattress, pillow, turned-down sheet, a quilt hanging over the side and a folded blanket. A life around it: leaning books, a mug, a jumper over the chair, slippers, a fruit bowl, jars, pans and a ladle on a rail, a coat on the door, snapshots held on the fridge with magnets. Soft contact shadows under every piece and against the wall behind the tall ones; the desk lamp's shade glows. Things move a little (`Sway`): curtains stir, the pendant turns on its flex, pot plants shift; dust drifts in the desk lamp's light and under the kitchen pendant when it is lit. Wren's clock stays stopped at ten to six.
- Characters act their lines (`Actor`, `ActingCommands`, `CharacterKit.Acting`). Every rig (the narrator, Someone, Mrs Pell, Mr Brock, Pip) has fifteen gestures played once (nod, shake, laugh, sigh, shrug, wave, point, reach, surprised, look up, look down, think, shy, excited, hug) and six held poses (sad, listen, look down, look up, think, shy), built from its joints like Idle and Talk. Yarn directs them: `<<act Someone nod>>`, `<<pose Me sad>>` / `<<pose Me none>>`, `<<face Someone Me>>`, `<<turn_away Someone>>` / `<<turn_back Someone>>`, and `<<hug Me Someone>>`, which walks the narrator in, holds the embrace and steps back. Poses and turns let go by themselves when a conversation ends. Every conversation in the five chapters, the neighbours, the prologue and the epilogue is acted (about 490 cues): the station goodbye has Someone looking down the line as the train comes in, a real hug (or a handshake that turns into one) and a wave from under the lamp as the train pulls out; Chapter 5's narrator, alone, holds grief in poses.
- Surfaces with real material: house walls are clapboard siding (a shadow under each board, a lit lip, butt joints, grain, knots, weathered paint), brick has recessed mortar, worn edges and the odd burnt brick, roof tiles and paving vary tile by tile, plaster has damp patches. Outside walls darken toward the ground in uneven streaks (`Leaving/World` `_Grime`). Lit windows and the shop's glass are panes of room light shadowed toward the frame with diagonal sheens (`SurfaceKit.WindowPane`); dark windows and the bus shelter show the sky reflected in streaks.
- Emotional light (`MoodKit`): every scene gets a mood (Golden for the title and Chapters 1 and 2, Dusk for Chapter 3, Night for Chapter 4, Grief for Chapter 5, Winter for the prologue and epilogue), a global post-processing volume with white balance, split toning, contrast, saturation, a vignette and bloom that catches only the lights. Lit windows and lamp bulbs glow amber in HDR. Characters use a new `Leaving/Character` shader: the scene's light falls over each character as one (head colour down to a darker, cooler foot colour, `CharacterLight` gives every part its rig's feet and height), and nearby lamps warm them (`CharacterMood`). Memory pictures stay plain.
- Window views in depth (`WindowParallax`): the view through the bedroom and kitchen windows is four painted layers clipped to the glass by a sprite mask (night sky with stars and the moon, a far ridge, the hill with its maple and the valley house, and a roof, bare branch and fence just outside), and each slides with the camera by its own amount, so the view shifts like a real one as the narrator walks past.
- Foliage repainted from illustrators' tree-painting guides (Clip Studio Paint tips): every canopy is a crown of leaf clumps, each lit from the upper left in three or four solid values with a ragged, leafy line between light and shadow, leaf-tipped edges, stray leaves, sky gaps with a branch across them, contact shadows between clumps and a little cool light in the deepest shadow. Six shapes instead of three.
- The maple has a painted trunk (lean, root flare, bark strokes, knots, forking limbs) and painted side limbs instead of cylinders, two more clumps and leaves heaped round its foot.
- Leaf heaps (`PaintKit.LeafPile`) built from a few hundred overlapping maple leaves of six autumn colours, deeper ones in shadow, a shadow beneath and loose leaves round the foot. They replace the flattened spheres on the hill, the blobs along the street and the faded heap in Chapter 5.
- The view from the hill has depth (after guides on painting depth in 2D game backgrounds: several layers, each farther one paler and lower in contrast): farmland patchwork with hedge lines on the valley floor, hedgerows across the near fields, the woods crowded into masses that pale with distance, woods along the far ridges, bands of haze between layers, a slope of bushes and young trees just below the hilltop, long grass along the hilltop, birds, and maple leaves drifting down from the tree.
- Characters read as one whole shape: flat colour with no per-part shading crescents or grain (each restarted at every joint and showed the seams), clothes cut as one pear shape from shoulders to hem, and the neighbours get a high collar in their coat colour so the head sits on the body. Edges still wander slightly (`CharacterKit.HandFinish`).
- A faint line round each character's outside only (`CharacterKit.EnsureSilhouette`): every part has a silhouette sprite, its shape grown by about two pixels in a darker shade of its edge colour, and a rig draws all silhouettes behind all parts. Parts no longer carry their own dark rim, so an arm across the body or a scarf over the neck shows no line.
- Painted, moving water (`Art/Shaders/Water.shader`, `SceneKit.EnsureWaterMaterial`): long ripple strokes drifting across the surface, glints that come and go, the sky's colour reflected toward the far shore and the far bank's trees reflected in a wavering band. Seen from the side it deepens from light to the colour of the depths, with slow shafts of light, dappling and a bright line at the surface. Used by the Chapter 1 valley river, the Chapter 2 and 4 rivers, the Chapter 2 puddle and the stone-skipping river.
- Ground sections: every area's near face (soil, kerb, floor, platform) sinks into shadow with depth, and soil has a ragged turf lip with roots hanging over its top edge (`SceneKit.AddSectionDepth` writes depth into uv2; the `Leaving/World` shader reads it). The soil texture is repainted as wavy layers with seams and stones lit from above.
- The stone-skipping river rebuilt in section (`SceneKit.BuildRiverSection`): grassy bank with reeds, bulrushes, stones and bushes; the bank shelving down to a gravel bed with pebbles and waterweed; deep water behind and a see-through front over the bed. Rocks rest on a heap of stones with moss on top and a line of broken water; the sunken branch has twigs and weed; driftwood has a stub and a knot.
- Tea-steeping restaged at Wren's kitchen table at night (`TeaArt`): a painted gingham cloth under the lamp, wainscot and wallpaper, the window onto the dark hill with curtains, a shelf of jars; tulip tea glasses whose tea fills their shape, gold-rimmed saucers with shadows, rolled tea leaves, a brown teapot with steam curling from the spout (`SteamWisp`), Wren's tea tin. The colour to aim for is a little cup drawn and coloured in on a pinned note; the hint is on a slip along the table; the verdict is written on the wall.
- Map-tracing redrawn from references (`MapArt`): studies of children's sketch maps (drawn from memory as a route, streets straightened, landmarks oversized, only what mattered) and paper-map games (Carto, Firewatch: paper grain, hand-drawn line weight, low saturation, interface as the paper). The map is the back of a school-play poster, folded in four, worn at the edges, with a mug ring and faint print showing through, taped to a wooden desk under a lamp. The narrator's pencil roads, houses, Mrs Pell's shop, Mrs Hollis's gate, the side street to the school, a duck pond and footprints; Someone's enormous crayon maple with two stick figures holding hands; children's labels (BUS, MRS PELLS, MRS HOLLIS, SCHOOL, OUR TREE). A real pencil is the cursor and draws a graphite line; how close and the time are on a sticky note. The epilogue's faded version hides the note.
- Every minigame HUD is on paper (`HudStyle`): dark panels become paper slips with pencil writing, floating words are handwritten. Tea-steeping has glass tea cups on saucers, on the wooden desk, so the tea's colour shows through the glass.
- The conversation box is a sheet of notepaper (`DialogueStyle`): nine-sliced paper with a red margin along the bottom of the screen, the speaker's name in red serif, lines in handwriting, choices in the same hand with a red maple leaf beside the chosen one (`Prefabs/UI/OptionItem.prefab`, a styled copy of Yarn's).
- Characters you talk to turn to face the narrator and play a Talk loop (head nods, a gesture, an ear flick, a blink; Pip's tail too), then settle back (`Speaker`). Someone and all three neighbours have it. A PlayMode test checks it.
- Fallen leaves on the street in Chapters 1, 3 and 5: heaps against the fences and loose maple leaves lying on the pavement.
- The home street (`StreetKit`): every chapter now starts stepping out of Mrs Pell's corner shop, where the narrator rents the room upstairs, and walks the same street to the bus stop: Wren's old house and gate, the mailbox, the shop, two lamps. The bedroom is reached by "Go up to your room"; each chapter's first place has "Go home" back to the street.
- Three neighbours with lines in every chapter (`Town.yarn`, `CharacterKit.Neighbours`): Mrs Pell the ewe (shopkeeper, Wren's friend), Mr Brock the badger (postman; in Chapter 5 he hands over Wren's returned letters), Pip the young squirrel (grows each autumn and starts climbing the hill). `$ch5_letters`.
- `Leaving/World` shader: textures projected from world space so every surface has the same texture density; lights with sun, lamps, ambient and fog. `SurfaceKit` gives every environment material a pale tileable texture (wood, floorboards, brick, plaster, wallpaper, tiles, paving, roof tiles, fabric, metal, stone and more).
- Furnished rooms (`InteriorKit`): the narrator's room and Wren's kitchen gained wainscot, wallpaper, curtains, a painted window view, rugs, a proper desk and lamp, an iron bed and quilt, books, a wardrobe, a tiled splashback, wall cupboards, a calendar.
- A test checks every chapter starts on the street with all three neighbours and the shop window.
- Menus redesigned around the story's keepsakes (`MenuArt`, `MenuSelectable`, `DriftingLeaves`, `MenuIntro`, `CameraDrift`): options are paper bus tickets that slide out and get punched when chosen; chapters are postcards with a painted view of each chapter, face down with "not yet" until open; the pause menu is a sheet of notepaper. Young Serif and Patrick Hand (SIL OFL, in `Art/Fonts/` with licences), drifting maple leaves, a slowly swaying camera, a staggered entrance and a paper sound. A PlayMode test checks tickets slide when chosen and postcards are face up only once open.
- The game now runs from start to end: title screen, prologue, Chapters 1 to 5, epilogue, and back to the title.
- Title screen (`MainMenu.unity`, first in build settings): the narrator and Someone under the maple at sunset; Continue, New game, Chapters and Quit. The chapter list opens each chapter once the one before it is finished. **Leaving > Build > Main Menu Scene**; **Leaving > Build > All Scenes** builds everything and puts the scenes in play order.
- Save (`SaveSystem`): one JSON file in the persistent data folder, written when a chapter ends (sleeping or the train). It keeps the finished chapters, the scene to continue from, and the choices later chapters remember (`$ch1_wants_to_carve` and the like). A chapter restores only choices from earlier chapters, so a replayed chapter starts fresh. Tests write to a throwaway file.
- Pause menu in every chapter: Esc or the gamepad's Start; Resume or Return to title.
- Prologue (`Prologue.unity`, `Prologue.yarn`): winter, years later, a kitchen full of boxes; the tea tin and the children's map; then "The first autumn".
- Epilogue (`Epilogue.unity`, `Epilogue.yarn`): the same kitchen, now known to be Wren's and now the narrator's. The map is traced from memory on a faded sheet with no guide, clock, meter or verdict (`MapTracing_Epilogue`); `$map_accuracy` of 0.6 or more plays the walk up the snowy hill, less plays the child at the tree seen from the window. Both end with every light switched on and the card "Leaving".
- `OpeningDialogue` starts a scene's first conversation by itself. `$map_accuracy` is set after map-tracing.
- Tests: save rules, which choices carry over, the title screen's New game, the prologue playing through to Chapter 1, the epilogue lighting the house and returning to the title, saved choices reaching Chapter 5, pausing, and each opening conversation's node.

- `docs/Story.md`: the full story of the game, chapter by chapter, with the sub-plot of Wren Hollis (the woman who kept the lights on), the memories told out of order, and what each keepsake and minigame means.
- Chapter 4, the house with the lights (**Leaving > Build > Chapter 4 Scene**): Wren's lane, her kitchen, the river, the station and the bedroom. Tea-steeping for two is the chapter's minigame; stone-skipping returns on a high, fast river with three stones and no demonstration (`StoneSkipping_Ch4`, started as `stones_fast`). The chapter ends on the train after the goodbye on the platform, with the card "The next autumn".
- Chapter 5, the second cup (**Leaving > Build > Chapter 5 Scene**): the hill with nobody under the maple and a fallen limb, Wren's dark kitchen with her daughter's card and Wren's letter, tea alone (`tea_alone` numbers as the default), the light switches, the station and the bedroom. Ends on the train with "To be continued" until the epilogue exists.
- `Chapter4.yarn`, `Chapter5.yarn` and `Memories.yarn`: seven memories of childhood (`Mem_Photo`, `Mem_Drawing`, `Mem_Leaf`, `Mem_Stone`, `Mem_BusStop`, `Mem_Tea`, `Mem_Map`), opened from keepsakes in any order.
- Yarn commands: `<<depart>>` (ends the chapter from the train, like `<<sleep>>`), `<<memory on|off>>` (warm vignette and music box while a memory plays), `<<train_arrive>>`, `<<train_leave>>`, `<<lights_on>>`, `<<wait_seconds n>>`. `SetPieceCommands`, `StationTrain` and `HouseLights` run them.
- The map keepsake on the bedroom wall from Chapter 4.
- Ambient sound and music in every chapter, synthesised by `AudioKit` into `Audio/Ambient`, `Audio/Music` and `Audio/SFX`: wind, river, street, room, kitchen and station loops, a train rumble, a piece of music per chapter and a music box for memories. **Leaving > Build > Audio** makes any missing clip; replace a WAV with a recorded one of the same name to swap it.
- The characters are animals, as cut-out rigs (`CharacterKit`): the narrator is a hare in a navy coat and mustard scarf, Someone a young deer in a rust sweater with a band of leaves. Painted parts on a joint hierarchy; the hare has Idle, Walk, Jump and Fall clips, the deer a still Idle with an ear flick, tail twitch and blink. Each chapter tints them to its light. **Leaving > Build > Repaint Characters** and **Leaving > Character Preview**.
- Wren as a cut-out rig: a small round wren in a sage cardigan and spectacles. Child versions of the hare and the deer for memories (`CharacterKit.MakeChild`).
- Memory pictures (`MemoryKit`): seven scenes staged with the rigs and flat props and rendered once into `Art/Sprites/Memories/`. `<<memory on Photo>>` shows the named picture as a tilted print above the dialogue. **Leaving > Build > Memory Pictures**. A PlayMode test checks a memory shows its picture and clears.
- A painted layer over the world (`PaintKit`): every tree, the maple and the willow are flat painted canopies tinted by chapter light; house walls have planks, a dark eave and ridge line, window bars and sills; street and platform lamps cast soft light cones, and Wren's pendant cone switches on with `<<lights_on>>` (`HouseLights.glows`). The maple has two branches under its side clumps; in Chapter 5 the fallen limb takes its branch with it.
- `docs/ArtDirection.md`: the art direction, the techniques taken from the reference and what stays our own, the characters and the chapter palettes.
- Tests: the scene structure, Yarn nodes and bed flow cover Chapters 4 and 5; `DepartureTests` checks the train refuses before the chapter is finished and leaves for the next chapter after.

- Stone-skipping in Chapter 2. Someone shows one throw; the player aims with up/down, holds interact for power and throws five stones along the river. A rock, drifting driftwood and a sunken branch can stop a stone. Win at 12 total skips or 4 in one throw; a loss offers a retry. Chapter 2's stone-skipping conversation uses it in place of the placeholder.
- A fixed throw camera, framing the player, Someone and the river, that the view cuts to behind the fade (`Data/CameraBlends.asset`). A HUD with stones, skips, a power bar and an angle gauge; an aim line from where the stone leaves.
- Tests for the skip and path rules, the stone's flight, the minigame, and the minigame in the built Chapter 2.
- Map-tracing in Chapter 3. The player traces the pencil route from the bus stop to the park's tree on a hand-drawn map, with keys, a stick or the mouse, and needs 70% accuracy before 45 s run out. Chapter 3's map conversation runs it with `<<start_minigame map_tracing>>`; a loss offers a retry, and leaf-catching follows a win. Someone's hub offers the map until it is done.
- `MinigameController` holds named minigames beside the chapter's default one.
- Tests for the tracing rules, the minigame, and the minigame in the built Chapter 3.
- Tea-steeping, in its own test scene (**Leaving > Build > Tea Steeping Test Scene**) until Chapter 4 exists. Hold interact to pour until the cup is full, watch the tea darken, press interact to lift the leaves; a cup is right if the leaves come out inside the steep window, and one left too long is judged too strong. Chapter 4's version needs two good cups in a row, a miss starts the pair again, and three misses lose. Chapter 5's version (`tea_alone`) lays out two cups but needs one, with a subtler colour and a shorter window. A HUD with the cups on a table, a swatch of the colour to aim for, the good cups so far and each cup's verdict. Configs `TeaSteeping_Ch4` and `TeaSteeping_Ch5`.
- Tests for the cup and round rules and the minigame in its test scene.

### Changed

- Character animation has weight (`CharacterKit.ClipBuilder`). Every clip of every character (idle, walk, jump, fall, talk and the gestures) is shaped the way an animator would draw it: keys ease, flat at the turning points so a limb slows into each pose and out of it; each joint moves a beat behind its parent, so the head trails the body and the ears and scarf trail the head; a gesture that returns to rest winds up a little the other way first and swings a little past rest before it settles (both capped so they never read as moves of their own). The narrator blends between standing, walking, jumping and falling instead of cutting, and conversations blend a little more slowly into and out of their gestures.
- All text is set in Literata (SIL OFL, `Art/Fonts/`): the regular text cut for dialogue, notes, labels and the HUD, the semi-bold display cut for names, titles and signs (`MenuArt.Hand`, `MenuArt.Serif`). It replaces Patrick Hand and Young Serif; a stock handwriting font read as a template, a printed storybook reads as the game. Each face carries a scale so the sizes set for the old fonts still fit. Signs (ROAD CLOSED, BUS STOP, the station's name) use the display cut instead of the default sans.
- Wren's kitchen window shows a painted view of the hill (snowy in the prologue and epilogue) instead of flat shapes. The station platform's front is a plain cut-away instead of stretched paving.
- Lamps match their light: street and platform lamps cast real light at the bulb; the bedroom desk lamp and Wren's pendant have their light at the bulb in the shared lamp colour; interior lamps no longer cast hard shadows across the walls. The bedroom window shows a painted night view instead of a flat panel. Floors' front faces are a plain darker cut-away.
- Chapter 3's street is the shared home street; its bicycle and hopscotch stay. Chapter 3 starts on the street rather than at the bus stop.
- Chapter 3's bed now leads to Chapter 4 with no card. Chapter 5 now leads to the epilogue with the card "Years later".
- `PlayerMovement` turns a character rig by mirroring its scale (`rig`), instead of flipping a single sprite. The old placeholder sprites and clips in `Art/Sprites/Characters/` and `Art/Animations/Player|Companion/` are no longer used.
- Chapters 1 to 3 carry the sub-plot: the photo and drawing hint at the woman behind the camera; a flask and two cups "For the two on the hill. — W." wait on the Chapter 2 jetty, with a new topic for Someone; in Chapter 3 the mailbox on the old street gives back the name W. HOLLIS, the gate and Someone's house topic follow it, and later looks at keepsakes offer their memories.
- Stone-skipping plays on a side-on river shown only during the minigame. Behind the fade, the player and Someone stand on the bank at the left and the water runs to the right, cut open so the rock, the sunken branch under the surface and the floating driftwood all show in profile. The last throw's result holds for a moment, then the fade brings the player back to where they stood on the river bank.

- A minigame can keep the player still (`MinigameBase.PlayerCanMove`); stone-skipping does, leaf-catching does not.
- `PlayerMovement.Face` turns the player without moving them.

### Fixed

- Roofs had no underside, so from the street the overhang at each end was a hole showing the sky or the next house; the roof mesh now has a soffit (rebuilt in place, so scenes keep their reference). Street houses moved apart so neighbouring roofs no longer overlap and flicker.
- The bedroom and kitchen floors ended inside the camera's view, leaving the room standing in empty space at either end. Floors now run wider, and each room ends in walls (wainscot, dado and skirting carried round) with a dark cut-away section beyond, like a doll's house (`InteriorKit.AddEndWalls`).
- The bedroom and kitchen doors sat at the same depth as the wainscot, which covered their lower half; doors and frames now stand proud of it.
- The interact prompt wrapped its words ("Go downsta / irs") inside a fixed width. It now sizes to its text on one line, and is a crooked slip of notepaper with an inked key, handwriting and a small tail pointing at the thing.
- `<<start_minigame>>` no longer touches a destroyed dialogue runner when the scene unloads while a minigame runs.
- Areas ended at an invisible limit: the player stopped mid-street with the world carrying on past them. The follow camera now stops at each area's ends (`AreaCameraBounds`), so the walk ends near the edge of the screen, and every dead end gives an everyday reason the way is shut (`EdgeKit`): roads and lanes are up for roadworks (striped barriers with blinking amber lamps, `BlinkingLamp`, traffic cones, a ROAD CLOSED sign, a dug-up heap with a shovel), footpaths on the hill, the river and in the park are closed for repair (barrier, FOOTPATH CLOSED, cones, gravel), and a platform ends at a railing with NO PUBLIC ACCESS BEYOND THIS POINT. An end with a way on has a signpost pointing to it. Rooms already end in walls.
- Characters standing in front of one another no longer interleave (one's arm between the other's body and head): each rig is a `SortingGroup`, so a character draws as one, in front or behind by depth.

## 2026-12-03

### Added

- Minigames you talk through. **Steps:** `<<minigame_step id index [choice]>>` plays one step of a minigame from Yarn (a throw, a cup, a round) and sets `$step_result` ("great", "ok", "fail"), `$step_score`, `$minigame_over`, `$minigame_won` and the minigame's own variables (`MinigameBase.PlayStep`, `StepVariables`); `<<end_minigame>>` puts the minigame away. **Asides:** a second Yarn runner (`AsideChannel`, `AsidePresenter`) speaks short lines during play without pausing it. A minigame's `Talk("event")` becomes the node `<talkPrefix>_<event>` (`MinigameTalk`); a node tagged `aside` is dropped if another is playing, `aside must` queues; a missing node is silent; asides have no choices (`AsideNodes_HaveNoChoices`). `<<wait_asides>>` waits for them to finish.
- Stone-skipping is three throws, each with its own obstacle layout (`ThrowSetup`), one step each, in Chapter 2 (`stones`) and Chapter 4 (`stones_fast`). Win at 7 skips in total (6 in Chapter 4) or 4 in one throw; if all three fall short, Someone says "Again?" and the round starts over. The demonstration can be skipped (`known`).
- Tea-steeping is three cups in Chapter 4 (`tea`): the narrator's paws pour and lift the strainer, and Someone's hoof slides cups across, taps while waiting and steadies the first over-pour. Pouring past full spills (`spillMargin`). Cup 3 is two cups at once, chosen with left and right. A failed cup is poured again on its own. The news of the job overseas is told in asides while cup 2 steeps (`$ch4_revealed`), and `<<wait_asides>>` holds the answer until it is finished. Chapter 5 (`tea_alone`) is one cup, alone, with a second cup untouched. `TeaLevel`, `TeaHands`.
- The moon battle (`Minigames/MoonBattle`): a Halloween argument about the moon becomes a pretend battle in Chapter 3 (`battle`) and, with Pip on the snowy hill, in the epilogue (`battle_pip`). Three hearts each, a moon that changes phase every round, a d6 plus 2 when the move suits the phase, and Someone cancels one hit ("Nope. Cloak of moon-proofing."). A loss loops back with "Best of three."; a win leads to "We were both wrong." / "Good. A draw." The epilogue adds "Make up a rule", which always lands and sets `$played_along`. `BattleRules`, `BattleArt` (the crayon overlay). Pumpkins and paper bats on Chapter 3's street.
- Leaf-catching's callouts are asides (`Ch1_Leaves_*`; `Ch3_Leaves_halfway`, a `must` aside) instead of text in the code.
- Tests: the three-throw rules, the tea levels and spills, the battle rules, the aside channel, stepped minigames, and each chapter's minigame in the built scene. EditMode 189, PlayMode 140.

### Changed

- Chapter 3's map is Someone's gift ("Hold out your hands."); there is no tracing. It still hangs on the bedroom wall from Chapter 4 and opens `Mem_Map`.
- The epilogue's closing shade is chosen by how the battle with Pip is played, not by a map: `$epi_played_along` (made up a rule at least once) picks `Epi_Close`, otherwise `Epi_Far`. Both are rewritten around the battle and go to `Epi_Lights`.
- `docs/Game.md`, `Story.md` and `DevNotes.md` describe the above; DevNotes has a section on writing aside lines. The comment examples for named minigames now use `battle`.

### Removed

- Map-tracing: `Scripts/Minigames/MapTracing/`, its tests, config assets, HUD, `MapArt` and its wiring in the scene builders; `$map_accuracy` and `$epi_traced`. The history of it below stays as it was.

## 2026-10-22

### Added

- Chapters 1 to 3 connect into one build. Finishing a chapter and sleeping in the bedroom loads the next chapter; Chapter 3 shows a "To be continued" card and returns to Chapter 1.
- A bedroom in every chapter, reached by "Go home": a bed, a window to look out of ("Look outside"), a desk lamp, and keepsakes — a photo of the two children under the maple, Someone's drawing and the old bus ticket in every chapter, the pressed leaf from Chapter 2 on, and the skipping stone in Chapter 3. Each has first-look and later-look lines.
- `ChapterTransition`: chapters open by fading in from black; sleeping fades out over 1.2 s, shows an optional card and loads the next scene.
- Yarn command `<<sleep>>` and the variable `$chapter_finished`, declared in the new `Shared.yarn`.
- Tests: bedroom and chapter-link structure for all three chapters, Yarn bed nodes, fader and transition behaviour, and sleeping through each built chapter.

### Changed

- Chapter 1 is built on the area system: the hill and the bedroom. The leaf-catching test scene is unchanged.
- `ScreenFader` can start black, show a card line, take a duration per fade, and lets the newest fade win when two overlap.
- `DialogueBridge` keeps the player still when a conversation ends during the sleep fade.
- `SceneKit.BuildChapterRig` takes the next scene and card text.

### Fixed

- Arriving in an area no longer lands the player inside another exit's prompt, where one more press would send them somewhere else. Chapter 3's "Go home" moved to the second house on the street; the hill and park landings moved clear of their exits. An EditMode test checks every exit.
- PlayMode tests that end mid-conversation now stop the dialogue before the next test, so Yarn's line fades no longer touch a scene that has been unloaded.
- The Yarn project had stopped picking up `Chapter2.yarn` and `Chapter3.yarn`; it was reimported. Reimport it after adding a `.yarn` file.

## 2026-10-09

### Added

- Areas: a chapter can be made of several small places. `Area`, `AreaExit` and `AreaManager` in `Scripts/World/`; `ScreenFader` for the fade between them.
- Chapter 2, the river, as a greybox scene with three areas: the path, the river bank and the old bridge. Placeholder dialogue in `Chapter2.yarn`.
- Chapter 3, the neighborhood, as a greybox scene with three areas: the bus stop, the street and the park. Placeholder dialogue in `Chapter3.yarn`. Leaf-catching returns under the park maple with the Chapter 3 config.
- Cameras for Chapters 2 and 3: a wide establishing shot when the chapter opens (`EstablishingShot`) and a closer shot while talking to Someone (`DialogueCamera`).
- Yarn command `<<skip_minigame>>`, standing in for stone-skipping and map-tracing until they are built.
- Dusk sky for Chapter 3 (`SkyDusk` texture and material).
- Tests: EditMode tests for the structure of the built chapter scenes and for Yarn node names; PlayMode tests for travel between areas. Run from **Leaving > Tests**. Unity Test Framework 1.8.0 added to the package manifest.
- Menu items **Leaving > Build > Chapter 2 Scene** and **Chapter 3 Scene**.

### Changed

- Scene-building code shared between chapters moved from `Chapter1SceneBuilder` to `SceneKit`. Chapter 1's generated scene is unchanged.
- `Interactable` raises a C# event on interact. `PlayerMovement` gained `SetBounds` and `Teleport`. `Interactor` hides its prompt when disabled.
- The `Leaving` assembly references Cinemachine.

## 2026-10-01

### Added

- Git repository with Unity `.gitignore` and `.gitattributes`.
- Packages: Timeline 6.6.0 and Yarn Spinner for Unity 3.2.8.
- `Assets/_Game/` with the `Leaving` and `Leaving.Editor` assembly definitions.
- Player: `PlayerMovement` (side-on walking with acceleration ramps and ground following), `Interactor`, `Interactable`, and an on-screen interact prompt.
- Input actions asset with Move and Interact for keyboard and gamepad.
- Chapter state: `ChapterState` with dialogue-complete and minigame-complete flags.
- Minigame framework: `MinigameBase`, `MinigameController`, `MinigameConfig`, `MinigameTestRunner`.
- Leaf-catching minigame: spawner with object pool, leaf motion, catch zone, HUD, companion callouts, and configs for Chapter 1, Chapter 3 and a quick test.
- Dialogue: `DialogueBridge` with the Yarn commands `<<start_minigame>>` and `<<dialogue_complete>>`; `Chapter1.yarn` with placeholder lines, one branching choice, and win, loss and retry paths.
- `Chapter1SceneBuilder` editor tool (menu **Leaving > Build**) that generates the greybox Chapter 1 scene and the leaf-catching test scene.
- Scenes: `Chapter1.unity` (first in build settings) and `Tests/LeafCatching_Test.unity`.
- Placeholder art: hill mesh, primitive maple tree and stone, capsule-figure sprites, leaf sprite.
- Generated placeholder textures in `Art/Textures/`: grass with scattered leaves, layered earth, tree bark, and a sky panorama with a warm horizon and soft clouds. The sky is a skybox material; the hill mesh gained UVs.
- Jump: variable height (hold for a full jump of 1.4 units, tap for a short hop), coyote time, jump buffering and faster falling. Jumping is locked during dialogue and allowed during leaf-catching.
- Placeholder player animation: Idle, Walk (4 frames at 8 fps), Jump and Fall clips with an Animator controller in `Art/Animations/Player/`, frame sprites in `Art/Sprites/Characters/`, and `PlayerAnimation` to pick the state.
- Companion idle animation: a slow breath and an occasional blink, in `Art/Animations/Companion/`.
- Five more things to interact with on the hill: a bench, a pile of leaves, and viewpoints for the river, the house and the sunset. Each has a first-look text and a different text on later looks.
- Conversation hub with Someone: after the opening, talking again offers a list of topics. Looking at something unlocks a topic about it; each topic is asked once. Some lines depend on earlier choices.
- Leaf-catching can be replayed from the hub after it is won.
- `docs/Game.md` with the game idea, movement references, player moveset, prototype scope, tech choices and project structure.
- `docs/Changelog.md`, this file.

### Changed

- `Chapter1.yarn` restructured: `Ch1_Someone` is the entry point, `Ch1_Opening` runs once, `Ch1_Hub` handles every later conversation, and variables are declared in `Ch1_Variables`. The opening gained a second choice.
- Background replaced with the view from the hill: a valley with a winding river, a golden autumn forest, a house with lit windows, distant hills, and the sun setting behind them under a sunset sky. The hilltop is now a narrow ridge so the valley shows behind the characters.
- Lighting changed to a low sunset light coming from the sun in the backdrop. Fog removed.
- The interaction prompt is now a dark rounded box with a key cap and the action, sized to its text. The leaf-catching counter and timer sit in the same kind of box; all HUD text is cream.
- The companion's speaker name in dialogue changed from "Him" to "Someone".
- Controls: Space and gamepad South now jump. Interact, dialogue advance and leaf catch are E and gamepad West.
- Camera follows vertical movement more slowly so it does not bounce with each jump.
- Camera moved closer: 8.5 units back, 1.25 units above the player's feet. Only the underside of the maple canopy shows, in the top corner of the frame.
- Player and companion placeholders replaced: capsule figures became simple painted characters at `Art/Sprites/Characters/Player.png` and `Companion.png` (128 x 256).
- Camera lowered and levelled: no downward pitch, 1.75 units above the player's feet, 16 units back, field of view 40. The scene now reads side-on and the whole maple fits in frame.
- Hill mesh gained an earth-coloured front face along its near edge, so the ground shows as a solid band across the lower third of the screen.
- Rewrote `docs/Game.md` to follow the senior project proposal for *Leaving*: 2.5D narrative game, six chapters, four minigames, Yarn Spinner dialogue, minigame framework, save design, checkpoints and cut order. Removed the earlier placeholder platformer concept (triple jump, glide, stamina climbing).
- Planned project structure reorganised around chapters, minigames and dialogue.

### Fixed

- The key letter in the interaction prompt sat right of centre in its key cap. It now fills the cap and centres itself.
- Generated sky had no visible clouds, because the painter used `Mathf.SmoothStep` as an edge function. The scene builder now has its own `Ramp` helper for that.
