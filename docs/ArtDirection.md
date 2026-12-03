# Leaving — art direction

How the game looks, why, and how the art is made. [Story.md](Story.md) holds who the characters are; this file holds what they look like.

## Reference and what we took from it

The proposal names Night in the Woods (Infinite Fall) as a reference. A handful of its textures were studied for technique only; nothing from it is in this project, and none of its characters, shapes or palettes are reused. What we took is how it builds things:

| Technique | In Night in the Woods | In Leaving |
| --- | --- | --- |
| Cut-out characters | Characters are flat parts (head, body, arms, legs) moved in engine | The hare and the deer are painted parts on a joint hierarchy, animated by rotating joints |
| Flat colour, one whole shape | Clothes and body read as one silhouette; no lines inside the character | Every part is one flat colour with no per-part shading or grain, so parts of the same colour merge (a sleeve into the coat, a collar into the head). Clothes are one pear shape from collar to hem. Back limbs sit a shade darker; a faint line, a darker shade of the edge colour, runs round the outside of the whole character only |
| Small dark accents | Glasses, ties, shoes carry the detail | Ear tips, eyes, noses, hooves; knitted ribs on the scarf and sweater |
| Masked foliage | Tree canopies are white masks tinted in engine | Every tree, the maple and the willow are painted canopy shapes: clumps in three or four solid values with a leafy terminator, leaf-tipped edges, stray leaves and sky gaps, tinted by their colour and the chapter's light |
| Painted light | Streetlights cast a gradient cone sprite | Street and platform lamps cast soft cones; Wren's pendant cone comes on with `<<lights_on>>` |

What stays ours: a low-poly 3D world with real depth, human-scale proportions on tall animal bodies, knitwear as each character's signature, and a palette per chapter.

## Characters

| Character | Animal | Look | Signature |
| --- | --- | --- | --- |
| The narrator | Hare | Warm tan fur, cream muzzle, long ears with dark tips | Navy duffel coat with mustard toggles; mustard knitted scarf whose tail trails behind when walking |
| Someone | Young deer, no antlers | Russet fur, cream throat, faint fawn spots on the forehead, broad ears held out | Rust sweater with a band of cream leaves |
| Wren Hollis | Wren | Small and round, speckled brown, the pale stripe over the eye, a cocked barred tail, round spectacles | A sage cardigan over a cream front. Never shown in the present; only in the memory pictures |

In memories the narrator and Someone are children: the same rigs at about 60% size with heads a quarter larger.

## Memory pictures

Each memory shows a picture above the dialogue, as a slightly tilted print with a cream border, under the warm tint. `MemoryKit` stages each one with the rigs and flat props in a hidden preview scene, renders it at 1280 x 720 with a warm grade and a soft vignette, and keeps it in `Art/Sprites/Memories/`:

| Picture | What it shows |
| --- | --- |
| Photo | The two children under the maple, Someone's hand on the narrator's sleeve; Wren in the corner with the camera to her eye |
| Drawing | A rainy afternoon in the kitchen; Someone holding up the drawing of the tree and the house with three yellow windows |
| Leaf | Wren pressing a maple leaf into the dictionary, a child either side of the table |
| Stone | The narrator mid-throw at the river, the stone skipping; Someone watching from the bank |
| BusStop | The morning of leaving: the narrator with a suitcase, Wren holding out the tea tin, the street empty behind |
| Tea | Wren at the noisy kettle, the children at the table with two cups |
| Map | Night on the bedroom floor, the two of them kneeling over the poster, a lamp beside them |

**Leaving > Build > Memory Pictures** stages any that are missing; delete a PNG to stage it again.

The ears do the acting: they drift at rest, trail behind on a walk, sweep back on a jump and lift on a fall. Someone barely moves: deer stand very still, so his idle is a long breath, one ear flicking toward a sound, a tail twitch and a slow blink.

Sprites are unlit, so each chapter tints its characters to its light: warm at sunset (Chapters 1, 2, 5), blue at dusk (Chapters 3, 4).

## Chapter palettes

| Chapter | Light | Key colours |
| --- | --- | --- |
| 1 The hill | Sunset | Gold forest, maple red, warm sky |
| 2 The river | Late afternoon | River amber, willow green |
| 3 The neighborhood | Dusk | Violet sky, lit windows |
| 4 The house with the lights | Night | Cold blue, one warm kitchen |
| 5 The second cup | Sunset, faded | Rose sky, a dark house that lights up at the end |

### Mood

Each scene's light is graded to how the visit should feel (`MoodKit`, profiles in `Data/Moods/`). A global post-processing volume sets white balance, split toning (cool shadows, warm light), contrast, saturation and a soft vignette. Bloom only catches the lights: the threshold is 1, and the window and lamp materials are pushed just past it in amber, so lit windows glow against the dusk without the sky or faces blooming. No tonemapping: the world is painted in display colours.

| Mood | Scenes | Feeling |
| --- | --- | --- |
| Golden | Title, Chapters 1 and 2 | Warm late afternoon, long golden light, shadows a little blue |
| Dusk | Chapter 3 | Blue settling into the shadows, the lamps coming on |
| Night | Chapter 4 | Deep blue night, every warm window glowing against it |
| Grief | Chapter 5 | The same hill drained of colour, warmth faded |
| Winter | Prologue, epilogue | Cold blue outside, the kitchen's light warm |

Characters stand in that light (`Leaving/Character` shader, `CharacterMood`, `CharacterLight`): over the whole character, not part by part, the colour falls from a light head colour to a darker, cooler foot colour, and lamps, bulbs and windows warm them as they pass.

## Surfaces and light

- **One texture density everywhere.** Every built surface uses the `Leaving/World` shader (`Art/Shaders/World.shader`), which projects its texture from world space. A ten-metre wall and a thirty-centimetre shelf show their grain, mortar or boards at the same size, and a texture runs on unbroken across neighbouring blocks. It lights with the sun (with shadows), every lamp (Forward+), ambient light and fog, with a little wrap so shadow sides stay soft.
- **Pale, tileable detail, tinted by the material's colour** (`SurfaceKit`): wood grain, floorboards, siding, panelling, brick, plaster, striped and checked wallpaper, tiles, paving, concrete, asphalt, gravel, turf, roof tiles, gingham, weave, metal, stone, book spines. Each material is matched to one by name with its own repeat size.
- **A lamp is one thing.** Every lamp has its glowing bulb, a real light at that bulb in the shared lamp colour, and a soft painted cone where the light falls (`InteriorKit.AddBulbLight`, `StreetKit.AddStreetLamp`). Interior lamps cast no hard shadows, so a shade never throws a black disc across the wall.
- **Water is painted and moves** (`Leaving/Water`, unlit, colours chosen per place and light): ripple strokes, glints, sky colour toward the far shore, the far bank reflected; from the side, depth, light shafts and a bright surface line.
- **The ground is a cut-away.** Each area's near face sinks into shadow with depth; soil shows layers and stones, with the turf hanging over its edge in a ragged lip with roots.
- **Every area's ends are shown, never invisible.** The camera stops at an area's ends, so the walk ends near the screen edge, and the world gives an everyday reason the way is shut, never a wall that appears from nowhere: roadworks on roads and lanes, a footpath closed for repair outdoors, a railing and a no-access sign at the end of a platform, and a signpost where there is a way on (`EdgeKit`, `AreaCameraBounds`).
- **Rooms are closed.** Each room ends in walls just past where the player can walk; beyond them the house is cut away in the same dark section as under the floor, like a doll's house. Roofs have an underside, so an overhang never shows sky through it.
- **Prompts are notes.** The "E: Look" prompt is a crooked slip of the conversation box's notepaper with an inked key, the action in handwriting and a small tail pointing down; it sizes itself to its words.
- **Rooms are furnished.** The narrator's room above the shop: wainscot, a beam under the sloping ceiling, wallpaper, curtains, a painted night view with stars, the hill and the valley house, a radiator, an iron bed with a check quilt, a rug, a desk with drawers, a chair and the lamp, books, a wardrobe, the scarf on its hook. Wren's kitchen: wainscot, a tiled splashback, wall cupboards, hob rings, curtains, a rug, a calendar stopped at October.

## The street and the neighbours

The home street (`StreetKit`) is the same in every chapter, in that chapter's light: the bus stop, Wren's grey house with the gate, the mailbox, houses behind picket fences, Mrs Pell's brick corner shop with its lit window of tea tins, striped awning, sign and the narrator's lamp-lit window upstairs, and two street lamps. Small things change with the season: leaves along the kerb, a puddle, the chalk hopscotch, a wreath on Wren's gate in Chapter 5.

The neighbours are cut-out rigs from one parametric body (`CharacterKit.Neighbours`): **Mrs Pell**, a ewe with a cloud of cream wool, reading glasses, a green dress and apron; **Mr Brock**, a badger with his striped face, navy postman's jacket, cap and satchel; **Pip**, a red squirrel with tufted ears, a great curling tail and a yellow raincoat, a little taller each chapter. Each breathes, looks about and blinks; Pip's tail never stops.

## The children's map

The children's map is a real object (Someone's gift in Chapter 3, on the bedroom wall from Chapter 4, and what the epilogue unfolds; it is no longer a minigame, and the painted map sheet from the old map-tracing game was removed with it). The look it had, and the one to return to if the map is drawn again, was built from two kinds of reference: research on children's sketch maps of their own neighbourhood (drawn from memory as a route, streets straightened into near right angles, personal landmarks drawn far too big, only what mattered to the child), and paper-map games such as Carto and Firewatch (paper grain, visible hand-drawn line weight, low saturation, the interface treated as the paper itself).

- **The paper:** the back of a school-play poster, folded in four (creases with a light ridge), yellowed toward the worn, torn edges, a mug ring, the poster's type showing through faintly.
- **Two hands:** the narrator's pencil (thin, wobbly, slightly overshooting corners; roads, houses with hatched windows, the shop with its striped awning, Mrs Hollis's gate, the side street to the school, footprints, the pond outlined) and Someone's crayon (waxy diagonal streaks: the enormous maple in orange and red, the pond in blue, a yellow sun in the corner, a red leaf for a signature).
- **Labels** in a child's capitals: BUS, MRS PELLS, post, MRS HOLLIS, SCHOOL, ducks, park, OUR TREE in red, "start here", "this way ...".

## Menus

The menus are things the narrator would keep: options are **bus tickets**, chapters are **postcards**.

- **Type.** One family, Literata, a warm book typeface made for long reading: the semi-bold display cut (Literata 36pt) for names, titles, signs and the small print on tickets; the regular text cut for everything read at length (dialogue, notes, labels, the HUD). It replaced a stock handwriting font that read as a template; a printed storybook suits the game better. SIL Open Font Licence, in `Art/Fonts/` with its licence file.
- **Title screen.** The hill at sunset with the narrator and Someone under the maple; the camera sways very slowly. "Leaving" large in cream, "every autumn, the same tree." in warm handwriting. Four tickets, each a little crooked: Continue (its small print names the chapter it returns to), New game, Chapters, Quit. Maple leaves drift across the screen.
- **Choosing.** The chosen ticket slides out, straightens, warms, and gets its stub punched, with a soft paper sound. The mouse chooses what it hovers over, so mouse and keys always agree.
- **Chapters.** Seven postcards in a loose fan, each with a painted view of that chapter's opening. A chapter not open yet lies face down: an addressed back with "not yet" written on it. The chosen card lifts, straightens and is pinned.
- **Pause.** A crooked sheet of notepaper, "a moment." in handwriting, and two tickets.
- Everything enters in a staggered fade and rise (`MenuIntro`); all of it runs in unscaled time, so it also moves while the game is paused.

`MenuArt` paints the ticket, postcard, notepaper, pin, leaf and shade, makes the font assets, and renders the postcard pictures (`Art/Sprites/Menu/Card_*.png`; delete one to render it again).

## How the art is made

Everything is generated by editor code, so a rebuild reproduces it exactly:

- `CharacterKit` paints each part from shapes (ellipses, capsules, rounded boxes) at 400 pixels per unit, imports it with its joint as the pivot, assembles the rig and writes the clips: hare Idle, Walk, Jump and Fall; deer Idle. **Leaving > Build > Repaint Characters** deletes the parts and clips and rebuilds every chapter.
- **Leaving > Character Preview** renders both characters at rest and in several poses into `Library/CharacterPreview`.
- `PaintKit` paints the layer over the low-poly world: canopy shapes, the plank texture on house walls (with a dark eave and ridge line and window bars, added in `SceneKit.AddHouse`), and light cones. `SceneKit.BuildLighting` gives it the chapter's light. Delete `Art/Sprites/Background/Canopy*.png` to repaint the canopies.
- `SceneKit`, `ValleyKit` and the chapter builders make the environments; `AudioKit` makes the sound.

To replace a painted part with hand-drawn art, overwrite its PNG in `Art/Sprites/Characters/Rig/` and keep the `.meta` file, so the pivot (the joint) stays where it is.
