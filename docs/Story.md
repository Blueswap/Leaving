# Leaving — the story

The full story of the game, chapter by chapter, with the sub-plot and the memories that run beside it. [Game.md](Game.md) holds the design and the systems; this file holds what happens and why it matters. Lines quoted here are the intent; the Yarn files hold the final wording.

## In one paragraph

Every autumn, for one week, the narrator comes back to the town they left as a child and climbs the hill to the maple tree, where Someone is always waiting. They catch leaves, skip stones, fight a pretend battle over the moon, brew tea. Each year the visits are a little shorter and Someone a little quieter. Down in the valley there is a house whose lights are always on, and nobody ever seems to be home. The narrator thinks the story is about them leaving. It turns out to be about who stays, who keeps the lights on for the people who go, and what you owe them. In the last autumn it is Someone who is gone, and the narrator becomes the one who leaves a light on.

## The people

Everyone in the game is an animal: the narrator a hare, Someone a young deer with no antlers, Wren a wren. See [ArtDirection.md](ArtDirection.md).

**The narrator ("Me").** Left town at twelve when their family moved to the city. Has come back every autumn since, alone, on the bus. Now in their early twenties. Careful, funny when nervous, bad at saying the important thing. Never named, so the player can stand in their shoes.

**Someone.** The narrator's childhood friend under the maple. Always there first, never seems older, never says where he goes the rest of the year. Gentle, teasing, more interested in questions than answers. The game never says whether he is a real person who stayed, a memory, or something the narrator needs. Every scene is written so all three readings hold.

**Wren Hollis** (the sub-plot). An old woman who used to live on the narrator's street, in the house with the gate. She looked after both children on school afternoons, taught them to press leaves and steep tea, and took the photo of them under the maple. When the narrator's family moved away she gave them a tin of tea at the bus stop. Years later she lives alone in the valley house and leaves her lights on every evening in autumn. She is never seen on screen. She is present only through her house, her notes, her handwriting on a tea tin and, at the end, a letter.

### The street, and the neighbours

Every autumn the narrator rents the same room above Mrs Pell's corner shop, on the street they grew up on, and every chapter starts by stepping out of that shop. The walk to the bus stop passes Wren's old house with the gate, the mailbox with her name under the paint, and three neighbours whose small stories run alongside the five autumns (`Town.yarn`):

| | Who | What their story does |
| --- | --- | --- |
| Mrs Pell | A ewe; shopkeeper and landlady, Wren's oldest friend | Carries Wren into the present: Wren asks after "the hare child" (Ch2), Wren's name comes back (Ch3), Wren has gone to the city and the lights are out (Ch4), and the news of her death (Ch5) |
| Mr Brock | A badger; the postman | Letters in copperplate come back "return to sender" year after year (Ch2, Ch3). In Chapter 5 he hands the narrator the bundle: Wren wrote to "the hare child" at the family's old address for twelve years. The top one says "I left the lights on again tonight. In case." |
| Pip | A young red squirrel, six in Chapter 1 | Grows up one autumn at a time; sees "your friend" wave from the hill (Ch3), starts climbing the hill alone to talk to the tree (Ch4, Ch5). Pip is who the narrator finds under the maple in the epilogue, and the opponent in its battle |

## How it is told: not in a straight line

The autumns play in order, one chapter each, because each one is a single visit. The story around them does not.

1. **It starts at the end.** The game opens years later, in winter, in a kitchen full of moving boxes, the narrator finding a folded map in an old tea tin. Three lines, then the first autumn. The player does not yet know whose kitchen it is. They find out in Chapter 4, when they walk into it.
2. **Memories, in any order.** The keepsakes in the bedroom open short memories of childhood when the player looks at them at night: the photo, Someone's drawing, the pressed leaf, the skipping stone, the bus ticket, the tea tin, the map. Each chapter's bedroom offers the ones the narrator owns by then. They can be read in any order, more than once, or skipped. Read together they tell the story of Wren and of the day the narrator left, which the present-day scenes never say outright.
3. **The memories disagree with the present.** In Chapter 2 Someone teaches the narrator to skip a stone; the stone's memory has the narrator teaching him. The photo shows two children; by Chapter 5 the sun has faded one of them to nothing. Players who read the memories notice the cracks. Players who skip them get a simpler, still complete story.
4. **The ending has two shades.** The last game is a pretend moon battle with Pip on the snowy hill. Whether the player plays along, making up a rule the way Someone once did, or fights it straight decides which of two closing passages plays. The events are the same; what the narrator makes of them is not.

This keeps the design pillar that choices colour the story without changing the ending (see Game.md, Pillar 4).

### Where each memory opens

A keepsake's first look describes it; later looks offer "Remember." Memories live in `Memories.yarn` and play under a warm sepia tint with a music box.

| Memory | Opened from | First chapter it can play |
| --- | --- | --- |
| The Photo (`Mem_Photo`) | the photo, every bedroom | 1 |
| The Drawing (`Mem_Drawing`) | the drawing, every bedroom | 1 |
| The Leaf (`Mem_Leaf`) | the pressed leaf, Chapters 2 to 5 | 2 |
| The Stone (`Mem_Stone`) | the skipping stone, Chapters 3 to 5 | 3 |
| The Bus Stop (`Mem_BusStop`) | the mailbox on the old street once the name is found (Ch3); the tickets (Ch4, Ch5) | 3 |
| The Tea (`Mem_Tea`) | the tea tin in Wren's kitchen | 4 |
| The Map (`Mem_Map`) | the map on the bedroom wall | 4 |

## Prologue — Winter, years later

A dark kitchen, boxes, a radiator ticking. The narrator opens a tea tin with two names on the lid in someone else's handwriting and finds a map drawn by two children.

> Me: I drew the roads. He drew the tree.
> Me: I'd forgotten which half was whose.

Cut to the first autumn. (Played as cards over black before Chapter 1 fades in.)

## Chapter 1 — The Hill

*The first autumn in the game. Leaf-catching.*

The narrator climbs the hill at sunset. Someone is under the maple. "You came." The narrator admits, or doesn't, that they nearly turned back at the bus stop. They catch leaves together; Someone calls out each one.

What the hill shows, and what it seeds:

- **The house in the valley**, every window lit. "I've never seen anyone go in." "Maybe they leave them on for us." The sub-plot starts as a joke.
- **The stone with two sets of initials.** "Not ours. Not yet." (The initials are W.H. and A.H.: Wren and her husband. The player is not told.)
- **The bench** Someone never sits on: "I like to see who's coming up the hill."

**Bedroom memories:** *The Photo*. Age nine. A voice behind the camera says "Stand closer, you two, you're not strangers." The narrator cannot remember whose voice. *The Drawing*. Someone's crayon picture of the valley house with three windows lit: "One for you, one for me, and one for her." "Who's her?" "The lady who keeps them on."

## Chapter 2 — The River

*A year later. Stone-skipping.*

The narrator takes the path down instead of up. Someone is on the river bank, as promised. He demonstrates a throw, then lets the narrator try three, each over a different stretch of river (a rock, then drifting logs, then a sunken branch), with a remark from him on each. Down here it is louder than it looks from the top.

**Sub-plot.** The narrator walks all the way to the lit house for the first time. Nobody comes to the window. On the jetty there is a flask and two clean cups with a note under them: *For the two on the hill. — W.* The narrator decides it must be for somebody else. Someone, asked about it, only says "Two is the right number of cups."

**Bedroom memories:** *The Leaf*. Age ten, pressing maple leaves inside a dictionary at a kitchen table. "Heavy books are good for something." The hands doing it are old and freckled. *The Stone*. Age eleven, at the river: the narrator showing Someone how to skip, and Someone never managing it. "Low, and let it go late." The same words Someone said by the river this afternoon.

## Chapter 3 — The Neighborhood

*A year later, on Halloween. The moon battle; leaf-catching returns.*

For the first time Someone comes into the narrator's world: the bus stop, the street they grew up on, the park with its own small maple. It is Halloween, the light is going, and there are pumpkins on the steps and paper bats on a string. Someone brings a hand-drawn map of the neighborhood and gives it to the narrator ("Hold out your hands."): a keepsake, not a test. "It was in my coat. It's been in a lot of coats." The narrator does not remember drawing it.

Under the maple they argue about the moon. Someone says somebody has taken a bite out of it; the narrator says it is only the sun, lighting it from a different side each night. "That's what they tell you." The argument escalates, and since it is Halloween it becomes a duel: three hearts each, a moon that changes shape every round and says whose moves are strong, made-up weapons (Lunar Spear, Pumpkin Shield, Shadow Step), a die. Someone bends the rules ("Nope. Cloak of moon-proofing."). If the narrator loses, there is a dramatic death and "Best of three." When the narrator wins, Someone gives up a little too easily, and then they make up. "We were both wrong." "Good. A draw."

The leaves come again in the park, but the wind is up and Someone says almost nothing. "I'm listening. I'm just listening more."

**Sub-plot.** The dark house with the gate. The narrator knows who lived there and cannot find the name. On the mailbox, under the rust: *W. HOLLIS*. The name comes back with everything attached: the afternoons, the tea, the photo. The narrator realises the woman from their childhood street and the lights in the valley might be the same person, and that they have not thought of her in ten years.

There is one bus fewer in the evening now. "Then you'll have to leave earlier."

**Memory, from the mailbox:** *The Bus Stop*. Age twelve, the day of leaving. Wren at the bus stop with a tin of tea: "For when you come back. You'll come back." Someone did not come to the stop. "You told yourself he'd be at the tree. You never went to check."

## Chapter 4 — The House with the Lights

*A year later. Tea-steeping; stone-skipping returns. The first departure.*

The narrator arrives at dusk and the valley is dark. For the first time, the house's lights are off.

Someone is waiting not under the maple but at the house's gate. The door is unlocked. On the kettle is a note in the handwriting from the jetty: *Gone to stay with my daughter in the city for the winter. Kettle's the noisy one. Tea's where it always was. Two good cups make a conversation. — Wren.* On the shelf is a tin with both children's names on the lid.

They make tea in Wren's kitchen. Three cups, each one right or poured out and made again, as she always insisted; Someone's hoof slides each cup across the table, taps while it waits and, the first time the narrator pours too much, steadies the cup. While the second cup steeps, the narrator finally says it, a line at a time, without looking up: they have taken a job overseas. This is the last autumn they can come for a while. Maybe a long while. Someone takes it quietly ("That's good." "Ah."). The narrator answers his question after the cup, either "I won't be able to come back next autumn" or "I don't know when I'll be back," and the third cup is two at once, his and theirs.

> Someone: Then we should do it properly.

They go down to the river one last time. The water is high and fast and there are only three stones. Someone doesn't demonstrate. "You know how."

**The station.** Someone walks the narrator to the evening train, the first time he has ever come this far. The platform, a bench, one lamp, the bus timetable's bigger cousin on the wall.

> Me: Will you be here? Next year, or whenever it is.
> Someone: I'm always here. That's the trouble with me.

The train pulls out. In the window the narrator sees their own reflection and, behind it, the platform with Someone on it, getting smaller. The reflection is framed so that the player cannot be sure whether he is there or not.

**Memories:** the map Someone gave the narrator in Chapter 3 is now pinned on the bedroom wall and opens *The Map* (below). In the kitchen, the tin opens *The Tea*. Wren teaching two children to steep. "Leave it in till it's the colour of the leaves outside. Not a second after. A good cup doesn't wait for you."

## Chapter 5 — The Second Cup

*Some time later; the narrator came back anyway. Tea-steeping returns. The second departure.*

The narrator climbs the hill. The maple has lost a limb in a storm. Nobody is under it. Every interaction on the hill that used to start a conversation is now only the narrator's thoughts. The bench: they finally sit on it. The stone: there is a third set of initials, fresh, and they are the narrator's and Someone's. The narrator never carved them. (If the player said in Chapter 1 that they wanted to carve their initials, the narrator says "I brought a knife this year." If not: "I always meant to.")

**Sub-plot resolved.** Wren's house is dark. On the door is a card from her daughter: Wren died in the spring, in the city, and the house is to be sold. Inside, propped against the tin with the two names, a letter addressed *To whoever comes in autumn*:

> I've watched you on that hill every year from this window. You'd stand under the tree a long time, talking. I never could make out who to. I don't think that matters. Some people need somewhere to come back to, and some people need to be it. I was the second sort. I left the lights on so you'd always know the way down.

The narrator brews tea alone. Two cups are laid out. Only one needs to be right. The second cup sits untouched, and the scene ends on it.

Before leaving, the narrator turns every light in the house on.

**The station.** The narrator waits for the incoming train first, for no reason they can name. The doors open; nobody steps off. Then the departing train. This time the narrator looks out of the window at the valley, and the house is lit.

**The Map** (bedroom, Chapters 4 and 5). Age twelve, the night before the bus. Two children drawing the neighborhood on the back of a poster so that one of them can find the way back. "You draw the roads. I'll draw the tree." "Why do you get the tree?" "Because I'll be at it."

## Epilogue — Winter, years later

The prologue's kitchen, now recognisable: Wren's house. The narrator bought it. The boxes are theirs. They have come back to stay.

They unfold the children's map from the tea tin, and do not need it: left at the mailbox, past the gate, up. Then they put on a coat and climb the hill in the snow. The maple is bare. Under it is Pip, grown, in a coat that has been let down twice, who comes up most evenings to talk to the tree. Pip says the moon is half, that somebody has taken a bite, and the narrator hears who said it first. "Pulled over, then. By something very large, in a cloak." Pip is ready to defend that, and a moon battle begins, three hearts each. This time the narrator is the one who can bend the rules: a fourth move, "Make up a rule", skips the roll and always lands. There is no loss loop here; winning or losing makes no difference to the story.

How the narrator played decides the closing shade (`$epi_played_along`):

- **Played along** (made up a rule at least once, Someone's way): "There's a rule that says you can't lose to someone who's made up a rule." Pip laughs, and so does the narrator, for the first time on that hill in years. "Who taught you to cheat?" "Somebody. A long time ago. They gave me a great many things." The narrator crouches by the stone with its three sets of initials, passes on a little of what Someone gave, and they stay a long time, talking.
- **Played it straight:** "I'd forgotten how loud a hill gets when there's a moon to argue over." Pip asks the narrator to stay and sit. The narrator has grown up past it: "It's your tree. You'll want to talk to it without me listening." Somebody will come for Pip, not the narrator and not yet. The narrator goes back down the hill and does not look back.

Both end the same way: the narrator switches on the kitchen light, then the hall, then every window facing the hill, and leaves them on.

Card: **Leaving**.

## What each thing means

| Thing | First seen | What it becomes |
| --- | --- | --- |
| The lit house | Ch1, a view | Wren's way of keeping a place for the people who go; finally the narrator's home |
| The stone with initials | Ch1 | Wren and her husband; then, unexplained, the narrator and Someone |
| The photo | Ch1 bedroom | Taken by Wren; by Ch5 one child has faded out of it |
| The drawing | Ch1 bedroom | Three lit windows: you, me and her |
| The pressed leaf | Ch1, kept from leaf-catching | Wren's dictionary, Wren's hands |
| The skipping stone | Ch2 | A memory that disagrees with the present about who taught whom |
| The bus ticket | every bedroom | The first leaving, the one Someone didn't come to |
| The map | Ch3 and epilogue | Drawn so one of them could find the way back |
| The tea | Ch4 and Ch5 | Two good cups make a conversation; one cup is the end of one |
| The bench | Ch1, Ch5 | Someone never sat; in the end the narrator does |
| The train | Ch4 and Ch5 | Leaving someone; then leaving the waiting |

## Minigames as story

Each activity returns changed, so the player feels the change in their hands before the dialogue names it.

| Activity | First | Return | What the change says |
| --- | --- | --- | --- |
| Leaf-catching | Ch1, Someone calls out every leaf | Ch3, wind, fewer leaves, one line at the halfway mark | He is still there but no longer helping |
| Stone-skipping | Ch2, three throws, a demonstration, a remark on each | Ch4, three throws, fast water, no demonstration, a few words | "You know how." He is preparing the narrator to do it alone |
| Tea-steeping | Ch4, three cups together, his hoof in frame, the news told while one steeps | Ch5, alone, one cup made and a second laid out | The second cup is the person who isn't there |
| Moon battle | Ch3, Halloween, Someone bends the rules | Epilogue, Pip, and the narrator bends them | What Someone gave the narrator is passed on, or is left on the hill |

## Tone

Quiet, warm, a little funny, never cruel. Grief is in what is not said and in the empty space in the frame. No villain, no accident shown on screen, no twist that explains Someone. The last feeling should be that leaving and staying are both a kind of love, and that someone has to keep the lights on.
