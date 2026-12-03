# MVP verification

## The ground's textures — 2026-12-01

The owner found Hoshikawa's ground unpromising. Reviewed from the follow camera on the Mac (Metal, `tools/review_terrain.gd`, new): the grass was a painting of clover and blades laid 6 m wide, so each leaf stood 30 cm across, and tinted to a lime that outshone everything on it; every slope steep enough for rock wore the walls' cut masonry; the road was orange with pebbles the size of fists and an airbrushed edge; the footpaths were hard-edged strips laid over the grass; and far ground faded to one flat colour, because the atlas could not be sampled past mip 3. The ground now has five textures of its own (`assets/art/terrain/`, Codex), which `terrain.gdshader` lays over Hoshikawa, the Old Relay Road, Tunnel Mountain and the rest alike; the footpaths are painted on the terrain from `World.Paths`; loose boulders and river stones wear the rock.

- **Captures (Mac, Metal):** `review_terrain.gd` before and after at twelve places round Hoshikawa and Komorebi (the square, the street, a footpath, the lawn, the paddies, the riverbank, the west meadow, a hillside under a cliff, the relay road's junction, Komorebi's square, straight down and the valley from above), and after only in Tunnel Mountain's Court and on the station's forecourt. Compared side by side in `artifacts/terrain/compare-*.jpg`. The relay road's five further views were captured in the cloud (next).
- **Old Relay Road (cloud, software Vulkan under xvfb, 2026-12-02):** `review_terrain.gd`'s five relay views (the switchback, the high road, the forest valley, the quarry and the relay plaza) from main's scripts and shader and from this branch, side by side in `artifacts/terrain/compare-4-relay-road.jpg`. The first pass showed two faults in the new ground, both fixed in the shader. Turf hung down every cliff's top cell in teeth along the cells' diagonals and climbed its foot the same way (main's masonry had the same teeth): a vertex's normal is `Height()`'s own slope at that point, so a cliff's top and bottom vertices still point up; the rock now goes by a steep triangle's own normal as well. And sunlit rock matched the road's tan (sRGB 188,162,125 against 210,170,116 on the high road): its tone is cooler and darker, and on a sheer triangle it is projected mostly from that triangle's own side, which took the top-down streaks off the walls. Captured again after the change: the five relay views, Hoshikawa's hillside, riverbank, paddies, square and the valley from above, Tunnel Mountain's Court and the station's forecourt, with no shader error and nothing else changed. Software Vulkan shows shapes, placement and albedo; Metal is still the reference for shading.
- **Edges and two more textures (cloud, software Vulkan under xvfb, 2026-12-02):** the owner found the relay road better but its edges still weak, and suggested new art. Looked at close up, the faults were three: the steep-triangle rule above still cut the rock off along triangle edges, in facets across the lawn at a cliff's foot and brow; nothing lay between rock and lawn; and the road's edge was a noisy fade with nothing of its own beside it. `Ground()` now gives each vertex how much of a cliff it is and the most of one beside it (the terrain's UV, unused before) and whether higher ground stands within two cells (its colour's red), so the shader knows its distance from a cliff's face and whether it is at the foot or the brow: rock on the face, scree along the foot, a rim of bare soil along the brow, rough turf beyond, each edge wandering with noise instead of following the cells. The road's and footpaths' paint is cut sharper along a wandering line, with a verge of trodden tufts over soil beside it. The verge and the scree are two new textures from the OpenAI Images API, called from the cloud session (two takes each, reviewed whole and tiled 2×2, one kept of each, unedited: `assets/art/terrain/terrain-art-generation.md`). All nineteen `review_terrain.gd` views captured after the change with no shader error; the street, a footpath, the switchback and the high road side by side with the pushed version before it in `artifacts/terrain/compare-5-edges.jpg`. Starting the game headless took 13.2 s and 13.6 s on main and 13.7 s and 13.9 s on this branch in the cloud container: the per-vertex cliff measure costs under half a second.
- **After the edges change (cloud):** 117 unit tests pass, and the self-test passes headless in English, Japanese and Traditional Chinese, 1,082 checks each with no engine errors.
- **Unit tests:** 117 pass on the Mac after merging main, the new `TerrainTest.FootpathsArePaintedToTheirWidth` among them.
- **Self-test:** 1,049 checks pass headless on the Mac in English with no engine errors (before merging main). The pull request's CI then passed all three on the merged branch: 1,082 checks each in English, Japanese and Traditional Chinese, headless. The changes after that are to `terrain.gdshader` alone, which a headless run does not compile; the cloud captures above compiled and drew it.
- **E2E:** 4 of 4 pass in the pull request's CI.
- **Video memory:** the five textures import VRAM compressed (BPTC, high quality) with mipmaps, 2.1 MB each by their `.ctex` size, 10.5 MB together. The verge, the scree, the litter and the sand, 1024 px, add 1.4 MB each: 16.1 MB together.
- **Render cost:** the first rewrite took eight texture samples on open ground where the old shader took two (fourteen on rock, where it took five). It now reads a texture only where that texture shows, by branches round `textureGrad`: two samples on open lawn, four in a dry drift, two to four on the road, six on whole rock (the 8% of ground it lets through is a flat tone there), and up to fifteen only where turf, earth, rock and a waterline all meet. (The verge and the scree later added two samples each where they show, so up to nineteen where everything meets; the draw counts below were measured before them, and they change no mesh or draw.) `render_cost.gd`'s nine outdoor viewpoints under software Vulkan in the cloud (a copy cut to 40 frames to settle, then two; draw and primitive counts only), main → this branch: the village's three 790 → 793, 761 → 757 and 884 → 888 draws (the footpath strips gone, the loose stones' own material added) with 0.2–0.5% fewer primitives; the Court 486 → 467 and the Signal yard 354 → 341, which had Cedar Pass's and Komorebi's strips in their frustum; the Row, the Mast and the station's two unchanged, draw for draw and primitive for primitive.
- **Richer landscapes (cloud, software Vulkan under xvfb, 2026-12-02):** the owner found it a lot better but the landscape still primitive, and asked to see a few landscapes enriched. Looked at close up: lawn ran up to every trunk, the wildflowers were 22 cm pastel spheres, cliff walls were one smooth texture meeting the floor at a bare line, the mountains above the trails and every far hill were bare lawn, and turf ran into the sea. Now the ground under the trees is needles and leaf litter (`litter.png`, laid by a cover map `World.Cover()` paints from every crown), the beach is sand (`sand.png`) with dune grass, the rock runs in level beds with moss where it leans back, and `scripts/Flora.cs` plants ferns, long grass and shrubs along the cliffs' feet and brows, ferns under the cedars, flowers in clusters where the spheres stood and in drifts, woods on the mountains nobody walks and far trees of a few faces beyond. Eight views before and after in `artifacts/terrain/` (`more/`, `after3/` against `rich8/`), side by side in the project files' `terrain/enrich-8-relay-pass.jpg` and `enrich-9-mountain-coast.jpg`. Six rounds of captures were looked at and corrected on the way: a relief bump on the turf speckled it and was dropped (the rock, scree and road keep a slight one); moss first followed the vertex normal and washed whole cliffs yellow-green, and now follows the face; the litter was rust red in the sun; far trees close to the 1 m ground read as toys, so the trees' own models stand out to 40 m beyond it; and a dry-ground test (`Shore()` over .4) kept every plant out of the play area, where dry ground reads .35. `review_terrain.gd`'s hillside view moved 5 m, a tree now standing where its camera was.
- **Richer landscapes, tests and cost (cloud):** the unit tests pass (117) and the self-test passes headless in `en`, `ja` and `zh_TW` (1,082 checks each). Primitives and draw calls in one frame, main against this branch, from a twelve-frame sample at six places under software Vulkan (the counts do not depend on the renderer): the square 3.00 M to 3.18 M (765 to 822 draws), the south lawn 3.26 M to 3.41 M (886 to 945), Cedar Pass 1.84 M to 2.08 M (473 to 539), Tunnel Mountain's way in 1.72 M to 2.01 M (488 to 566), the Row 1.66 M to 1.92 M (335 to 446), the Mast .91 M to 1.29 M (229 to 347). Building the plants adds about 2.5 s to a headless start in the cloud container (14.0 s on main).
- **Forest, crags, ferns and dune grass (cloud, software Vulkan under xvfb, 2026-12-03):** the owner found the far hills weird, a tree here and there on lawn outside the playable map, and asked for forest or no trees; she also agreed the three things left over from the last pass should be addressed (the cliffs' outline, the stiff ferns, the oversized dune grass). `World.Forest()` now says where nobody walks, the ground there is painted as the woods' floor and a tree stands to every 4 m (1,446 of the trees' own models near the trails, 7,337 of a few faces behind them and on the far hills). A cliff's cells are split along it (`World.Turned()`), which took the teeth off the brows over the sawmill and the forest valley; 2,205 crags stand half sunk in the cliff faces nobody climbs; the ferns are a painted frond (`frond.png`, two takes looked at); the dune grass is finer, taller and denser. Five views before and after in `artifacts/terrain/` (`rich8/` against `final9/` and `final10/`), side by side in the project files' `terrain/forest-crags-10.jpg`. Corrected on the way, each from a capture or a test: low-poly crowns right over a cliff's brow read as toys, so the trees' own models reach 34 m from a floor; the denser woods put every trail under them in shade, so they cast no shadow; a crag's face turned from the sun read as a hole, so its normals are half the ball's; and turning the diagonals of every steep cell raised a floor's brow through the Bell stair's head (the self-test's walk back up it stopped 50 cm short) and moved the station's bank under its gravel, so cells turn only on cliffs nobody stands on.
- **Forest and crags, tests and cost (cloud):** the unit tests pass (117) and the self-test passes headless in `en`, `ja` and `zh_TW` (1,082 checks each). Primitives and draw calls in one frame against the pass before (same six places, same sample): the square 3.18 M both (822 to 858 draws), the south lawn 3.41 M both (945 to 981), Cedar Pass 2.08 M to 2.14 M (539 to 565), Tunnel Mountain's way in 2.01 M to 2.07 M (566 to 584), the Row 1.92 M to 2.18 M (446 to 516), the Mast 1.29 M both (347 to 382); the woods no longer being drawn into the shadow maps pays for most of the added trees.
- **The capes as rock (cloud, software Vulkan under xvfb, 2026-12-03):** the owner pinned the headland by the beach in the last sheet: still room for improvement. Looked at from five places (new `cape`, `cape-north`, `south-shore`, `south-cape` and `coast-air` views in `tools/review_terrain.gd`): each cape was a rounded mound, low and gentle where it met the land, so turf, soil and sand smeared up its sides with a shrub and a tuft of long grass hanging on the slope, and the crags sat on it like dice. Now `World.Cape()` stands the mountain's cliff up within 2 m of the edge on a cape, `Strata()` cuts clefts down its sides and beds it in ledges and risers, the shader lays bare, lighter rock on it from a gentle slope up, shaded in facets with a dark tide line, nothing grows on its sides, the cliff crags stay off it, and rocks stand awash round it with two stacks off its tip, each with a collider. Before and after in `artifacts/terrain/` (`final9/` and `cape0/` against `cape6/`), side by side in the project files' `terrain/capes-11.jpg`. Corrected on the way, each from a capture: cutting the capes' sides steeper stretched each cell into a facet 8 m tall and put the beach in a dark wall's shade; a ramp to the cape's spine 7 m wide left no flat top, so the clefts cut it into pyramids; the rocks awash stood in a row like bollards until they were fewer and varied more. The unit tests pass (117) and the self-test passes headless in `en`, `ja` and `zh_TW` (1,082 checks each). Not measured: the frame cost, which a few dozen more crags and one branch in the shader should not move.
- **The capes, second try (cloud, 2026-12-03):** the owner asked whether the bedded capes really looked natural. They did not: each steep face was a few flat planes like a low-poly model, the clefts and terraces came out as spikes and wedges, the stacks were obelisks, and bare grey rock stood straight out of the sand. The facet shading, the terraces and the stacks are gone. A cape is now a low flat-topped headland (`Rugged()` cuts the cliff off at `Headland` times the cape's radius, rounds its shoulder and runs only smooth gullies and rolls over it), in the cliffs' own smoothly shaded rock with turf on top, and the rocks round it are the Tripo boulder's shape in the ground's material, resting on the bed at its foot and trailing off its tip. Looked at from the same six places after each of five changes (`artifacts/terrain/cape7/` to `cape11/`), side by side with the mound and the bedded try in the project files' `terrain/capes-12.jpg`. Corrected on the way: a reef boulder placed on the cape's own tip overhung it like a mushroom, so the reef starts where the bed is under water; a cape rising slowly from the land came to a horn, and a tall one on a small footprint to a tower, so a small cape is a low one. The unit tests pass (117) and the self-test passes headless in `en`, `ja` and `zh_TW` (1,082 checks each).
- **Not done:** the self-test under Metal, and the frame rate and a look at the relay road's rock, the verges, the scree, the forest floor, the plants, the woods and the crags under Metal: software Vulkan cannot say what the shader or the added trees cost a GPU. The crags have no colliders, so the follow camera can pass through one. The cliff between two floors keeps its fixed diagonals, so a brow there can still show teeth. The station's outside has none of the new plants or woods yet, and the woods stop at its west edge. A cape's landward corner still comes to an edge where three slopes meet, its side turned from the sun is dark from the beach beside it, and nobody has tried walking up one.

## Hoshikawa Station, inside part 2: leg 2 and the platform route — 2026-11-30

Linear HPA-1254: 2F's east half (the grand stair, the Lobby and its Starwell, the dormitory and canteen corridor, the south balcony, the catwalk and its departure board, the north corridor and the footbridge), platform 1 under the train shed with the old local train on track 1, S6 (the platform 1 shutter) and the staff crossing to platform 2 and its Starwell, and the platform route: off platform 2's west end onto the track bed, past the trolley and S5, up platform 1's west ramp, round the west wing and the hotel into the department store, whose three shelves tip across its aisles, to S7, and the east branch through the derailed car's one-way drop back to the footbridge stair. It ends at the underpass stair's bars (TO BE CONTINUED), where the objective points. Built in the cloud container (Godot 4.6.2 mono, headless and software Vulkan) on main after HPA-1253; still placeholder boxes, as leg 1.

- **Unit tests:** 116 pass (cloud). `StationTest` floods the 20 cm grid on all three floors and outside: every leg-2 and platform-route place is reached from the parcels door with every shortcut shut; nothing past the old line's gate, the underpass stair or the doors shut from the near side is reached; leg 2 and the platform route each walk within a tenth of the plan's 369 m (the west branch, whose small rooms let the shortest walk cut the plan's corners, is measured along the plan's waypoints and its shortest walk is held above four fifths of it); the walks back after a defeat (the Lobby's Starwell to S6, Platform 2's to S7 and to the derailed car's east door, the Forecourt's to the store once S7 is open) within a tenth of the plan's; S6 saves more than 140 m and S7 more than 400 m and each is worked from the side the walk from the Machine room reaches last; the track bed is entered only off platform 2's west end or platform 1's west ramp and left only up the ramp, with her jump's apex (1.24 m) under the 1.3 m climb and that under the bed's 1.6 m depth; no fence, canopy, car roof, cabin or stair parapet outside lies within a running jump's reach and under her apex; every reachable cell leads back to a Starwell or a door out; every robot (63), pickup, load, shelf, sign and Starwell stands on a clear cell of its floor; the new words are in both ui tables.
- **Self-test:** 1,082 checks pass headless (cloud, `--fixed-fps 60`) in English, Japanese and Traditional Chinese, with no engine errors. After leg 1 the walk continues with Mio's own physics: S7 refused from the entrance hall; up the grand stair to the Lobby's Starwell, resting there and a defeat bringing her back to it on 2F; S6 refused from the Lobby's staff stair; round 2F's east half by the dormitory, the canteen, the balcony and the catwalk, taking the departure board's cell; the footbridge's collapse turning her back; down the footbridge stair to platform 1, the fallen canopy blocking the platform east; through old car 5 and S6 opened from the platform side; over the staff crossing to Platform 2's Starwell, resting there and a defeat bringing her back to it; TO BE CONTINUED at the underpass stair's bars, which stop her; off platform 2's west end to the track bed, unable to climb back; west along it past the trolley, S5 shut across the old line; up platform 1's west ramp; round the west wing and the hotel into the department store, the north aisle's shelf tipping across it and striking her once like a patrol, the other two tipping as she passes; S7 opened from the store to the entrance hall; through the derailed car, down at its west door and out of its east door too high to climb back; up the footbridge stair to 2F; and a rest at the Machine room standing the shelves up again.
- **Found in review:** the PR's reviews found three faults, fixed here. The grand stair is open before the main doors are, so had Mio reached Platform 2's Starwell first, the underpass stair's bars showed TO BE CONTINUED, once only, while the objective still asked for the main doors; the bars now wait for the objective to reach them (the self-test walks up to them with the doors' shortcut unrecorded, then records it: this check failed before the fix). The objective waited on the Lobby's Starwell before Platform 2's, so had Mio passed the Lobby's by without standing at it, it went on pointing back to the grand stair after TO BE CONTINUED (Platform 2's now counts first; the self-test checks it). And the trolley on the track bed, every face of its model a collider, has a top she can jump on to from the ramp's top, from which a running jump cleared the old line fence into the dead end past S5 (the fence now stands 3.4 m over the bed, its top 1.4 m over the trolley's, out of her jump; `NothingOutsideIsJumpedOnto` jumps from the trolley's top too, its block's height now its model's).
- **Render cost:** `render_cost.gd`'s viewpoints under software Vulkan in the cloud (a copy cut to 60 frames to settle, then two; draw and primitive counts only), main → this branch: the nine valley, Tunnel Mountain and station-outside viewpoints and both portal samples unchanged, draw for draw and primitive for primitive (792, 763, 886, 487, 335, 352, 228, 281 and 418 draws), since the inside is hidden there. Inside, the concourse 100 → 155 draws (0.14 → 0.21 M primitives), with 2F's east half, the grand stair and the catwalk now over its well, and the mall's south alley on B1 70 → 96 (0.11 → 0.15 M), the floors and roof above it now in its view. The two new viewpoints: the catwalk on 2F 173 draws, 0.21 M; platform 1 under the train shed 120 draws, 0.15 M. All four stay well under the valley's 763–886.
- **Not yet:** a Metal run on the Mac (looks, feel, frame rate, render cost), a play-through by hand, and the fights along the new route by hand; art and sound (HPA-1256 to HPA-1258).

## Hoshikawa Station, inside part 1: leg 1 — 2026-11-27

Linear HPA-1253: the station's inside as a scene of its own (B1 and 1F, placeholder boxes), the systems that must know which floor Mio is on, and leg 1 from the parcels door round B1 and the underground mall to the main doors. Built in the cloud container (Godot 4.6.2 mono, headless and software Vulkan), in parallel with HPA-1252's Outside map, then rebased onto it once it merged (2026-11-29): the parcels door's key door on the Outside map leads in, both doors out land on its ground, and the Forecourt's Starwell is the one before the Machine room's.

- **Unit tests:** 110 pass (cloud) on the rebased branch, HPA-1252's among them, its checkpoint case now expecting the Machine room as the sixth Starwell. `StationTest` floods the 20 cm grid the builder lays its walls and floors from, a cell clear of the walls on each side, up and down both stairs: every leg-1 place is reached from the parcels door with every shortcut shut, and leg 1's shortest walk to the main doors is 519 m (the plan's 631 m route looks into every room); nothing past the grand stair, S3, S7 or S12 is reached with S10, S8 and S2 all open; each of the three is more than 150, 250 and 45 m round with it shut, a few steps open, and its working side is the side the walk from the Machine room reaches last; every reachable cell walks back to the Machine room's Starwell with any number of them open; every robot, pickup, load, sign, door side and exit stands on a clear cell; the counts (37 robots, 23 on B1, 6 patrols, 21 scouts with 10 asleep, 10 drones, 3 pouches, 5 cells) and the signs' and doors' words in both ui tables.
- **Self-test:** 1,049 checks pass headless (cloud, `--fixed-fps 60`) in English, Japanese and Traditional Chinese, with no engine errors. HPA-1252's tunnel-portal check after the parcels door now compares the camera's pitch with the aim Mio had just before the crossing, since a station door, like her room's, puts the follow camera back to its default pitch. The inside's checks run in the combined progression, walked with Mio's own physics: HPA-1252's walk to the parcels door, where the key's E now unlocks it and takes her in at the parcels room (and straight back out to the bay, clear of the door) before S1, the arcade's pouch, the defeats and the Forecourt's rest; then, with the Forecourt her checkpoint and four pouches held, E at the unlocked door bringing her in from black, the valley hidden, under the relay road's music; the six signboards; the parcels counter refused from the parcels room; out through the parcels door to the bay and back; a defeat inside before resting there brings her out to the Forecourt's Starwell, the valley shown; down the freight stair to B1; the luggage cart rolling down the baggage tunnel on B1's floor and striking her; the Machine room's Starwell lit on B1's floor, resting there; lock-on there passing over the robots on the concourse overhead; neither the Starwell nor the trolley answering her on 1F above them; a drone hovering over B1's floor in the pump room and over 1F's on the concourse, each dropping onto its own floor when shut down; the pump room's way to the lift hall, taking its pouch (the fifth, eight remedies); the steel plate refused from the Machine room's side; round the mall by the east alley's pouch (the sixth) with the trolley rolling on B1's floor; the plate pushed down from the west and walked over; up through the archive and the arcade stair to the waiting room; the parcels counter opened from the concourse; the kissaten's pouch (the seventh, ten remedies, all ten drawn inside the vitals panel with the H cap); the fire shutter refused from the south hall; round the south wing to the main doors, opened from inside with the fire shutter, the objective turning to the grand stair; TO BE CONTINUED at its bars, which stop her; a defeat bringing her back to the Machine room inside with all three doors still open; out through the main doors onto the Forecourt, the objective outside marking them and their bar outside gone (back after a restart), and back in by them; a defeat on the Forecourt bringing her back in to the Machine room; and out again for the old line.
- **Found while building it:** `Piece()` read its model's global transform before the station was in the tree, so its collider came out unscaled; it now composes the local transforms. The steel plate fell to lie 20 cm proud of the floor, a step a capsule may not climb; its hinge is sunk so it lies flush. The new Japanese words needed 板 and 室, which the bundled fonts lacked (`tools/build_fonts.py` re-run).
- **Render cost (before the rebase):** `render_cost.gd`'s viewpoints under software Vulkan in the cloud (a copy cut to 60 frames to settle, then three; draw and primitive counts only), main → this branch: all seven valley and Tunnel Mountain viewpoints unchanged, draw for draw and primitive for primitive (790, 761, 884, 486, 335, 354 and 226 draws), since the station is hidden there. The two new viewpoints inside: the concourse 100 draws, 0.14 M primitives; the mall's south alley 72 draws, 0.11 M.
- **Scripted play-through (cloud, 2026-11-28):** a throwaway bot (not committed) drove Mio by injected input over the station's own cells from the parcels door to the grand stair under software Vulkan, recorded with `--write-movie`: about five minutes of play, 31 robots fought by deflecting and getting round to their backs, the three shortcuts each refused and then opened from their far side, all three pouches and three of the five cells taken (the other two lie off its way, as the bot detours only for what is near it), no stuck spot, fall or engine error. Watching it found three faults, fixed here: a dormant scout lay 1.5 m from the parcels door's landing and woke as Mio came in (it lies 5 m in now, its back to the door, and a unit check keeps every sleeper beyond `Enemy.WakeReach` of a landing); the B2 seals and the main doors' glass glared as flat white slabs, the pump room's like a hole in the wall (their glow is dimmed); and the objective's distance ran straight through a floor, "5 m" in the mall under the main doors (inside, it shows only on Mio's floor). The review bots on the PR found two more: nothing in play took Mio in from the tunnel's mouth, as the self-test and the bot both called `EnterStation()` directly (E at the tunnel's mouth entered until HPA-1252's parcels door replaced it), and lock-on picked a robot on the floor above through the ceiling (it passes over any robot on another floor inside). The bot's timing is perfect, so it was never struck: this says nothing of how hard the fights are by hand.
- **Not yet:** a Metal run on the Mac (looks, feel, frame rate) and a play-through by hand; art and sound (HPA-1256 to HPA-1258).
## Hoshikawa Station's outside — 2026-11-28

HPA-1252 extends the prologue east of Tunnel Mountain to Hoshikawa Station's parcels door. The station's outside is built in `scripts/StationOutside.cs`: the station tunnel's east portal and hillside shelf, the lineman's path and its oil drums, the forecourt and clock tower, the arcade and depot, the garage's through way, the service road and S1, the outer fence's southeast gap, the freight yard's four sidings, hump, parked wagons, warehouses and loading bank, the gantry's ramp and bridge with its one-way drop, the old signal room's parcels key, the parcels bay and its key door, S5, the platforms and the city line. The Forecourt is the fifth Starwell; the station has 17 robots, two rolling loads and three supply pickups (the arcade pouch, the garage's cell and the gantry's); the region falls back to the relay track; both tunnel directions are blackout doors, and the mountain-to-station arrival alone has the 10.65 m camera lift. The layout, its distances and the corrections below are recorded in `docs/hpa-1252-station-outside-plan.md`.

### Station polish follow-up — in progress

- The yard's old flat gravel plane sat at 6.03 m while the dock terrain reaches 6.23 m and Warehouse 2's bank 7.35 m. Its replacement follows the terrain's 1 m triangles 3 cm above the rendered ground, with no collider. The focused in-engine check passed, and software-Vulkan captures show the former grass patches covered. A subsequent numerical check and `dock-overlap-before.png` found the old dock paving intersects the new gravel. The candidate replaces that plane with non-colliding, terrain-following dock paving 6 cm above ground; the new assertion failed on the old plane and passed on the replacement in an early-return focused run.
- At the raised portal view, the gameplay camera's 260 m far plane cut off the distant ridge. The reveal alone now extends it to 360 m and eases back with the existing fade; normal play remains at 260 m. A focused check saw the real ridge in the reveal frustum, and direct-interaction probes confirmed 260 m after both an early return and the completed fade.
- The rolling wagon has two light-steel hangers on each independently turning axle. In a 409-frame fixed-step engine probe of an earlier candidate their tops stayed under the chassis through the bend; a re-arm restored the wagon. The final adjustment removes overlapping coplanar faces at each axle box: its focused check failed before the adjustment and passed afterward. A revised close-up is saved for review; it is not independent visual acceptance.
- **Final-source unit and self-test:** in an isolated copy, `just unit` passed 100/100, including the preserved local `ProbeTest.cs` (the 99 tracked cases plus that untracked diagnostic). A separate `dotnet build` and the headless, fixed-60 Hz `--self-test` commands passed in English, Japanese and Traditional Chinese, **994 checks each**, with no engine error lines. All 44 game/test/project source files matched the primary before and after; asset imports were the copied Linux variants. These were the individual commands, not the complete `just self-test` recipe. The logs and source hash list are in the ignored `artifacts/hpa1252-polish-20261128-1845/`.
- **E2E:** both an earlier candidate and a final-source retry failed all four cases at the unchanged 90-second child startup timeout, before any test could connect. A separate final-source probe measured 157.8 seconds to initialize the game scene on the loaded host; the E2E server starts only after that initialization. A diagnostic retry passed **4/4** after raising only the isolated test copy's launch timeout from 90 to 480 seconds. The other 43 game/test/project files, the assertions and the add-on source were unchanged; the tracked test remains at 90 seconds. This diagnostic is not an unmodified-suite pass. Logs and source hashes are in the ignored evidence directory; the older E2E passes below predate this follow-up.
- Local-only before/after captures are under `artifacts/hpa1252-polish-20261128-1845/` (ignored, not committed). They use software Vulkan and fixed review cameras, not Metal or a human visual sign-off.
- The dock overlap's additional before/after pair uses the same 1280×800 camera `(562.2,8.5,−146)` in software Vulkan. The before PNG was saved after the server restarted and interrupted its shell, so its completion log was lost; the after run printed `DOCK_CAPTURE phase=after`. The pair is diagnostic evidence, not independent visual acceptance.
- Live attempts on this Linux ARM64 machine used X11-generated keys, not physical input, after setting the quest stage and placing Mio at the mountain-side portal. With the project's Mobile/Vulkan renderer, the baseline used production gameplay from `8d7d87d` before this polish (`096dc05` differs only in a self-test diagnostic string): E entered the station, the first monitored frame stalled for 74.6 s and six more frames took 15.6 s. A separate 480×300 OpenGL-compatibility attempt before the final dock adjustment sent E/W/D/J and moved Mio about 1.4 m in 60 frames over 90.9 s, but that non-target renderer also reported 70 shader-instance-limit errors; its exact intermediate source snapshot was not retained. Both used the Dummy audio driver. Neither run is an uninterrupted playthrough, a combat or camera-comfort assessment, or a performance result for the reference Mac.
- Still unverified: Metal shading and render cost, physical keyboard/mouse input, real-time camera comfort, a complete hands-on station route, continuous swept wagon clearance, the named skyline/eye-level views, and the pre-existing Great-stair underside pocket.

### Working Station tunnel mouths — 2026-11-29

- The two functional tunnel mouths no longer use the rubble-filled `tunnel_portal` collapse model. Each is a plain stone doorway at the same 3.93 m portal setback, with a dark solid back: the west mouth is built from `Maze.cs`, the east mouth from `StationOutside.cs`, and the four unrelated collapsed portals still use the rubble-filled asset. The interaction rows, blackout teleport, terrain and the no-walkable-tunnel rule are unchanged.
- `IntegrationCheck` now rejects the old state by requiring exactly four rubble-filled portal meshes and checking both working mouths for a centered dark opening at least 3.3 m wide and 4 m high, its solid collision back, and stone side posts and lintel. In the local English run this new assertion passed at the opening static check.
- `tools/review_map.gd` has two eye-level captures: `station-tunnel-west-eye` `(132.4,18.2,-176) → (137.1,18.0,-176)` and `station-tunnel-east-eye` `(381.8,21.7,-149.5) → (377,21.4,-149.5)`, both 60°/900 m. In `hoshikawa-vulkan-probe:local` they ran on Vulkan 1.4.318 Forward Mobile/llvmpipe and ended `MAP_REVIEW_OK`; the uncropped 1280×800 PNGs are in the ignored `artifacts/hpa1252-portal-review-20261129/`. Agent inspection of both images sees stone-framed dark openings at rail level. This is fixed-camera software rendering, not Metal or independent human visual acceptance.
- Local evidence: `dotnet build` passed with the three pre-existing warnings; `dotnet test tests/unit/Hoshikawa.UnitTests.csproj --no-restore` passed **100/100**. The first English fixed-60 Hz self-test is **not** a local full pass on this ARM64 host: with no capture process running it reached the station and failed the parcels-bay stance assertion at `(558.8,6.5009437,-131.92603)` because `IsOnFloor` was false. The first follow-up CI run showed the same later failure after passing the new tunnel-mouth assertion.
- That positive probe used x 558.8, the outer face of the parcels wall plinth that `ac15e0f` made solid, so the capsule was being placed on a knife edge rather than in the walking lane. The in-bay stance is now x 559.2, the same lane as the preceding approach walk: a focused engine probe leaves Mio grounded at `(559.2,6.129045,-131.7)`, inside the bay and 2.08 m from the door centre. This is a self-test stance correction only; no parcels geometry or gameplay changed. The probe and both earlier self-test logs are in the same ignored evidence directory.

### Cloud play-through and the forecourt's east corner — 2026-11-28

- A scripted play-through in a cloud container (Linux, software Vulkan under xvfb, engine-injected input from a bot, not a keyboard or mouse) walked the whole outside from Tunnel Mountain's Signal yard: the tunnel both ways, the lineman's path and its drums, the Forecourt rest, S1 refused from the road and opened from the yard, the arcade pouch to seven remedies, both cells, the key, a defeat and Retry at the Forecourt, and the parcels door's TO BE CONTINUED. Its recording and screenshots are outside the repository; they judge route and placement, not shading, performance or feel.
- It found one stuck spot: running from the Forecourt Starwell straight toward the key's marker, Mio climbed a 3–5 m grassy ridge left between the forecourt, the service road and the south wing (x 535…556, z −78…−84), wedged at (550.9, −83.7) where pressing toward the marker and jumping moved her 0 m, and the camera pushed into her back. No floor covered that strip, so `Carve()` stood it up as a ridge.
- Fix: the `South wing walk` trail, level 6 m, half width 4, from (524, −80) to (558, −80), lays the wing's foot level from the mall stair to the service road, the first leg of v9's drawn S1 way. `StationOutsideTest.TheForecourtsEastCornerIsLevelToTheServiceRoad` requires every unblocked metre of x 528…557, z −83…−77 to be floor at 6 m: without the trail it reports 88 raised metres, with it none.
- After the fix: `dotnet test tests/unit/Hoshikawa.UnitTests.csproj` 100/100 (the 99 tracked cases and the new one); the headless fixed-60 Hz self-test **994 checks and SELF_TEST_PASS** in English, Japanese and Traditional Chinese, with no engine error lines. The bot's run from the Starwell toward the marker now stays on the 6 m floor and ends at the S1 gate's road side, the designed dead end, and the walk along the wing's foot to S1 takes 15.0 s on level ground.

### Verification environment and source identity

- Pinned Godot 4.6.2 Mono (`4.6.2.stable.mono.official.71f334935`, ARM64 binary SHA-256 `e4b347c7dd54e5cd76507d3b323f51ab596939bf3d587fb21982b15212da87e0`) and .NET SDK 8.0.428 from `.superpowers/sdd/hpa-1252-station-outside-plan/`, on Linux ARM64 (no Metal).
- All runs used a **newly created file copy** of the committed tree, not the primary checkout and not a git worktree: `git init` + a read-only `objects/info/alternates` to the primary, `git read-tree` of the commit, then a copied `.godot` import cache and the host's generated Linux `.import` sidecars (the committed sidecars name macOS S3TC remaps). The godot-e2e 0.1.2 add-on was copied from the primary checkout; no hard links to writable files were used. No import, build, test or `just e2e` ran in the primary checkout.
- Tree tested for the **original Task 6 evidence**: `d2beb648b26acba39e4bcf6874ceff75f2d98aa5` (the station at `6e459f9`; the first task's only source change was the translation-row/test reconciliation in `d2beb64`). The fix-round section below reran the suites at `106ec60`; that commit changes the unit test, the self-test harness and docs, and no production gameplay file. The copy's status was the expected 217 generated `.import` edits plus one generated untracked `.import` for `docs/station-art-contact-sheet.png` (created by the import, in the copy only); the index was empty and the tracked diff SHA-256 was `1ea050e7215db3fe69534d2616d3cf06b81375cb3358114cddb1f2850dca3bef`.
- The primary checkout's protection evidence: its 219 pre-existing modified/untracked paths, `addons/gdunit_e2e/` (69 files) and `test_output/.gdignore` — **289 path/hash pairs** — are identical before and after. `primary-before.manifest` has 293 rows because the four Markdown files were already being edited; `comm -3` against the final 289-row manifest shows only those four docs, and the final manifest hashes to `ff88230d610961b33e88af28ce5074c380b9f7cff5cc1652d87e7d3427811f3a`; `sha256sum -c .superpowers/…/task-6-logs/primary-final.manifest --quiet` succeeded in the primary checkout, and `git status --porcelain | sha256sum` is the unchanged `04c1a130ab7907ca4716775c9c34cf5ba6a658d8dd82720da02687a0be12a2b1` (219 entries) with an empty index. The raw before/after manifests are not byte-identical and are not claimed to be. Nothing was staged, deleted or cleaned. The untracked `tests/unit/ProbeTest.cs` was copied into an isolated tree for one diagnostic run only (below) and is not part of the committed suite.

### `just unit`

`GODOT_MONO=… DOTNET_ROOT=… just unit` in the copy (commit `d2beb64`):

```
Passed!  - Failed:     0, Passed:    97, Skipped:     0, Total:    97, Duration: 1 m 2 s
```

The 97 include `StationOutsideTest` (22 cases: the seam, region precedence, both portals, the camera lift, checkpoints, the southeast fence gap as the sole yard entrance while S1 is shut, the yard's closed boundaries, every floor's return to the Forecourt, the tunnel/ridge separation, the itinerary and each shortest walk, the warehouse bank and sleeper, the drawn wagons and sidings, the perimeter against a jump, S2/mall/B2 shut, no trail steps, the service road, the crane's flood limit, 17 robots, both traps and the pickups), `WildsTest`, `MazeTest`, `LocalizationTest`, `ItemsTest` and the rest of the existing suite. The unit model uses `World.StationObstacles` (the same footprint table as the colliders) as its blocked predicate.

A separate diagnostic run with the preserved untracked `tests/unit/ProbeTest.cs` copied in: `Passed! - Failed: 0, Passed: 98, Skipped: 0`. The 98th case is that file's probe only; it is not committed, and 97 is the committed-source count.

### `just self-test` — three languages

`just self-test` in the copy (build, headless editor import, then the three fixed-60 Hz runs, sequentially, under one isolated `XDG_DATA_HOME`). The whole recipe took **850.60 s** wall; the three engine runs printed `SELF_TEST_PASS` and exit 0, with 967 checks each and 2,901 `CHECK` lines in the log:

| Run | Result | Checks |
| --- | --- | --- |
| English (`--self-test`) | `SELF_TEST_PASS`, exit 0 | 967 |
| Japanese (`--self-test --lang=ja`) | `SELF_TEST_PASS`, exit 0 | 967 |
| Traditional Chinese (`--self-test --lang=zh_TW`) | `SELF_TEST_PASS`, exit 0 | 967 |

The station part of the single sequential `IntegrationCheck` flow runs with the real controller, mapped E presses and physics: the rockfall still bars the road before it is cleared; both tunnel directions, the landing's region/toast/facing and the arrival camera lift; the objective and marker moving from "Find the parcels key" to "Reach the parcels door" and back to "Take the station road east" on return; the lineman's drums; the garage, its cell and the minimap's no-river draw; the arcade's two sleepers, a backstab and a stardust reward; the arcade pouch's true seven-remedy reach and the Vitals draw's seven filled icons and H cap inside the panel; the old signal room key; keyless parcels-door refusal and the key's unlock with S1 still shut; the unlocked door's absent prompt and its non-restarting toast; S1's wrong-side refusal and far-side opening; the crane ramp, elevated cell, parapets, the one-way north drop and failed reverse climb; the oil drums and wagon (first motion one roll step, wheels aboard the finite rail heads through the bend, 50 damage at the foot, 0 on the ramp, full re-arm); both defeat/Retry checkpoints and the Forecourt rest's re-arm; every held item and spent slot across both tunnel crossings; objectives after return; `Restart` restoring S1, the wagon, the ladder, the pickups and initial items; the original old-line/viaduct checks; glyphs, fixed-width boxes, line breaking, the language buttons and `Localization.Missing` empty in each language.

### `just e2e`

`GODOT_MONO=… just e2e` in the same copy (the pinned add-on copied in, so no download):

```
Passed!  - Failed:     0, Passed:     4, Skipped:     0, Total:     4, Duration: 3 m 3 s
```

The recipe's wall time was 302.95 s including its build and import.

These are the existing four godot-e2e cases (title, opening/Mio's room, pause, steering and Renji's briefing), unchanged as regression coverage; the station's own gameplay test is the sequential self-test, not a duplicate e2e case.

### Direction-sensitive text

No story, dialogue or voice file changed. `Prologue.Homecoming.12` is **unvoiced narration** (blank speaker, not in `Prologue.Cast`, no mp3): "The link goes quiet. Far beyond the viaduct, the city keeps shining." The city moved to bearing 55.3° NE from the viaduct's broken end (from about 97° E); the prose names no direction and the city still lies far beyond the viaduct, with 0.96 m of terrain clearance to its top. `Prologue.Opening.0` is narration with no direction word; only its shot targets and the scene camera's far 500 changed. `Prologue.Intro.12/14` are Mio's **voiced** lines — "one line out of the city … runs straight through this valley" and "city freight runs straight through on platform two" — and the city line still runs east–west through the station, so they are unaffected and their takes stand. No station line is voiced; its text is toasts and prompts.

### Rendered captures (factual only; not compared or approved here)

All captures are uncropped viewport reads under software Vulkan (`llvmpipe`, Forward Mobile) inside the `hoshikawa-vulkan-probe:local` container, no Metal. They are supplementary shape/placement evidence, not hardware shading, frame-rate or comfort results, and the implementer did not compare them with either mockup.

`tools/review_map.gd` ran at `--resolution 800x600` (PNGs 800×500, the project's 16:10 canvas) and wrote 14 station and city views to `artifacts/task6-map/`; both aerials used its existing fog-free `aerial` rule and a north-up `(0,0,−1)` up vector, and printed their ground-plane extent at the 6 m plane. `--resolution 640x400` (PNGs 640×400) wrote the five pre-existing valley/Cedar views to `artifacts/task6-map-old/`, as Task 3 did (its log printed `MAP_REVIEW_OK` after all five). The station/city run also ended `MAP_REVIEW_OK`. The camera parameters are in the table.

| PNG | Eye → target | FOV / far |
| --- | --- | --- |
| `aerial-station` | (504,176,−110) → (504,6,−110), north-up | 60° / 900; **314.1 × 196.3 m**, 2.54 px/m |
| `aerial-station-world` | (330,364,−155) → (330,6,−155), north-up | 60° / 900; **661.4 × 413.4 m**, 1.20 px/m |
| `station-portal` | (374,32,−149.5) → (434,32,−149.5) | 59° / 260 |
| `station-city-bearing` | (381.5,22.5,−149.5) → (270,55,−332) | 60° / 900 |
| `station-forecourt` | (508,8.5,−52) → (496,9,−84) | 60° / 900 |
| `station-yard` (west-southwest to the gantry) | (618,8.5,−132) → (592,10,−139) | 60° / 900 |
| `station-warehouse-stair` | (611,8.5,−131) → (611,8,−122) | 60° / 900 |
| `station-parcels-bay` | (559,8.5,−112) → (558,8,−130) | 60° / 900 |
| `parcels-door` | (559.85,7.6,−130) → (558.65,7.6,−130) | 110° / 900 |
| `parcels-door-oblique` | (559.9,7.6,−127.2) → (558.6,7.4,−130.2) | 60° / 900 |
| `parcels-floor` | (559.8,7.6,−110.2) → (559.4,6.4,−131.5) | 60° / 900 |
| `city-from-valley-overlook` | (29,7,−226) → (270,55,−332) | 60° / 900 |
| `city-from-pass-shelter` | (−12,7,−191) → (270,55,−332) | 60° / 900 |
| `city-from-station-overlook` | (336.6,29,−121.6) → (270,55,−332) | 60° / 900 |
| `task6-map-old/sea-from-shrine` | (12,11,52) → (−60,−1,96) | 60° / 900 |
| `task6-map-old/hoshikawa-falls` | (38,5,−3) → (84,3,−9) | 60° / 900 |
| `task6-map-old/cedar-falls` | (40,8,−204) → (82,4,−212) | 60° / 900 |
| `task6-map-old/cedar-outlet` | (−36,9,−204) → (−76,1,−210) | 60° / 900 |
| `task6-map-old/aerial-north` | (10,230,−20) → (0,0,−200) | 60° / 900 |

The world anchors and route lengths are not inferred from these images: they are the literal `StationOutside`/`Doors` rows and the machine-checked `StationOutsideTest` reach and walk assertions (within ±10% of the v9 graph), and the aerials' printed extents only give the scale of the plates.

The seven-remedy HUD and the three-language prompt/toast/objective states come from a **capture-only instrumented copy** of the same mapped-input self-test. `IntegrationCheck` was wrapped (copy only, not committed) at the real reached seven-remedy point — immediately after the arcade pouch's mapped E and the check “the Vitals draw emitted seven filled remedies and the H cap … 7 icons” — and at the existing per-language station portal prompt and arrival toast checks. The helper sets `GetViewport().Disable3D=true` for the run so software Vulkan can keep up, restores normal 3D rendering for each shot, allows two rendered process frames and `RenderingServer.frame_post_draw`, reads the viewport, and disables 3D again. It adds no input, physics, player placement, inventory or route change. The run completed the whole flow and printed `SELF_TEST_PASS` with 967 checks; it took about an hour wall on the loaded host (its wall time is not a performance measurement). Its seven images are 1280×800:

| PNG | Reached state |
| --- | --- |
| `artifacts/task6-hud/01-seven-remedy-hud.png` | after the arcade pouch's mapped E and the Vitals draw check: seven filled remedy icons, the H cap, the `REMEDY POUCH` toast, `Reach the parcels door` (104 m) and 450 stardust |
| `02-prompt-en.png`, `02-prompt-ja.png`, `02-prompt-zh_TW.png` | at the Signal yard's tunnel mouth, before E: the localized `STATION TUNNEL` / 駅隧道 / 車站隧道 prompt, the `Take the station road east` / 駅への道を東へ進む / 沿著往車站的路往東走 objective, and the mountain region toast |
| `03-toast-en.png`, `03-toast-ja.png`, `03-toast-zh_TW.png` | after the mapped E into the station: the localized `HOSHIKAWA STATION` / 星川駅 / 星川站 arrival toast, the `Find the parcels key` / 荷物室の鍵を探す / 尋找行李房鑰匙 objective and a minimap with no valley river band |

These are HUD/objective/toast state evidence, not a claim about real-time readability or Metal.

The opening sky/city evidence remains the Task 3 captures at `artifacts/task3-opening/opening-city.png` and `opening-sky-pose.png` (1280×800, real `Game.Begin()` and declared shot pose). Their city/anchor code is unchanged since `195df10`, and they are cited, not re-produced, in Task 6; a new `review_dialogue.gd` run would have re-rendered the whole prologue and exceeded the software-render budget. `artifacts/task5-wagon-fix2/12-seven-remedy-hud.png` is not used as evidence: its script repositioned Mio beside each pouch. The new seven-remedy image is the actual self-test reached state.

### Independent reviews established before this task

- **Preflight/Task 1** settled the S1 transcription (4 m opening x 560…564 at z −108) and found the straight-wagon approximation (44.14 m vs the drawn 44.50 m with a 2.54 m bend deviation; its foot 17.4 m off the itinerary), with the city anchors and the unvoiced, direction-sensitive `Homecoming.12` line recorded in `task-1-report.md`.
- **Task 2's** reviews found the closed-gate walks, the warehouse sleeper's access, the S1 leaf/box and the interaction reach; they were fixed and re-reviewed (`task-2-fix2-review.md`).
- **Task 3's** independent code and visual reviews approved the city relocation, the arrival reveal and the parcels-door views, with the flat-horizon gap left as a deferred minor; its captures are `artifacts/task3*` (`task-3-fix3-code-review.md`, `task-3-fix3-visual-review.md`, `progress.md`).
- **Task 4's** independent code review closed the mapped-E and unlock-state findings, and round 2 closed the last inventory-snapshot gap; the station-gate/walk code was accepted at `75d5a05`. The round-2 verdict is in `progress.md` (no standalone review file); `task-4-review.md` and `task-4-fix1-review.md` record the earlier rounds. The Great stair's underside pocket remains a deferred minor.
- **Task 5's** independent code review approved the wagon at `6e459f9` (wheel sign and slip, finite rail contact, first moving and last visible frames, ramp no-hit and the legacy sloped shove), and the independent visual review passed the sampled wagon-to-gantry clearance (1.625 m lateral, 0.968 m vertical) (`task-5-fix4-code-review.md`, `task-5-fix5-visual-review.md`); the main crossing views were real moving poses paused for camera synchronization, with robots hidden for those views. The wagon was redesigned from the rejected straight run to the drawn bend and freight scale during that task; continuous swept clearance, physical input and Metal remain unverified.

### Task 6 fix round 1 — full separation and the continuous mapped-input leg

The fix-round source was committed as `106ec60` and rerun in a **new isolated copy** (fresh `git init` + read-only alternates, `git read-tree`, the matching `.godot` cache and 217 Linux `.import` sidecars, the pinned add-on copied; no writable hard links). Identity: HEAD `106ec60`, source pristine against HEAD, tracked diff `1ea050…`, index empty; the copy's status was the 217 platform `.import` edits plus the generated `docs/station-art-contact-sheet.png.import`. Results: `just unit` **97/97** (54 s), `just self-test` **`SELF_TEST_PASS` with 969 checks in each of English, Japanese and Traditional Chinese** (2,907 CHECK lines, recipe wall 618.77 s), and `just e2e` **4/4** (1 m 53 s, wall 176.12 s). The two new route checks appear three times each; no `SELF_TEST_FAIL`, ERROR or SCRIPT ERROR lines. A final docs-only commit adds this fix-round evidence; it changes no code.

- **Full no-portal separation (round 1).** `StationOutsideTest.TheTunnelConnectsTheTwoHalvesAndTheRidgeKeepsThemApart` floods the Court and the east portal with the **same** `World.StationBlocked` predicate and the same set of deck/stair links. In round 1 the unlinked walks started at the Court and `Portal`, while the linked Court walk used `usable.Append(Tunnel)` and the linked east walk started at the station arrival landing with `new[]{Tunnel}.Concat(usable)`: both the east start and the link ordering differed. The explicit opposite-landing assertions — the mountain landing unreachable without the link and reached with it, and the station landing likewise — arrived in round 2, which uses the same Court/Portal starts and `linked=usable.Append(Tunnel)` for both, so only the portal link differs. The Court side checks the whole v9 `FirstWalk` plus the station's ground anchors (Forecourt, arcade pouch, garage cell, parcels key, crane ramp foot, station door), not a sparse sample; the portal side checks every entry of `MazeTest.Places` (now `internal` for the test assembly). Positive controls require each flood to reach its own side (Wayside road, Halt, Row, Mast, Signal yard; Forecourt, parcels key, crane ramp foot) and more than 500 cells, so an empty or wholly blocked flood cannot pass; with the portal link, both landings connect and the whole station landmark set is reached. **RED:** a temporary link from `Mast` to the signal-room key point made the expanded station set fail with the reached points named, and a second control (that assertion deferred) made the full `MazeTest.Places` check fail naming every place including `Mast`; both logs are `task-6-fix1`/`task-6-logs` (`red-bypass.log`, `red-bypass-places2.log`). **GREEN:** with the temporary link removed, the test passes on real geometry.
- **Continuous mapped-input route.** After the drums and before any isolated probe, `IntegrationCheck` now walks the v9 waypoints `(376,−132)…(490,−79),(510,−72),(510,−70)` — the Forecourt Starwell's own stance, checked on the floor with the Starwell's prompt — and then `(508,−58)…(544,−38)` to the garage approach, checked on the floor, with no `Place()`, teleport, flag or reset inside that segment. The later `Place(544,−38)` only returns her from the isolated parcels/gantry probes. **RED:** a temporary 8×3 m solid across the leg at (386,−110) stopped her at (387.8,−111.8) and failed `Country path blocked before (392, −104)` after the genuine 50-damage drums hit; **GREEN:** with the solid removed, the full English flow passes 969 checks (the two new checks included). The earlier `Place()` at the well remains only for the isolated rest/defeat probes; this is not an uninterrupted playthrough.
- **Fix round 2 — same starts and both landings.** The linked and unlinked calls now share the east `Portal` start and west `Court` start and the same link order; only `Tunnel` is appended for the linked arrays. The test asserts the **mountain** landing (`StationDoor.Landing`, (131,−176)) is unreachable from the east flood without the link and reached with it, and the **station** landing (`MountainDoor.Landing`, (381.5,−149.5)) is unreachable from the west flood without the link and reached with it, alongside the Court/Forecourt cross checks. **RED:** removing `Tunnel` from `linked` fails “the linked east flood does not reach the mountain landing”; a temporary `Mast`↔signal-key bypass fails the negative “the east flood reaches the mountain landing without the tunnel”. **GREEN:** the focused test and the full `just unit` pass on the committed source.

A **fresh isolated copy** of `ace16986` (the fix-round 2 commit) was made with `git init` + read-only alternates, `git read-tree`, the matching `.godot` cache, 217 Linux `.import` sidecars and the pinned add-on (no writable hard links). Identity: HEAD `ace16986`, index empty, tracked diff `1ea050…`, source pristine against HEAD. Focused runs: green `Passed! 1/1`; `linked=usable` red fails “the linked east flood does not reach the mountain landing”; a temporary `Mast`↔signal-key bypass red fails “the east flood reaches the mountain landing without the tunnel”; restored green `Passed! 1/1`. Full `just unit`: **97/97**, 1 m 5 s, wall 73.58 s.

**Carried-forward engine evidence:** `git diff --name-only 106ec60..ace16986` lists only `tests/unit/StationOutsideTest.cs`, `PLAN.md`, `VERIFICATION.md` and `docs/hpa-1252-station-outside-plan.md`; `git diff 106ec60..ace16986 -- scripts project.godot Hoshikawa.csproj tests/e2e` is empty. The self-test and e2e **source** is therefore identical to `106ec60`, so its three-language **969-check `SELF_TEST_PASS`** runs and **4/4 e2e** remain the applicable engine evidence; only the unit suite was rerun. A final docs-only commit records this.
- **Plan corrections.** The plan's superseded 16 m S1 instruction is replaced by the verified 4 m opening x 560…564 at z −108; the mixed-case translation instruction is replaced by the drawn uppercase key; the preflight baseline and the one complete graphical invocation are split out as open items; the graph targets 311/332/112/277 m are labelled as targets with measured walks required within ±10%; the unit-model `(559,−112)` and actual-input `(559.2,−112)` bay waypoints are distinguished; the parked-wagon detour remains documented; the plan-only/no-checks statements and the stale visual-pending note are removed.

### Task 6 independent reviews

- **Fix-round 1 re-review** (`multi-file-review`, `a8ac42f..45b211d`, `task-6-fix1-review.md`) found the no-link east flood started at `Portal` while the linked one started at the arrival landing, so more than the portal link changed; fix round 2 uses the same starts and explicitly checks both landings. Its Minor evidence-summary corrections are folded in here and in the plan.
- **Code/spec review** (`multi-file-review`, `6e459f9..a8ac42f`, `task-6-review.md`) requested changes for the sampled no-portal flood (now the full first-walk/anchor set and every `MazeTest.Places`, the same `World.StationBlocked` predicate and deck/stair links, only the portal toggled), the missing continuous mapped-input drums→Forecourt→garage leg (now walked with no `Place()`/reset inside the segment), and the plan's superseded S1/mixed-case/baseline text (now corrected). Its minor findings on the graph targets, the bay waypoints and the preservation fingerprint are corrected too.
- **Fix-round re-review** (`multi-file-review`, `45b211d..10a5801`, `task-6-fix2-review.md`): **PASS for spec and quality**, one documentation nit — the round-1 heading carried the round-2 identical-start result beside round-1 RED logs. The two rounds are now separated above, and the earlier "re-review pending" note is removed.
- **Visual review** (`arch-review`, `a8ac42f`, `task-6-visual-review.md`): **PASS for station blockout and reached-state HUD**, all 26 new PNGs and three opening captures compared with both approved v9 maps; no P0–P2 visual defect. The seven-remedy image is the **real self-test checkpoint in an instrumented copy, not an uninterrupted playthrough**: earlier setup includes position probes (including the existing quarry pouch probe). All three localized prompt and arrival-toast images are readable with no clipped prompt/toast/objective/distance and no phantom station river; the dark arrival frames prove UI fit, not the settled reveal.
- **P3/deferred:** (1) the portal horizon is a **local visual fail** — the flat break behind the station remains in `station-portal.png` at gameplay `far=260`; (2) the forecourt's v9 ellipse was missing in Task 6; the final fix wave added it at the wrong (19 × 9 m full-extent, 0.9 m band) size, the ellipse-correction wave replaced it with the drawing's 19 m/9 m centreline radii and 4 m stroke, and its independent final comparison now **passes** at software-Vulkan graybox scale (below); (3) `station-parcels-bay.png` and `parcels-floor.png` show grass beyond the curb, **not across** the walking strip; (4) the wagon's axles read bare in close views; (5) the Great stair's underside pocket predates this branch and sideways escape from it is untested; (6) the warehouses' interiors show the exposed grass floor, pre-existing and left for the art pass. These stay recorded as open/deferred rather than expanding this PR's art or terrain scope.
- **Visually unverified:** eye-level S1 closed leaf and whether the mall stair/B2 ramp read as sealed entrances; garage traversal and the signal-room key; city visibility from the overlook/shelter views (the city is obscured in `station-city-bearing.png`); continuous swept clearance; physical input; real-time comfort; full graphical self-test; Metal shading/performance. The opening sky *pose* is not evidence of a live transition. The corrected ellipse's own final comparison is complete (below); the Task 6 blockout/HUD comparison above is a separate, earlier review.

### Final-review fix wave — apron access, Retry, and the plan's cues

The independent whole-branch review (`4e7c96f..10a5801`, `final-review-findings.md`) raised two Important findings (the unreachable warehouse drone; Retry's camera and toast), three P3s and follow-ups. This wave fixes the two Important findings and the explicit plan/reference cues on `10a5801`, committed as source commit `d61aa7b` and a docs-only commit after it. It changes no approved encounter coordinate, post, route distance, S1 rule or v9 route constraint.

- **Encounter access.** Warehouse 2's west wall is now two jamb rows 2 m apart at z −117…−115, under a solid lintel closing the wall above a 2.4 m opening; that service door is the only way from the warehouse's already-accessible floor to the bank's western apron and the approved drone at `(595,−117)`. The wall and bank walls still seal the apron from the rest of the station, and S1 is still the yard's only far-side opening. `StationOutsideTest.EveryEncounterPostIsReachedAndReturnsWithS1Shut` floods the station from the Forecourt with S1 shut and requires all 17 posts reached, a reverse walk back from every post, and all 17 again with S1 open; it also reads the doorway cells free and solid either side, and requires the apron and the warehouse sleeper to stay unreached when the southeast gap and S1 are both shut. **RED:** `dotnet test … --filter "FullyQualifiedName~EveryEncounterPostIsReachedAndReturnsWithS1Shut"` failed on the old geometry with `encounter posts out of reach with S1 shut: drone at (595, -117)`. **GREEN:** the same test passes with the door. The self-test then fails on the old wall with `the service door opens Warehouse 2's west wall onto its west apron at walking height`, and with the door walks from the sleeper's post through it on mapped input, checks the drone comes for her (`PURSUE`/`WINDUP`/`STRIKE`), lands a real sword swing on it, and walks back to the warehouse floor, with no `Place()` inside the segment. Logs: `red-unit-flood.log`, `red-drone-self2.log`, `green-unit-door.log`, `green-en-self2.log`.
- **Retry camera and toast.** `Game.Retry()` now sets the camera rig to `Player.GlobalPosition + Up·1.35` and synchronizes `previousRegion` to the respawn's region before the checkpoint toast. At every checkpoint's first visible frame the follow camera is already at the respawn (not crossing the map), `BACK AT THE STARWELL`/`BACK AT THE VILLAGE` is intact, the player's pitch and the ordinary yaw are kept, and the arrival reveal stays cancelled. The self-test checks the Hoshikawa, Halt, Court and Forecourt contexts, including a real station defeat with the Court checkpoint. Later region toasts still fire: the station arrival's `HOSHIKAWA STATION` checks are unchanged and pass. **RED:** with the old `Retry`, the station defeat's first-frame toast was `TUNNEL MOUNTAIN`, not `BACK AT THE STARWELL` (`red-court-self2.log`), the Halt and village first-frame camera checks failed at the death site (the village's message `Retry puts the camera … ((0, 5.252093, 59.412586))`, `red-camera-self.log`), and the earlier variant with the village checkpoint after a death in the Old Relay Road showed the checkpoint toast replaced by `HOSHIKAWA` (`red-retry-self.log`). **GREEN:** the three-language self-test and `green-en-self2.log` pass the four contexts and the later region toasts.
- **Explicit cues.** The old signal room has a non-interactive duty-roster placeholder on its north wall: a framed board with six slots, no text, no pickup or door, no collider and no route, merged with the other station statics like any box. The forecourt carries v9's roundabout as a 4 m paving stroke on the drawing's 19 m/9 m centreline radii (42 × 22 m outside, 34 × 14 m inside) at `(478,−63)`, on the ground with no collider and no footprint row; the first fix-wave build used the coordinator's mistaken 19 × 9 m full extent and 0.9 m band and is corrected below. `TheForecourtEllipseAndSignalRosterKeepTheirApprovedPlaces` pins the data, axis extents and floor placement; the in-engine test reads the built 64-segment mesh's **exact outer/inner vertex pairs at ten sample indices** (5.625°, 28.125°, 45°, 73.125°, 118.125°, 163.125°, 208.125°, 253.125°, 298.125°, 343.125°) and compares them with the 19 × 9 m path offset 2 m along its normal within **2 mm**, alongside ground following, extents, no collider and the ray. The earlier nearest-within-1.2 m matching was replaced because an axis-scaled ring with the same axis extents passed it (below); the unit test no longer checks its own normal algebra. The roster's original RED was `the signal room's duty roster … (0 pieces)`. Captures of the current geometry are in `artifacts/finalfix-ellipse/` (the earlier `artifacts/finalfix/` captures show the superseded size and are kept as history); the independent final comparison passed (below).
- **Fence seam.** The old east-only ray at z −160 could only ever hit the east fence. The self-test now probes each fence within half a metre of the 0.4 m overlap on its own side and, with the real bodies, switches each collider off in turn: the north ray opens and the east ray stays closed, then both open, then both close again. **RED:** with the north fence's collider removed, the old ray still hit `Station footprint Yard east fence` while the new north ray was open, and the seam check failed (`FENCE_RED north=[] east=[Station footprint Yard east fence] old=[Station footprint Yard east fence]`, `red-fence-self2.log`); the final flow's built-in negative controls exercise the same for the east side. The in-test positive ray checks the actual collider names, not just "fence".
- **Documentation and spawn initializer.** The round-1 and round-2 separation evidence is separated above and the stale "re-review pending" is replaced by `task-6-fix2-review.md`'s result. The parcels door's inside wall cutout is now explicitly recorded as not yet authored (HPA-1253) in `StationOutside.Doors`; nothing cuts the shell. The duplicated maze/station enemy initializer in `Game._Ready` was evaluated and **left as is**: the two loops share a five-line body but differ in the mountain-only `Yard` membership (`World.Locks` per spawn) and the same spawn order/indices; a merged loop would add a wrapper table and a conditional without reducing the body, so it would not be simpler.
- **Suites and identity at `b567ba5` (the final committed source; Markdown evidence after the source commit `d61aa7b`).** A fresh isolated copy (fresh `git init` + read-only alternates, `git read-tree` of `b567ba5`, the matching `.godot` cache, 217 Linux `.import` sidecars, pinned add-on; no writable hard links) gave: `just unit` **99/99** (55 s, wall 100.52 s; the two new station cases included); `just self-test` **`SELF_TEST_PASS` with 987 checks in each of English, Japanese and Traditional Chinese** (2,961 CHECK lines, recipe wall 621.72 s); `just e2e` **4/4** (1 m 51 s, wall 175.39 s). Identity before: HEAD `b567ba5`, source pristine against HEAD, tracked diff `1ea050…`, index empty, 217 platform `.import` edits; after the recipes the only addition is the generated `docs/station-art-contact-sheet.png.import` (218 status entries, SHA-256 `4c4952e9…`). Source hashes: `Game.cs e31bd117…`, `IntegrationCheck.cs e77b3a13…`, `StationOutside.cs d1baabe1…`, `StationOutsideTest.cs 9208fa7e…`. A following docs-only commit records this final-source rerun.
- **Preservation.** The primary's 289 protected path/hash pairs (219 pre-existing modified/untracked user paths, 69 add-on files, `test_output/.gdignore`) are unchanged: `sha256sum -c preserve-before.manifest --quiet` exits 0 after the wave (manifest SHA-256 `a597bbfb…`). The wave's files were committed explicitly; the index is empty and the primary status is the baseline 219 entries (`04c1a130…`) after the docs commit. No import, build, e2e recipe or cleanup ran in the primary checkout.
- **Open after this wave.** No Metal/graphical self-test, `render_cost.gd` comparison, frame rate or CPU time; no physical input or real-time comfort; no continuous swept wagon clearance. The portal flat horizon, dock-side grass, bare wagon axles, the pre-existing Great-stair underside pocket and the warehouses' exposed grass floor remain open/deferred. The corrected ellipse's independent final comparison is recorded below and passed at software-Vulkan graybox scale; the roster's unchanged views pass with it, and neither is a Metal or live-follow-camera claim.

### Ellipse correction — v9's 19/9 m radii and 4 m stroke

The final-wave visual review found the forecourt ellipse's proportions wrong. The approved archive is `station-maps-v9-source/maps.py:229–235`: centre local `(48,−57)` / world `(478,−63)`, `<ellipse rx="19*s" ry="9*s" stroke-width="4*s">`. The stroke is centred on that path, so the approved outer dimensions are **42 × 22 m** and the inner **34 × 14 m**; the coordinator's earlier `19 × 9 m` full extent and `0.9 m` band came from a misread intermediate reference (`v9-reference.md:100`, "Roundabout ellipse | centre (48,−57), 19 × 9"), not the drawing. The old ignored reports and the `artifacts/finalfix/` captures are retained as history and are not edited; they describe the superseded geometry.

- **Geometry.** `World.ForecourtEllipse` now stores the stroke's outer extents and width (`42, 22, 4`); the build derives the 19 m/9 m centreline radii and lays 2 m either side **square to the path**, so the band is a normal-offset stroke rather than two axis-scaled ellipses. The clock tower, the Forecourt Starwell, every obstacle, all 17 posts and the routes are unchanged; the band has no collider and no footprint row.
- **Evidence paths.** The RED/GREEN and suite logs cited here are local-only, not tracked: the mutation/final runs are under `/tmp/opencode/hpa1252-ellipse-test/logs/` and `/tmp/opencode/hpa1252-ellipse-test/final-logs/`, and the earlier correction runs are under `/tmp/opencode/hpa1252-ellipse/logs/` and `/tmp/opencode/hpa1252-ellipse/final-logs/`; the copied correction logs are ignored under `.superpowers/sdd/hpa-1252-station-outside-plan/ellipse-correction-logs/`. None is a tracked file.
- **RED (test-first).** The old build failed the new unit assertion `Expecting be equal: '42' but is '19'` (`.superpowers/sdd/hpa-1252-station-outside-plan/ellipse-correction-logs/red-ellipse-unit.log`, ignored) and the new live-geometry check: `the forecourt keeps v9's 4 m stroke on the 19 x 9 m centreline: 42 x 22 m outside, 34 x 14 m inside, on the ground with no collider (128 vertices, x 468.5..487.5, z -67.5..-58.5)` (`.superpowers/sdd/hpa-1252-station-outside-plan/ellipse-correction-logs/red-ellipse-self.log`).
- **GREEN and the tightened live check at `90e2b80`.** The same checks pass with `x 457.0..499.0, z -74.0..-52.0`. The in-engine test now reads the built 64-segment mesh's **exact outer/inner vertex pairs** at ten off-axis sample indices and compares them with the independently calculated 19 × 9 m path ±2 m along its normal within **2 mm**; the unit test's own normal algebra (which never read production vertices) was removed, and its data, axis extents and floor/footprint assertions remain.
- **Mutant RED.** In a separate isolated copy only, the production build was temporarily replaced by two axis-scaled ellipses with the **same** 21/11 outer and 17/7 inner axis extents. The old nearest-within-1.2 m live check **passed** that mutant (`SELF_TEST_PASS`, 987 checks, `/tmp/opencode/hpa1252-ellipse-test/logs/mutant-old-self.log`, local-only); the tightened exact-pair check **failed** it with, e.g., `i=1 (5.625 deg): out (498.899,-61.922) vs (498.867,-61.711), in (494.918,-62.314) vs (494.950,-62.525)` (`/tmp/opencode/hpa1252-ellipse-test/logs/mutant-new-self.log`, local-only). Unmodified production is GREEN (988 checks). The mutant was never committed and the production geometry is unchanged.
- **Forecourt Retry nit.** The Forecourt context keeps the clear-respawn check, then places Mio at the garage approach `(544,−38)` and lets the camera follow for 60 frames before the fatal hit, so its first-frame camera check cannot pass by defeating her where Retry returns her. It asserts the checkpoint (`RestedAt=4`), `BACK AT THE STARWELL`, the camera at the respawn follow position, the preserved pitch, `CameraYaw=0`, `ArrivalLift=0` and `RevealShare=0`. **RED** with the camera snap removed and the earlier checkpoint camera checks neutralized in the copy only: `Retry at the Forecourt's own Starwell follows her from its first frame, keeping her aim and no reveal ((538.4724, 9.797602, -37.5414))` (`.superpowers/sdd/hpa-1252-station-outside-plan/ellipse-correction-logs/red-forecourt-self.log`); the saved checkpoint was not changed. **GREEN** with the snap restored.
- **Final-source suites at `90e2b80`.** Fresh isolated copy (fresh `git init` + read-only alternates, `git read-tree` of `90e2b80`, the matching `.godot` cache, 217 Linux `.import` sidecars, pinned add-on; no writable hard links): `just unit` **99/99** (54 s, wall 74.31 s); `just self-test` **`SELF_TEST_PASS` with 988 checks in each of English, Japanese and Traditional Chinese** (2,964 CHECK lines, wall 629.66 s). Identity before: HEAD `90e2b80`, source pristine, tracked diff `1ea050…`, index empty, 217 imports. The already-passed `just e2e` **4/4** at `ca0da65` applies: `git diff --name-only ca0da65..90e2b80` is exactly `PLAN.md`, `VERIFICATION.md`, `docs/hpa-1252-station-outside-plan.md`, `scripts/IntegrationCheck.cs` and `tests/unit/StationOutsideTest.cs`, and `git diff ca0da65..90e2b80 -- scripts/StationOutside.cs scripts/Game.cs project.godot Hoshikawa.csproj tests/e2e assets` is empty. Source hashes: `IntegrationCheck.cs 4aa66ae4…`, `StationOutsideTest.cs 5c4a1e7b…`, `StationOutside.cs 10754def…` (unchanged production).
- **Final visual review.** The independent final visual review at `0e8855b` **passed** the corrected forecourt roundabout at software-Vulkan graybox scale: 19 m/9 m radii, 4 m stroke, placement and appearance; the unchanged warehouse doorway/drone and signal-room roster also pass. The ellipse images hide characters and the HUD, so this is **not** a Metal, live-follow-camera readability, physical-input or comfort claim. It is a separate, final comparison from the earlier Task 6 blockout/HUD review above. The rendered source is unchanged by `90e2b80` (tests only), so that PASS remains valid.
- **New captures.** `artifacts/finalfix-ellipse/ellipse-{top,oblique,eye}.png` (1280×800, uncropped software Vulkan/llvmpipe Forward Mobile, HUD and characters hidden) and `capture.log`. They are new files; the earlier `artifacts/finalfix/` captures are untouched. The independent comparison above is complete; this record makes no visual acceptance claim of its own.
- **Preservation.** The original 289 protected path/hash pairs (219 pre-existing modified/untracked user paths, 69 add-on files, `test_output/.gdignore`) still verify: `sha256sum -c /tmp/opencode/hpa1252-finalfix/preserve-before.manifest --quiet` exits 0. No prior report or artifact was edited; `main` and the PR were not touched.

### Not verified

- No Metal host, so no graphical self-test, `render_cost.gd` pre/post draw-primitive comparison, frame rate or CPU render time on the ticket's reference platform. Software-Vulkan draw counts were not produced in Task 6 (the existing `render_cost.gd` station viewpoints exist for that run).
- No physical keyboard/mouse or real-time comfort session; the self-test is engine-injected input at a fixed step.
- The seven-remedy and three-language HUD captures come from a capture-only instrumented copy of the same self-test (only `Viewport.Disable3D` and a direct viewport-texture readback added, with 3D restored and rendered frames allowed before each shot); that build is not the measured source-identity run. Real-time readability and Metal are unverified.
- The **Task 6** independent comparison of the new captures with mockups 1 and 2 is complete (PASS at blockout/HUD scale, three P3s above); it is separate from the corrected-ellipse final PASS at `0e8855b` recorded above.

## Hoshikawa Station audio — 2026-11-25

HPA-1258 adds two music loops, two ambience loops and two one-shot effects. The owner approved the station and Conductor music previews. Both committed OGGs match those previews byte for byte.

- **File checks:** both OGGs decode as stereo Vorbis at 44.1 kHz and run for about one minute. All four WAVs are mono 44.1 kHz signed 16-bit PCM and peak below −1 dBFS.
- **Godot 4.6.2 Mono:** headless import and resource loading confirmed two looping OGGs with zero offset, two forward-looping WAVs spanning all samples, and two WAVs with looping disabled (`STATION_AUDIO_IMPORT_PASS`). Running `tools/build_audio.py` on an isolated copy preserved all six files byte for byte.
- **Unit tests:** all 69 passed with `just unit`.
- **Listening and integration:** effect takes were selected by waveform and spectrum. In-game playback and mix are part of HPA-1257 and HPA-1259.

## Hoshikawa Station 2D art — 2026-11-24

Linear HPA-1256: generated station textures, a painted valley view, blank boards, pictogram signs, posters and the sealed B2 shutter. The art is not wired into the game in this change.

- **Asset checks:** all 19 PNGs decoded and matched the SHA-256 hashes recorded in `assets/art/station/station-art-generation.md`. Godot 4.6.2 Mono on the owner's Mac imported the files; a headless resource-load check loaded all 19 textures and confirmed mipmaps on the eight material textures (`STATION_IMPORT_PASS 19 textures; 8 with mipmaps`). The check script is local at `artifacts/station-art/check-imports.gd`.
- **Visual review:** the contact sheet and repeat previews were inspected. The wall tile was cropped at matching grout boundaries and a flush 2×2 repeat inspected at native size; owner art approval remains open.
- **Not yet:** in-game station rendering was not tested, because this art-only change does not wire the assets into a station scene; integration is HPA-1257.

## Tunnel Mountain, part 2: the north half — 2026-11-15

Linear HPA-701: the maze's north half, so all four legs of the ring are walkable. Leg 3 climbs from the Halt over the trestle and up the terraces through the Drying yard, past the Station overlook and up the Shelf to the Mast, and down to the Signalman's ledge, where the Halt stair lets down onto the Halt; leg 4 runs round the north wood to the Signal yard on the cliff over the Court, where the Great stair lets down into the Court and the Station tunnel's mouth ends the map for now. Two lock-in yards, a cable drum and a second log run, the East yard with a third pouch, the old line west over a girder bridge onto the viaduct's last spans, 42 more robots (81 in the maze, 93 in all) and seven more cells. Every new prop is a stand-in from models already in the game.

- **Unit tests:** 69 pass (cloud). `MazeTest` now floods the whole map: legs 3 and 4 each reach only their own places until the leg before is walked (`LegThreeIsTheHeights`, `LegFourIsTheNorthWood`, `NoLegCanBeSkipped`), the open flood with all three stairs and the gate reaches the Station tunnel, every floor leads back to a Starwell, and the counts (11 patrols, 40 scouts with 16 dormant, 30 drones, 11 cells) and both lock-in yards (no gate inside its yard, more than one robot inside) are held. `ItemsTest` holds the third pouch.
- **Walks on the built ground** (`WildsTest.Walk()`, plan in brackets): leg 3 401 m (397), leg 4 442 m (431), the Great stair's head to the Station tunnel 39 m (39), the rockfall's gate to the Station tunnel with nothing open 1144 m (1144); legs 1 and 2 and the way in unchanged (42, 231, 519). With everything open: the gate to the tunnel 98 m (91), Starwell 1 58 m (55), Starwell 2 235 m (232), Starwell 2 to the Mast 122 m (109, the Halt stair's foot moved out to keep it under 40°). Each shortcut taken away with the other three open: the Bell stair 206 → 42 m, the Cut gate 305 → 198 m, the Halt stair 401 → 17 m, the Great stair 629 → 19 m.
- **Self-test:** 791 checks pass headless in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New checks: the robot counts; leg 3 walked with Mio's own physics from the Halt over the trestle and up the benches to the Drying yard, its gates raised until she is inside, dropping behind her with a patrol and two dormant scouts, the way south blocked, lifting once they are shut down and never dropping again; the overlook road to the Station overlook, the Shelf's drum rolling at her, the Mast, the Ridge path and the Signalman's ledge to the Halt stair's head; the Halt stair let down and walked down to the Halt's Starwell; leg 4 up the Halt stair and the Rim way, its logs rolling, round the north wood; the charcoal pits' gate dropping behind her, and a defeat there bringing her back to the Halt with the gate lifted, the yard not cleared and the Halt stair still down; the Long ledge to the Signal yard, the Great stair let down, walked down into the Court and climbed back; TO BE CONTINUED at the Station tunnel's mouth; the old line west over the girder bridge beside its rotten plank onto the viaduct's deck, its cell, and the drop into the relay plaza. The relay road's own checks still pass with the viaduct's deck and the old line above them.
- **Found while building it:** the viaduct's last span stood over a rib of rock that rose to 16.5 m above the deck; a low `Viaduct cutting` floor under it makes the deck's end a clean drop. A lock-in gate lifted again if Mio backed against it, since she then stood outside the yard's floor; `InYard()` now counts every gate's line, with a 0.8 m step in to drop it and none to hold it. The Halt and Great stairs climbed at 43° and 45° from their first feet, and moved out under 40°. The self-test found two more: the Great stair's head stood in a rib of rock round the Signal yard's rounded end, so a short landing (`Great stair head`) now runs out from the yard to meet the Court's edge at a clean drop; and every stair's hinge hung at the brow's own height, up to 0.3 m under the floor, where the 1 m ground mesh already slopes toward the drop, a lip she could not step up off the stair. The hinge now stays on the level floor (the Bell stair's at 20.0 m, not 19.7).
- **Render cost:** `render_cost.gd`'s viewpoints, two new ones in the north half among them, under software Vulkan in the cloud (a copy cut to 60 frames to settle, then three, as for part 1; draw and primitive counts only), main → this branch: (0, 0.1, 31) 770 → 798 draws, 3.47 M → 3.55 M primitives; (0, 0.1, 16) 742 → 769, 3.08 M → 3.15 M; (-3, 2.5, 58) 882 → 891, 3.45 M → 3.44 M; the Court 463 → 493, 1.66 M → 1.84 M; the Row 270 → 335, 1.47 M → 1.68 M; the Signal yard (112, 16.6, −178) 328 → 357, 0.92 M → 1.47 M; the Mast (324, 34.1, −164) 133 → 226, 0.46 M → 1.10 M (on main both stand in bare mountain). The villages pay about 28 draws for the north half's props and walls, drawn whole at any distance like part 1's; the robots beyond 75 m stay hidden.
- **CI:** gdUnit4Net, and godot-e2e with the self-test, pass on the PR.
- **Metal on the owner's Mac (graphical, Forward Mobile, engine-injected input):** `SELF_TEST_PASS`, 791 checks, no errors or shader errors, no `TEST_INPUT_RESTORE`. `render_cost.gd`, main → this branch: (0, 0.1, 31) 769 → 797 draws, 3.47 M → 3.55 M primitives; (0, 0.1, 16) 741 → 768, 3.08 M → 3.15 M; (-3, 2.5, 58) 881 → 890, 3.45 M → 3.44 M; the Court 463 → 493, 1.66 M → 1.84 M; the Row 271 → 336, 1.48 M → 1.69 M; the Signal yard 360 draws, 1.39 M; the Mast 231, 1.10 M (on main Mio could not stand at those two). Timed frames at the Signal yard: median 5.9 ms (about 170 fps), 95th percentile 6.3 ms, worst 13.9 ms; at the Mast median 6.0 ms, 95th percentile 6.7–6.9 ms, worst 18.6 ms. Teleporting to ten north-half spots in turn, the only frame over 33 ms was the first teleport's (33.6 ms). Ten views captured under Metal (the Drying yard, the Station overlook, the Mast, the Halt stair's head, the Ropeway head, the charcoal pits, the Signal yard, the Great stair from the Court, the Station tunnel, the old line on the viaduct) show no cracks, floating or sunk props, missing textures or z-fighting.
- **Found under Metal and fixed:** the Station tunnel's portal stood with its arch 3 m up the cliff, its lower half buried, since the yard's floor ended 1 m short of where the portal's front needs it; the floor now runs 1 m further east, the cliff's foot is at x 139, and the main line's rails run on into the rubble-filled arch. A keyaki on the brow beside the viaduct's pier, there on main, now grew through the deck the old line comes out onto; the relay road's brow trees within 6 m of the deck west of x 40 are drawn and dropped, so the stream is unchanged. Both checked from the same viewpoints under software Vulkan in the cloud and again under Metal: the portal's jambs and rubble come down to the track, which runs into the arch, and the deck is clear to its far span. Unit tests 69 and the self-test's 791 checks pass headless after the fix.
- **Found in review and fixed:** a lock-in yard's patrol could chase Mio out through the raised gates; had she then run past it back in, the gates dropped with it outside, where she could not strike it through them, and the yard could never be cleared. A yard's robots (`Enemy.Yard`) now come for her only while she is in their yard, and the yard clears when they are shut down. Two new self-test checks wake the Drying yard's patrol with Mio at its gate: it stays on its patrol inside the yard, and once she steps in it comes for her. With the old pursuit rule the first of them fails. Unit tests 69 and the self-test's 793 checks pass headless (`en`). The owner's review found the old line's rails stopping at both ends of the girder bridge, whose deck had only boards and guardrails; its deck now carries the main line's rails at its gauge on sleepers of its own, which skip the rotten plank's hole while the rails span it. Captured under software Vulkan from the Signal yard's side, the viaduct's side and the bridge's middle, the rails run unbroken from the ground onto the deck and off it.
- **Not yet:** the north half's own art and sound, separate tasks.

## Tunnel Mountain's own art: twelve Tripo Studio models — 2026-11-11

Hapadona made twelve models in Tripo Studio and sent them to Blender over DCC Bridge: both Starwells, the tunnel portal (three placed), the Halt's platform, the trolley, the line telephone, the sawmill, the kiln (two placed), the trestle, the hanging bridge, the Cut gate and the Bell stair. They replace the maze's box stand-ins; no Tripo API credits were spent. Each was shrunk to 2048 or 1024 px maps, imported static under 10k triangles (the sawmill 13.6k), and placed through `World.Model()`.

- **Unit tests:** 66 pass. **Self-test:** 767 checks, `SELF_TEST_PASS`, headless and graphically under Metal on the owner's Mac (M1 Pro, engine-injected input, no `TEST_INPUT_RESTORE`), in `en` only, since no text changed. One check is new: on the hanging bridge she stands on its sagging boards, within 6 cm of the 35 cm sag. One is tighter: the trestle's rotten plank drops her past its beams to the gorge's floor (8.60 m, the floor under her), not merely 3 m down. Rebased onto #40's review fixes (the plank's fall held by a pause, the recovery buttons naming no place, leg 2 walked to the Halt with her own physics, the trestle's Halt end levelled): 770 checks pass headless in `en` (cloud), the walk crossing the Tripo hanging bridge's sagging boards and the Tripo trestle.
- **Walking surfaces, measured by raycast against the models:** the trestle's sleepers stand 6.18 m over its base, so its legs sink about 0.26 m into the 5.92 m gorge; the hanging bridge's boards are 1.43 m up at its ends and sag 35 cm mid-span, and its ropes sit at ±0.9 m, on the deck's existing rail solids. The deck colliders follow those surfaces: the hanging bridge's boards are metre segments pitched along the sag. The trestle has no railing, so its invisible waist-high edges remain.
- **Found in the in-game captures (`tools/tmp_art` tour under Metal, 25 views):** the railway's tunnel mouths stood buried in the cliff, because the arch is set 1.2–1.9 m behind the facade's front and the west cliff runs askew; each front now stands 1.5 m out from the cliff's foot, the west one turned 75° to face its cliff, and the line's ends run into the arches. The kilns sat too deep in the bank and moved 1.5 m out. The trestle's legs caught her when the plank gave way: a collider of everything below the deck stopped her on a beam at 13.7 m, everything below 4 m under it on a brace at 10.4 m; its legs are solid only in their last metre now.
- **Render cost (Metal, `render_cost.gd`), PR #40's branch → this one:** (0, 0.1, 31) 764 → 769 draws, 3.46 M → 3.47 M primitives; (0, 0.1, 16) 737 → 741, 3.06 M → 3.08 M; (-3, 2.5, 58) 877 → 881, 3.43 M → 3.45 M; the Court 466 → 463, 1.70 M → 1.66 M; the Row 260 → 273, 1.32 M → 1.47 M. CPU stays under 0.9 ms a frame at every viewpoint.
- **Size:** 64 MB of models and maps, after six small props went to 1024 px maps.
- **Not yet:** e2e in CI; the Row's houses, the wayside shrine and the Halt's shelter are still the valleys' models.

## Tunnel Mountain, part 1: the south half — 2026-11-11

Linear HPA-700: past the cleared rockfall the station road runs on into Tunnel Mountain, a maze cut into the mountain east of the play area by the relay road's carving rule, its south half built: the way in, legs 1 and 2, the Court's and the Halt's Starwells, the Bell stair and the Cut gate, a rotten plank and three rolling loads, 39 robots, four cells and a second pouch, with stand-in props from the valleys' own models.

- **Unit tests:** 65 pass (cloud). New: `MazeTest` (the way in and leg 1, leg 2 the long way round, the maze closed with every floor's way back to a Starwell, its ground without steps, what stands in it on its floors) and `ItemsTest.EachPouchRaisesTheRemediesSheCarries`; `WildsTest` floods the 1 m ground over the maze too.
- **Self-test:** 764 checks pass headless in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono, rebased on main). New checks: the maze's robots and Starwells, the way in under the relay road's music and the region's toast, a rest at the Court, the drawn-up Bell stair leaving the ledge out of reach from the shrine terrace, leg 1 from the Wash by the canyon's ramp and the Catwalk to the pass road, the Hairpin's rocks striking like a patrol, the Bell stair let down, walked down and climbed back, a dormant scout shut down from behind and another waking in front, the Cut gate refusing from the west and opening from the Halt, the Trestle's plank giving way, TO BE CONTINUED at the Halt, a rest there re-arming the traps, and a defeat bringing Mio back to the Halt with the stair and the gate still open.
- **Found by the self-test:** the ticket's Bell stair foot gave a 52° stair from the ledge's brow, past Mio's 50° floor limit, so she could walk down it but not up; the foot moved 4 m out on the terrace (38°), and the ledge runs out to the terrace's edge so the two meet at a clean drop instead of over a ridge. The Catwalk's brink is eaten by the canyon near x 140–146, so the walk keeps to its inner side. `柵` is not in the bundled Traditional Chinese font, so the gate is `門`.
- **Render cost:** `render_cost.gd`'s viewpoints under software Vulkan in the cloud (a copy cut to 60 frames to settle, then three, since lavapipe runs at about 1 fps, against the script's 90 and 240; draw and primitive counts only, Metal is still the reference), main → this branch: (0, 0.1, 31) 759 → 765 draws, 3.47 M → 3.46 M primitives; (0, 0.1, 16) 731 → 738, 3.05 M → 3.07 M; (-3, 2.5, 58) 861 → 878, 3.43 M → 3.43 M; the Court (92, 10.1, −154) 430 → 466, 1.36 M → 1.70 M; the Row (232, 20.1, −128) 88 → 257, 0.21 M → 1.32 M (on main both stand in bare mountain, the Row past its end). The villages pay only for the farther mountains.
- **Metal on the owner's Mac (M1 Pro, Forward Mobile, graphical, engine-injected input):** `SELF_TEST_PASS`, 764 checks, no errors, no `TEST_INPUT_RESTORE`. `render_cost.gd`, main → this branch: (0, 0.1, 31) 758 → 764 draws, 3.47 M → 3.46 M primitives; (0, 0.1, 16) 730 → 737, 3.05 M → 3.06 M; (-3, 2.5, 58) 860 → 877, 3.43 M → 3.43 M; the Court 466 draws, 1.70 M, 180 fps; the Row 260, 1.32 M, 163 fps. In play, without a fixed frame rate and with every robot running, the Court, the Catwalk, the Row, the Halt and Gorge W hold the 120 Hz refresh like the village (worst frames 16–24 ms with robots attacking her); without vsync 3.2–3.8 ms a frame in the maze against 4.8 ms in the village. The spring ravine's rim near (164, −80) has no gap, floating edge or seam, and the headwater meets its banks as on main; from the headwater the maze's cut leaves a notch in the ridge beside the spring hollow and a stepped crest on the skyline.
- **Found under Metal:** a dormant scout far from Mio was culled before its death clip ran, so it stood in the clip's first frame until she came within 70 m and then sank to its knees; and it snapped from kneeling to its guard in a tenth of a second when it woke. It now lies at the clip's end from the start (a new check measures its hips at 0.47 of standing while culled), gets up over half a second, the clip run backwards, before it raises its guard, and a dormant scout shut down no longer replays the fall. Self-test 766 checks headless in `en`, `ja` and `zh_TW` after the fix. Under Metal again (M1 Pro, every frame through the get-up): the sleeper is down at first sight and while culled, gets up from the pose it lay in with no pop at the start or at its guard, and a sleeper shut down from behind stays down. Two small things remain: the first quarter second of the rise is the death clip's closing slump run backwards, so the hips only start up after it, and the right arm drops to the waist in the clip's last frames before swinging up to the guard, a quick flick rather than a jump.
- **Self-review against the ticket (cloud):** the trails, decks, robots, cells, pouch, loads, Starwells and shortcuts are the prototype's own positions; the built ground's shortest walks, measured eight ways as the prototype's walker does, land on the plan: rockfall gate to Starwell 1 42 m (plan 42), leg 1 231 m by the chute and 248 m by the Narrows (231, 248), leg 2 519 m (519), Starwell 2 to the gate's bar 56 m (56), the Washout chute's walk back 129 m (128), the Bell ledge's 203 m (204), the weir's 275 m (275), the Row home by the Goat ledge 162 m (161), the Trestle's fall 243 m (243). With the Bell stair down the ledge is 44 m from Starwell 1 (plan 35, its foot moved out) and with the gate open Starwell 2 is 199 m (193; 183 back, 181). A new `MazeTest` case holds the legs within a tenth of the plan. Against the mockup the map lacked the forest railway beyond the Cut and the Halt and its two buried tunnels, the Halt's building, two of the Row's six houses and the Catwalk's planks; they are added, captured under software Vulkan from above and close up, with the Lone Cedar saddle's views (out through the Bell ledge's notch over the shrine to the valley, and down the pass road toward the Crossing). Under Metal the saddle is walled in, its only view out a slot west along the Bell ledge and another east down the pass road, the shrine and the Court out of sight until the ledge's end. Not placed: the shrine's phone box, the Halt's platform and the sawmill, which are the art task's, and the ticket's signpost and terrace wall, which the mockup gives no place. The prototype's four stray cells (one by the Hairpin, three by the hanging bridge's landing) are still reached: each is a cliff face she slides down, within the 3.5 m `MazeTest` allows a drop's face, and leads back to a Starwell. Unit tests 66 pass; self-test 766 checks headless in `en`, `ja` and `zh_TW` after the additions.
- **Review fixes (cloud):** a sprung plank now counts its give and fall only in play, so a pause or the items screen holds it where it creaks, and a recovery mid-fall puts it back for good; culled robots no longer hold the battle track; `render_cost.gd` keeps Mio from being struck while it samples and fails if the sample left play; the recovery buttons name no place (`Rest and recover`, `Rise again`), since `Retry()` returns her to the last Starwell she rested at, or to Hoshikawa's street before any. Unit tests 66 pass; self-test 767 checks headless in `en`, `ja` and `zh_TW` (new: a pause holds the creaking plank). After the leg 2 walk: 769 checks headless in `en`, `ja` and `zh_TW`, unit tests 66.
- **Leg 2 walked (owner's review):** the self-test now walks Mio with her own physics from the canyon over the weir, up the Mill ravine past its logs, by the sawmill, the kilns and the fields, down the field path into the gorge, up the back stair past its barrels to the Row, over the hanging bridge on a stringer while its rotten plank gives way beside her, down the terrace stair and over the trestle to the Halt, where TO BE CONTINUED shows; the rest there then re-arms both planks, the logs, the barrels and the rocks. It found the trestle's Halt end blocked: the Halt's floor ended 1.6 m short of the trestle, and the crest between it and the gorge stood 0.36 m above the deck at x 266.8, a wall she could not walk over (`MazeTest` crosses a deck as a link, so it could not see this). A short `Trestle foot` floor at the Halt's level now runs under the deck's first 3.6 m to the gorge's brink.
- **Not yet:** e2e passed in CI; the north half (HPA-701).

## The latter half is voiced — 2026-11-11

The 72 cast lines in `Prologue.Unrecorded` (Mio 29, Renji 21, Zero 14, Yui 8) were voiced through the ElevenLabs connector, `eleven_v4`, one take each on one flow, about 2,600 credits, with the cast's voices (Mio Yuki, Renji Sho, Zero Koume, Yui kano) and each line's `tts` where it has one. The cloud container cannot reach `elevenlabsusercontent.com`, so a Remote Control session on the Mac downloaded the signed `master_url`s and pushed the mp3s. `Prologue.Unrecorded` is now empty. Checked in the cloud: every file is MPEG layer III, 128 kbps, mono (the smallest 37 KB); the 72 `.import` files come from a headless Godot import; unit tests 60 pass; `build_voice.py --check` matches 207 lines; the self-test passes headless in `en`, `ja` and `zh_TW` (it now requires every cast beat to have its mp3). Not done: nobody has listened to the takes (the cloud has no speakers; proper nouns such as 星川 and KOMA are the likeliest misreadings), and no Metal run.

## KOMA-7 takes the village's asks — 2026-11-10

Hapadona changed KOMA-7's setting: Grandpa Tetsu approved long ago that it takes orders from the other villagers, and everyone knows it. In `KomaAsks` it now accepts Mio's request at once on that standing order, tells its keeper it will be out a night, and he answers from inside the house that it never needed his leave; KOMA-7 names the standing order on the first day too (`FirstMeeting.Haruka.3`). The scene keeps its nine beats and no cast line changed, so `Prologue.Unrecorded` stays at 72. Unit tests 60 pass, `build_voice.py --check` matches 207 lines, and the self-test passes its 743 checks headless in `en`, `ja` and `zh_TW` after a font rebuild. Not seen on screen.

## Mio picks her two — 2026-11-10

Hapadona asked for a dialogue in which Mio decides who to take before she reaches out to them. `PickTwo` plays as `HalfDone` ends: out of the workshop she tells Zero why Sota and why Yui, and Zero counts the four errands. Six cast lines join `Prologue.Unrecorded` (72). The self-test checks the scene follows Renji's (743 checks, passing in `en`, `ja` and `zh_TW`); unit tests 60 pass and `build_voice.py --check` matches 207 lines. Not seen on screen: the scene opens on a `face Mio` shot, unchecked under Metal.

## A third read, of the Chinese — 2026-11-10

Hapadona asked what 「沿著那條線回家」 meant: the Chinese used a bare 線 for the railway, for a wire and, in 「還在線上」, for what reads as "online". Twenty-three Chinese lines now name the thing (鐵路, 鐵軌, 電線) or drop a calque; Japanese and English are untouched, so no voice take changes. The reading list's speaker names, which had slipped a row when `Rockfall.8` was added, come from a fixed table now. Unit tests 60 pass and the headless self-test passes 742 checks in `en`, `ja` and `zh_TW`.

## A second read of the dialogue — 2026-11-10

A second pass at Hapadona's ask, this time for logic too. Renji's reminder listed KOMA and the rockfall as an errand that his scene never gave, so `HalfDone.11` now sends Mio to KOMA; `HalfDone.0` says something kept him up before he asks about the signals; Yui says she is coming as she hands over the crossbow (`Crossbow.5`); Mio, silent through the whole send-off, answers Renji in a new beat (`Rockfall.8`, the later beats and their stage keys moved down one; 66 lines unrecorded). `Gate.12` and `Homecoming.0` change in English and Chinese only, so `Gate.12`'s take stays. Three more Chinese lines are reworded. Unit tests 60 pass, `build_voice.py --check` passes (200 lines), and the headless self-test passes 742 checks in `en`, `ja` and `zh_TW`.

## A read for natural dialogue — 2026-11-10

Hapadona found Mio's reminder to Zero on the way out of her room awkward and asked for a read of the whole script. Six English lines changed, with their Japanese and Chinese: the reminder is gone (`Intro.17`), so Zero's next line opens "Wait, Mio." (`Intro.18`, its take removed; 65 lines unrecorded); Mio asks "how are the signals" (`HalfDone.1`); `Evening.5` no longer reads as her first hope in twelve years; two narration lines say Mio, not "you". Sixteen more Chinese lines are reworded only. The read also found that the last change had cut `Briefing.7` and `Homecoming.0` down to their final sentence in Japanese and Chinese, which the unit tests don't compare; both are restored. The history check now clicks Zero's last voiced waking line. Unit tests 60 pass, `build_voice.py --check` passes, and the headless self-test passes 742 checks in `en`, `ja` and `zh_TW`.

## Everyone knows Zero's name — 2026-11-08

Hapadona's next rule: Mio calls Zero by name anywhere, and everyone knows the name, only as the name of her terminal. The villagers' asks say "ask Zero", Mio's say "Zero, ..." (`Intro.17`'s take is removed for re-voicing; 64 lines unrecorded then). `PrologueTest.NobodyButMioCallsZeroByName` is removed; `ZeroAnswersOnlyMio` stays. Unit tests 60 pass; self-test below.

## Zero answers only Mio — 2026-11-08

Hapadona's new rule: Zero reacts only to Mio's questions, and the villagers know it and never talk to it directly. Everyone who asked the terminal now asks Mio, and she asks it: Yui at the gate and after her medicine lesson, Renji at the briefing, the homecoming and the second morning, Chiaki at the clinic, KOMA-7 and Sota at their first meetings.

- **Lines:** 13 cast lines changed or added (`Gate.3`–`.5`, `Briefing.7`–`.8`, `Homecoming.0`–`.1`, `HalfDone.1`, `Crossbow.1`, `FirstMeeting.KOMA-7.2`, `FirstMeeting.Sota.2`, `FirstMeeting.Yui.2`–`.3`), plus Chiaki's, KOMA-7's and Sota's silent lines. Zero's own lines are unchanged in Japanese, so their takes stay; only `Gate.6`'s English and Chinese say "her bag".
- **Voice files:** the 7 takes whose Japanese changed are removed and listed in `Prologue.Unrecorded` (63 in all now); the 11 unchanged takes after an added beat are renamed to their new keys and re-imported.
- **Test:** `PrologueTest.ZeroAnswersOnlyMio` fails on any Zero beat that follows someone other than Mio in a stretch with company.
- **Checks:** unit tests 61 pass; the self-test passes headless in `en`, `ja` and `zh_TW`, 742 checks each (its homecoming voice check now waits for the first recorded Mio line); `tools/build_voice.py --check` passes; the fonts were rebuilt.

## Second script review of the second and third day — 2026-11-08

A second external review of the latter half's script; its three points and two wording suggestions are applied. Every changed line is one of the unrecorded cast lines, so no take goes stale.

- **Platform two's departure signal.** A home signal held at red stops a train before the station, but the story needs it standing beside platform two, so the signal only the signal box's lever turns is now platform two's departure signal (`HalfDone.1`), and Renji says the train will then stop beside the platform (`HalfDone.3`). The homecoming's voiced "platform two shows it red" already fits.
- **The terminal's manifest.** Zero's answer to Chiaki first says the old freight system logs each load on the line by its category code (`Crossbow.1`), so a terminal on the old line can know the medicine box by box.
- **The way home.** Freight handcarts don't run on rails: Renji now names an old track trolley, and says the crawlers keep off the rails while a city train is on the line (`Evening.3`, `Evening.4`, a new beat; night now falls on `Evening.7`).
- **Wording.** Mio hopes the line carries something for them (`Evening.5`), and `RenjiReady.0`'s Japanese reads as one list.
- **Checks:** unit tests 60 pass; the self-test passes headless in `en`, `ja` and `zh_TW`, 742 checks each (cloud, Godot 4.6.2 mono); `tools/build_voice.py --check` passes; the fonts were rebuilt for the new characters. 50 cast lines are now unrecorded.

## Tripo props, batches 3-4 — 2026-11-08

- Unit tests: 60 pass (`dotnet test`, cloud).
- Self-test headless in the cloud (Linux, Godot 4.6.2 mono): `SELF_TEST_PASS` in English, Japanese and Traditional Chinese. Native Metal on the owner's Mac (graphical, engine-injected input): `SELF_TEST_PASS` in English, no errors, no `TEST_INPUT_RESTORE`.
- New checks: both bridges are the Tripo bridge with their pier feet in the ground (Hoshikawa 2.05 m, Cedar 0.38 m) and rails 1.66 m over the deck; every batch 3-4 model is placed, textured and brightened (shrine 1, torii 1, bridge 2, ishigaki 24, festival_mast 2, street_lamp 29, laundry 1, woodpile 1, tea_bench 2, chochin 2, tomato 6, village_bench 4, village_barrel 10); the Blender lamp, bench, barrel and plank props are gone from the bake.
- `render_cost.gd` under Metal, main → this branch: (0, 0.1, 31) 726 → 758 draws, 3.02 M → 3.47 M primitives; (0, 0.1, 16) 724 → 730, 2.82 M → 3.05 M; (-3, 2.5, 58) 808 → 860, 3.00 M → 3.43 M. The models are unmerged, so each instance in view is a draw.
- Placement was judged on software-Vulkan captures in the cloud (shapes only) and Metal captures of the square, shrine approach, terrace, river and overview on the Mac. The street lamps no longer glow: the Blender lamp's lit paper colour went with it.

## Before setting out: the second and third day — 2026-11-07

Hapadona approved the Notion plan 序章後半：出發之前 and asked for one more save point, in the northern village. After the homecoming the prologue goes on for two more days on the existing maps. A title card over black opens the second morning in Mio's room; at the workshop Renji learns from her terminal that Hoshikawa Station's home signal answers only to its own signal box's lever and sends her to find two companions. Four errands follow in any order, counted on the objective, whose marker points at the nearest left: Sota joins (his recruiting replaces his first meeting), Mio mends Yui's crossbow at the clinic while Chiaki teaches Yui the medicines and refills Mio's remedies, KOMA-7 sets out only on its keeper's word (Grandpa Tetsu, heard from inside the house with no portrait), and Mio mends Renji's telephone in her room, which her own door now takes her back to. At evening Renji takes the telephone and goes up to the rockfall with KOMA-7; at home Mio talks with Zero into the night and wakes on the third day's card. At the rockfall Renji, KOMA-7, Sota and Yui are waiting; the barrier and the boulders are cleared under a moment's black (KOMA-7 has no lifting clip yet), the sign keeps only its way east, and the station road east runs out where the next map will begin. Komorebi's well is a second Starwell. The homecoming no longer says the prologue is complete, and Renji's rest line is gone with its voice file.

- **Unit tests:** 60 pass. New: `DayCardsAreNarrationThatOpenTheirScenes`, `OffstageSpeakersHaveNoPortraitAndDoSpeak`; `NightFallsOnTheNarrationThatSaysSo` and `NobodyButMioCallsZeroByName` now read `Prologue.Nightfall`, so the second evening and night are checked too.
- **Self-test:** 740 checks pass headless in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono, rebased on main). New checks walk the whole second and third day: the card holds the black and is shown whole and silent, Renji's news, each errand and the count, the nearest-errand marker, Grandpa Tetsu silent and unseen, the door home, the telephone taken, the evening's night on its last line, Renji and KOMA-7 at the rockfall, the second night, Sota and Yui moved, standable talk spots for all four at the rockfall, the rockfall cleared with its colliders off and its sign down to "E · STATION", KOMA-7 home, Mio standing where the barrier stood and at the road's end, and a restart putting everyone and the rockfall back. Both Starwells are lit and open the same screen. The fonts were re-cut (`tools/build_fonts.py`) for the new lines' characters.
- **Not yet:** the 49 new cast lines are unvoiced (`Prologue.Unrecorded`), waiting for the owner to read them; no Metal run; e2e left to CI.

## The contact audit, every frame — 2026-11-07

The pull request's review found `self_contact.py`'s report measured `len(frames) // 12` apart, about 13 frames of each clip, so a hand through the body for one or two frames (the flicker the tool exists to stop) could pass its `--max` gate. The notes below claimed `--max=30` passed for Yui and Mio; that was true of the sampled frames only.
- **Changed:** the report measures every frame of every clip it is given. All of Yui's, Renji's and the robot's clips take under a minute each; Mio's 21 take about two.
- **Found:** Yui's folded-arms hold peaked at 35 vertices, over the gate (24 at the frames the old report sampled; 32 by an earlier per-frame script, whose evaluation differs from the tool's by a few vertices at the margin).
  - The breathing sway pressed her right hand into her left sleeve. Without `clear()` the same hold measures 13 on that hand.
  - `clear()` is what made it worse. It solves one arm after the other, so turning the left arm out of the body put its forearm into the right hand the right arm had just cleared.
  - Not fixed in `clear()`: a second sweep would change every clip's keys again for one pose that rests a hand on the other arm. The pose is kept clear by its own key, and `clear()`'s docstring says so.
- **Fixed:** the folded pose's right wrist is 1.5 cm further from the sleeve (`FOLD`), and Yui's clips are rekeyed (`cast_clips.py --model=yui --swap`). The hold now peaks at 11 on the left hand and 5 on the right. The pose looks the same; the hand sits less deep in the sleeve.
- **Measured, every frame, and passing `--max=30`:**
  - Yui 16 or under (the reading hold's hands against each other), Renji 15, the robot 9.
  - Mio's idle, walk, run, jump, guard, stagger, death, stand, terminal, rise and sit 13 or under. Her two seated terminal clips are 13 and 20, keyed by hand (the seated hold's left hand against her ribs).
- **Not under the gate, so Mio's check names her clips (`--clips=`):**
  - The roll: 144 on one frame.
  - Sleep and wake, under the quilt the cloth solver lays over them.
  - The combat clips, where her left fist holds the hilt: the third slash 42, Resonance Cut 68 counting the fist against the sword.
- **Self-test:** 700 checks pass headless in `en`, `ja` and `zh_TW`; unit 58 and e2e 4 pass.

## Review of PR 36 — 2026-11-07

CodeRabbit raised two findings and a nitpick on the pull request; Codex found nothing. All three CI jobs passed, and each finding was checked against the code before acting.
- **`hand_weights.unbind`'s fallback never worked (valid, latent):**
  - `clean`, the vertices the hands never touched, was found after the far vertices' hand weights were zeroed. Every one of them then counted as clean and was its own nearest, so a vertex left with a sliver of weight kept it renormalised to 100%, and one weighted only to the hands divided zero by zero into NaN.
  - Found before the zeroing now. A synthetic case reproduces it: the old code gives a NaN row and a 3% sliver pinned to 100%; the fix gives both vertices a clean neighbour's weights.
  - **No effect on Mio:** of her 7,005 unbound vertices none reaches the fallback, and the old and the fixed code write byte-identical GLBs from the same source, so the committed model is unchanged.
- **`unbind_blender` rewrote every vertex's every group (valid, performance):** it now writes only the rows `unbind` changed. In Blender on Mio's model every one of her 30,578 vertices' weights is identical either way (largest difference 0.0), and the import step takes 0.7 s instead of 1.9 s.
- **A scene begun mid-action left Mio standing (valid):**
  - E in the middle of a swing, roll, cast, stagger or remedy started a scene. `Gather()` stood her at ease while her timers paused with the game, so the swing resumed after the scene with her standing. `main` didn't have this to the same degree, since `Gather()` didn't touch her animation until the dialogue-stance change in this PR.
  - E is now ignored until she is free (`Player.Free`, the condition her clip selection already used). The self-test sends E mid-swing, expects no scene, and expects E to work once the swing is over. With the gate removed, that check fails.
- **Skipped:** CodeRabbit's docstring-coverage warning (54.55% against 80% on the touched functions). It is advisory, and the tools' comments say why, not what.
- **Self-test:** 700 checks pass headless in `en`, `ja` and `zh_TW`; unit 58 and e2e 4 pass; `check_mio_export.py` passes.

## Mio's combat clips out of her body — 2026-11-06

Hapadona agreed to rechoreograph the swings the last pass left alone. The same per-frame count of each forearm and hand, and the blade, against the rest of her body ran on `tools/mio_combat.py`'s clips as keyed, about seven seconds a run, while the keys were tuned.
- **Found:**
  - Her left hand jumped onto the hilt in a single frame and hung open beside it, its fingers through her right fist.
  - In Resonance Cut it jumped there mid-spin, while the sword was still out to her right, so her left forearm swept across her chest and through her right arm (343 vertices inside).
  - The third slash's windup and Resonance Cut's raise held her hands just over and behind her head: her forearms lay in the top of her hair (178 and 116).
  - The stance's left hand sat on her thigh, which the first two cuts' follow-throughs and Resonance Cut's end raised into it (43, 100, 119).
- **Changed:**
  - A `grip` channel replaces the jump: it eases the left hand onto the hilt and off again. Held, the hand is a fist mirroring the right one across the sword's plane, a fist's width down the hilt, its fingers mirroring the right grip's. The rig's left and right rests differ by up to 15 degrees, so the mirror is read off them (`Rig.flip()`).
  - During the spin the left hand is held out to her left, and after each two-handed cut it lets go outward instead of sliding back through her.
  - The windup and the raise go up before her face. Raised hands bring the elbows forward; without that, the first cut's windup put the blade 69 vertices into her forearm.
  - The stance's left hand is a few centimetres further out.
  - Timing, lunges, link poses' times and trail windows are unchanged.
- **Measured, every frame:**
  - Not counting her two hands touching on the hilt: attack1 15, attack2 7, attack3 12, Resonance Cut 57 (the forearms meeting at the low two-handed grip).
  - Counting them: attack3 42, and in Resonance Cut 57, with the hilt 71 into her left fist where it closes round the pommel.
  - The blade still lies against her right forearm in the stance (27, as before).
  - The committed clips match the keyer exactly. `check_mio_export.py` passes; contact sheets are in `artifacts/mio-combat/`.
- **Self-test:** 698 checks pass headless in `en`, `ja` and `zh_TW`; unit 57 and e2e 4 pass.
- **Not yet:** no Metal run. The importer's change ran only on the committed model.

## The rest of the cast's self-contact — 2026-11-06

Hapadona asked whether the satchel and Yui's hands were the only such places. A per-frame audit of every clip of every model (each forearm and hand, each shin and foot, and Mio's sword against the rest of the body) found more.
- **Clean:** Chiyo, KOMA-7, Sota, Naomi, Toma and the shared villager in every clip. No leg passes through a leg anywhere.
- **Found:**
  - Mio's sword: her run swung the blade through her thighs on 16 of its 31 frames (132 vertices inside at worst), her stagger on one (135), her jump on two (29). Her death's held end lies on it through her right thigh (241, with her right forearm 187 inside the thigh).
  - Her eye rub in the waking scene buried the fist in her cheek (171 vertices inside the head). Sitting under the cover, her terminal came up through her thigh and pouch (331).
  - The patrol robot's staggered sag and kneeling death held its arm armour inside its thigh armour (586 and 520), and its run swung the arm through the raised thigh (430).
- **Fixed:**
  - `tools/self_contact.py` counts the blade against all of Mio's body but the gripping hand and turns her wrist out of it.
  - Each turn now eases in and out over three frames either side. Solved one frame at a time, a run frame's 16-degree wrist turn had flicked the blade for a single frame. A frame keeps its own turn where a neighbour's would leave more inside.
  - `--fix` reran it on Mio's idle, walk, guard and jump, starting from their uncleared clips, and on run, stagger and death (`import_tripo_mio.py` now clears all seven).
  - `cast_clips.py --swap` rekeyed every cast clip of Mio, Yui and Renji.
  - The eye rub's fist now sits at her eye (`RUB`), and her seated terminal comes up over her thigh (`RAISE_SAT`). Both clips play under the futon's cover, so they are keyed by hand.
  - `patrol_clips.key()` clears the robot's arms when given its body, and `--fix=run,stagger,death` did so on the committed GLB. A 4–10 degree turn was enough.
- **Measured, every frame:**
  - Mio's run, stagger, jump and death have 8 or fewer vertices inside on either arm and on the sword.
  - The eye rub has 13 inside at worst, the knuckles against her brow, and her seated terminal 14.
  - Her other clips are 11 or under; `self_contact.py --max=30` passed for Mio and Yui, but it measured only 13 frames a clip: Yui's folded hold was 35 at a frame it skipped (see the every-frame audit above).
  - Yui's clips are 32 or under by a separate every-frame script (her right hand resting on her folded left sleeve), Renji's 15, and the robot's 9.
  - `check_mio_export.py` passes. Before-and-after sheets are in `artifacts/self-contact/`.
- **Self-test:** 698 checks pass headless in `en`, `ja` and `zh_TW`; unit 57 and e2e 4 pass.
- **Left alone:**
  - Mio's combat clips: attack3's overhead windup puts both arms through the side hair for about 11 frames, Resonance Cut's two-handed grip crosses the forearms (346 on one frame), and attack1's and attack2's links put 42–94 into a thigh for a frame or two. Her left hand holds the hilt there, so turning an arm would pull it off; fixing them means rechoreographing `mio_combat.py`.
  - The roll: 146 on a single frame.
  - Her arms lying under the quilt in `sleep` and the start of `wake` (146, hidden by the cover the cloth solver laid over that pose).
- **Not yet:** no Metal run. The importers' new steps ran only on the committed models.

## Hands out of the body — 2026-11-06

Hapadona saw Mio's hand go through her satchel and Yui's two hands through each other. Godot skins a mesh without self-collision, so only the clips can keep a hand out. `tools/self_contact.py` counts the hand and forearm vertices of each side lying inside the rest of the body: the nearest triangle within 3.5 cm faces away. At first it searched 10 cm, which flagged a cuff near the satchel's far panel as inside, so it was narrowed.
- **Found:**
  - Mio's idle, walk, guard and jump put up to 311 vertices of her left forearm inside the satchel, and her dialogue stance 149.
  - Last round's relaxed stance pushed Yui's hip into her left arm (about 900 vertices) in every gesture; Renji had the same.
  - Yui's folded forearms passed through each other and the chest (244 at worst), and her reading hands overlapped (about 200).
- **Fixed:**
  - The relaxed stance hangs the arms clear of the hips; Mio's dialogue stance turns her left upper arm out past the satchel.
  - Folded arms were rebuilt from measurements (jacket front about 10 cm forward of the spine, sleeves 5 cm in radius): the left forearm crosses low and forward, the right a sleeve's thickness above it, the right hand curls over the left upper arm and the left fist tucks under the right elbow.
  - Reading holds the hands apart.
  - `clear()` turns the upper arm out of whatever is left, frame by frame; `cast_clips.py` runs it on every cast clip but the five under the futon's cover. `--fix` ran it on Mio's committed idle, walk, guard and jump (12–16 degrees at most, timing unchanged).
- **Measured (13 frames a clip; the every-frame figures are in the 2026-11-07 entry above):** Mio's idle 11, walk 11, guard 11, jump 13, dialogue stance 8 and terminal 7; every Yui clip 29 or under, folded arms 9 and 29 (the right hand resting on the left sleeve); every Renji clip 16 or under. Every other Mio clip is unchanged to the value; `check_mio_export.py` passes.
- **Self-test:** 698 checks pass headless in `en`, `ja` and `zh_TW`; unit 57 and e2e 4 pass.
- **Not yet:** no Metal run. The importers' new step ran only on the committed models, since the sources are on the Mac. Mio's combat swings, roll and death still pass a forearm through the satchel or her head for a few frames (`attack3` 179 at worst); they were left alone, since her left hand is placed on the hilt in some of them.

## Mio's and Yui's hands — 2026-11-05

Hapadona found the hands still messy. Close-ups of both models' hands, at rest and in every dialogue clip, showed three faults:
- **Finger curls:** `patrol_clips.Rig` curls a finger about the bone crossed with straight down, an axis that vanishes for a finger hanging down: measured 70–160° off the knuckle line at the first knuckles, so a big curl swung fingers sideways or backward into claws (Yui's point and folded arms, Mio's terminal hand).
- **Thumbs:** they were never posed.
- **Texture:** the bake left dark fingertips, black slivers between Mio's fingers and reddish smears on Yui's palms.

A fourth fault was in the rig itself. Tripo bound about 2,500 vertices of each of Mio's thighs and coat panels, 8–44 cm from her hands, a third of their weight to the last joint of the pinky: bending that joint alone moved 2,640 of them by up to 16 cm, and they were the dark shards that tore off her coat beside her hips whenever her hands moved.

- **Fixed:**
  - `tools/cast_clips.py` curls each finger joint toward the palm, about its length crossed with the palm's direction, read off the rest pose's finger bend.
  - It tucks each thumb by a per-pose amount and has retuned the curls; Mio's sword wrist is straight in `stand`, the blade lowered by the arm and elbow instead.
  - `tools/hand_weights.py` dropped hand-bone weight from 7,005 of Mio's vertices beyond 7 cm of her hands (hand vertices are all within 5 cm, nothing lies between 5 and 8 cm). After it, bending the pinky moves only the six vertices of its tip.
  - `face_paint.repaint_hands()` repainted both characters' hand skin.
- **Measured:** `check_mio_export.py` now also fails on any vertex bound to a hand from beyond 7 cm (0 now, 7,005 on the previous commit's model); every other clip of `mio.glb` is unchanged to the value; the face repaint reproduces its earlier texel counts exactly. Yui's and Renji's skin weights have no hand weight beyond 5 cm of a hand and were left as they were.
- **Self-test:** 698 checks pass headless in `en`, `ja` and `zh_TW`; unit 57 and e2e 4 pass.
- **Captures:** Blender workbench close-ups of every hand pose before and after, lit and unlit; Mio's thighs and coat in her terminal, attack, idle and stand before and after the weight fix; `tools/review_dialogue.gd` under xvfb and lavapipe.
- **Not yet:** no Metal run. The importers' new steps (`unbind_blender()` in Mio's, the hand repaint in Yui's) ran only on the committed models, since the sources are on the Mac. The fingertips still shade darker than the hand where they hang down away from the light; that is lighting on Tripo's low-poly tips, not texture.

## Posture review of Yui and Mio — 2026-11-03

Hapadona asked for their posture to be reviewed again. Yui stood in the rig's rest pose under every clip: knees locked, feet parallel at the rest width, weight even, arms out in a slight A, and her gestures moved only her arms. Mio's terminal stood in that same rest stance while her Tripo idle stands with her feet 10 cm apart, the right turned out on its ball, so every cue between them (six in the waking scene alone) slid her feet, and in conversation she held her sword out level. `tools/cast_clips.py` now plants feet by leg IK (`Step`) with the hips riding as high as the weight-bearing leg reaches (`Weight`); Yui and Renji stand at ease (`STAND`: weight on the left leg, the right knee eased, feet closer and turned out, arms close) and gesture from it, and Mio has `stand`, her idle's own feet measured off its first frame with the sword lowered, which `Game.Gather()` starts every scene with and the stage cues in place of her idle; her terminal and the end of her rise share it.

- **Measured:** Mio's `stand` and `terminal_hold` put her ankles where her idle's first frame does, to the millimetre, her hips within 1 mm and her toes within 2°; Yui's feet don't move between `idle` and `give_hold`; Yui's standing knee bends 5°, the free one 27°. Every other clip in `mio.glb` and Yui's walk and run are unchanged to the value.
- **Self-test:** **698 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container), a new one among them: every staged act names a clip its actor has. Yui's and Renji's idles still hold their hips and feet fixed. Unit 57 and e2e 4 pass. `check_mio_export.py`: 21 clips.
- **Captures:** Blender workbench renders of the shipped clips from the committed GLBs, front, side and three-quarter, before and after; `tools/review_dialogue.gd` under xvfb and lavapipe.
- **Not yet:** no Metal run; the importers' new leg IK ran only on the committed models (the sources are on the Mac); the blade's clearance from Mio's leg in `stand` was judged on renders, not by a collision check.

## Mio's and Yui's faces and dialogue acting — 2026-11-03

Hapadona found the front of Mio's and Yui's heads still messy and their dialogue acting puppet-like, the hands most. Tripo's bake had painted hair strands across their brows, eyelids, forehead and temples and skin along the edges of their bangs; `tools/face_paint.py` repaints both maps by geometry (see CLAUDE.md), and `tools/cast_clips.py` now flows its keys through a spline with each joint trailing its parent, places gesturing hands by IK, spreads the fingers and holds every gesture in a breathing `_hold` loop that `ActorVisual` queues.

- **Self-test:** **697 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container), Yui's and Renji's four-second idles among them (looping, animating the chest, hips and feet fixed). Unit tests 57 pass, e2e 4 pass. `check_mio_export.py`: 65 bones, 20 clips, 47,980 triangles, texture bytes matching `assets/art`.
- **Models:** the clips were swapped into the committed GLBs (`cast_clips.py --swap`); every other clip in `mio.glb` is unchanged to the value, and a Blender import and export of these GLBs moves no rest transform or clip by more than 8e-6. `face_paint.repaint_blend()`, the importer's path, reproduces the committed Yui map pixel for pixel from Tripo's.
- **Captures:** Blender workbench renders of both heads from the front, at ±30–35° and from the back before and after; contact sheets of every cast clip; `tools/review_dialogue.gd` under xvfb and lavapipe in English: Yui's wave, the letter held out palm up, her folded arms, Mio lifting the terminal on the futon and standing, and Yui's face in the briefing, with no skin in her bangs and no strands on her forehead.
- **Not yet:** no Metal run; the sources live on the Mac, so the importers' new steps (Yui's repaint, Mio's committed map, the IK solver) ran only on the committed models here; Renji's gestures share the new clips and were checked on contact sheets only.
## Only Mio says Zero's name — 2026-11-03

Hapadona found Yui calling Zero by name: nobody knows it but Mio and Chiyo, and Mio and Zero don't know that Chiyo does. Four lines broke it. Yui greeted and quizzed Zero by name at the gate (`Gate.3`, now "little terminal", 端末ちゃん, 小終端機; `Gate.5`) and at the clinic (`FirstMeeting.Yui.2`), and Mio called it Zero in front of KOMA-7 (`FirstMeeting.KOMA-7.4`, now sending KOMA back to its tomatoes). Renji, Sota and Yui now fight as well as Mio and guard the villages beside their trades, so Renji's last briefing line (`Briefing.13`) says he and Sota will keep watch over the village instead of telling Mio not to get surrounded, which his reminder still does. The glossary no longer has KOMA-7 call Zero "Unit Zero"; the README, the voice brief and CLAUDE.md state the rule. `tools/build_fonts.py` rebuilt the four subset fonts for 世, 張 and 顧.

- **Unit tests:** 58 pass, among them `PrologueTest.NobodyButMioCallsZeroByName`: no speaker but Mio or Zero names Zero (English, ゼロ, 零 but not 零件), and they only where nobody else speaks in that stretch (the homecoming splits at nightfall). It fails on the old lines. `build_voice.py --check`: 114 lines match.
- **Self-test:** 697 checks pass headless in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono); the closing glyph check finds the three new characters in the rebuilt fonts, and the five lines without a take pass as `Unrecorded`.
- **Not yet:** no Metal run, and nobody has listened to the five new takes.
- **Voice:** the five lines were re-voiced through the ElevenLabs connector with the cast's voices (Yui kano, Mio Yuki, Renji Sho), `eleven_v4`, one take each, 239 credits; Yui's `tts` spells 端末ちゃん as たんまつちゃん. The cloud container and the desktop VM can't reach elevenlabsusercontent.com, so the takes were downloaded on the Mac and pushed as their own commit; each is an ID3 mp3 of 92–173 KB. None was auditioned. `Prologue.Unrecorded` is empty again.

## Dialogue fast-forward and history — 2026-11-03

Hapadona asked for dialogue fast-forward and a dialogue history. Holding Ctrl (the new `skip` input action) runs a scene on: each line shows whole for `Game.FastBeat` (0.08 s), the first at once, and no voice starts while it is held, so the line that was speaking is cut. L or the mouse wheel opens `GameMode.History` over the scene: a lacquered panel of `Game.Log`, every line shown since the prologue began (kept in English with its scene and beat and translated as it is drawn, cleared by `Restart()`, at most 300), newest at the bottom, each speaker's face on a small crest beside their name, narration without one, a hairline where a scene began. Up/down, W/S or the wheel scroll it a line at a time; L or Esc closes it to the same line. The scene stops typing, its animations freeze and its voice pauses underneath. The dialogue box shows the four keys as keycaps (E next, L history, CTRL fast-forward, Esc skip). Asked the same day, the history also replays the cast's voices: each logged line keeps its voice file, a voiced line shows a play mark (ringed and lit while it plays), the bottom line sits on a card and E or Enter replays it, and a click replays any line shown; the replay has its own player on the Voice bus, so the scene's paused line resumes where it was, and closing the history stops it. After review: letting go of Ctrl voices the line fast-forward stopped on, and the history holds the scene's camera and the cover's tween as well as its clips and voice. One new ui string, `History` (会話記録, 對話記錄), whose characters the font subsets already had. `Hud.Wrap()` now caches per text, since the history wraps many lines a frame.

- **Self-test:** **697 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container): the history holds the waking scene's lines and the one on screen, L and the wheel open it, the line stops typing and the voice pauses, keys and wheel scroll and clamp, E replays Renji's line at the bottom while the scene's voice stays paused, a click replays Zero's from the waking scene, a silent resident's line has nothing to replay, L and Esc close it without ending the scene and stop the replay, held CTRL cuts Renji's voice at once, letting go voices Yui's line it stopped on, the camera holds its glide to Yui while the history is open (this check fails with the fix taken out) and carries on when it closes, and the rest of the briefing runs out unvoiced with every line logged, and a restart starts a fresh history. Unit tests 57 pass.
- **Captures:** a throwaway capture script under xvfb and lavapipe in English, Japanese and Traditional Chinese: the keycap row, the history at its newest and scrolled back.
- **Not yet:** no Metal run, nothing heard on speakers, no gamepad bindings (the game has none yet; `skip` is an input action so the gamepad pass only adds an event).

## Dialogue box and Starwell screen: Codex art and icons — 2026-11-01

Hapadona found the lacquer version still too plain and asked for more image art and less text; she also saw the speaker's crest covering the first characters of a line. Codex made six images on her Mac (`assets/art/ui/ui-art-generation.md`, second section): the Starwell at night, an urushi lacquer surface, a gold maki-e corner, a gold crest ring, a divider and a sheet of sixteen icons. The dialogue box is now that lacquer with the maki-e on two corners and the face inside the gold ring, the role an icon on the name ribbon; the Starwell screen is the painting, the cards over its darkened right side, with stat, level, raise and buy icons in place of the words Vitality, Stamina, Attack, Defense, Level, Trade, Raise and Buy, whose ui keys are gone.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container); the Starwell checks find the icon buttons by name. Unit tests 57 pass.
- **Captures:** `tools/review_ui_mock.gd` under xvfb and lavapipe, in English and Japanese: the crest's ring clears the first line in every captured scene.
- **Not yet:** no Metal run; the art was judged under software Vulkan only.

## Dialogue box and Starwell screen: lacquer and stardust — 2026-11-01

Hapadona found the dialogue box and the save point's screen too plain: both were the same flat ink panel over an already darkened scene. Three directions were mocked in HTML over real captures (washi and ink, lacquer and stardust, sensory-link glass) and she picked lacquer and stardust. The dialogue box is now a chamfered panel with a gold rim brightest at its middle, a sheen across its top, a hairline inside and a diamond in each corner; the speaker's name and role sit on a gold ribbon off its top-left corner behind a crest holding their face (the same circle crop as the vitals, centred by a per-portrait table; Zero's crest holds its link emblem), and a few grains of stardust drift and twinkle off the ribbon's end; narration keeps the panel alone, and the next-line cue is a four-pointed star. The Starwell screen is the same panel, larger, behind a radial vignette: the title in gold over a rule with a star, the purse glowing, a card per stat with its short name, name and value large and the next value beside it, and a card per priced item with its icon in a gold ring; the Raise and Buy buttons sit in the cards' corners, and a focused button now shows a 2 px gold border. No image was added and no string changed, so the translation tables and the fixed-width checks are untouched.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container). Unit tests 57 pass.
- **Captures:** `tools/review_ui_mock.gd` under xvfb and lavapipe (each view with and without the HUD, which also fed the mockups) into `artifacts/ui-mock/`: Yui at the gate, Zero in the room, Renji's briefing, Chiyo's narration, Mio's reply at the gate and the Starwell screen, in English and Japanese, inspected by eye: the ribbon sizes itself to the name and role, every face sits in its crest, the four stat cards and the trade card hold their text, the focused Raise is outlined.
- **Not yet:** no Metal run; the gold rim's gradient and the vignette were judged under software Vulkan only.

## Dialogue consistency pass — 2026-11-01

A read through the whole prologue for logic against the new canon found six lines to fix. Renji's last briefing line called Mio's terminal "the only line we have into the city", which told the player he knows it reaches the city; it is now "the only ear we have on that line". Mio's waking line and Chiaki's said the clinic's shelves were empty while everyone else counts a week of medicine; they now run low and are nearly bare. KOMA-7 no longer introduces itself to Mio, who has always lived here, and her line in Haruka's scene teases it instead of learning why the patrols can't order it. Zero's homecoming line moves from the city station's "platform four" to its loading platform, so it is not confused with Hoshikawa's platform two. A second review the same day found the rest. Renji's briefing and reminder named three patrols however many were left, and the open road lets Mio clear some or all of them first; the briefing now says Yui saw patrols and has Zero count the ones still polling the relay, and the reminder says patrols are still there. Chiaki no longer asks after the train, which she may not have heard of yet. Yui, whom Mio can outrun, says they made it instead of that she won. Zero's homecoming line names the city's freight terminal, not "the station". The README's route and the glossary lost the last of the old canon (Renji's message, the evacuation route, KOMA-7 calling Zero a care unit). The eight voiced lines the two passes changed (Intro.16, Briefing.1, Briefing.7, Briefing.8, Briefing.13, RenjiReminder.0, FirstMeeting.Haruka.4, Homecoming.9) lost their takes and were then voiced the same way (one take each, about 400 credits), so `Prologue.Unrecorded` is empty again.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW`; the voice-file check covers all 82 of the cast's lines. Unit tests 57, e2e 4 and `build_voice.py --check` (114 lines) pass.
- **Not yet:** nobody has listened to the new takes.

## Voice for the rewritten lines — 2026-11-01

The 27 cast lines that the secret-Zero rewrite changed (`Prologue.Unrecorded`, now empty) were voiced through the ElevenLabs connector with the cast's voices (Mio Yuki, Zero Koume, Yui kano, Renji Sho), `eleven_v4`, one take each, about 1,145 credits. Each download was checked for completion and its key; none was auditioned.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW`; the voice-file check now covers the cast's 82 recorded lines (55 before). Unit tests 57, e2e 4 and `build_voice.py --check` (114 lines) pass.
- **Not yet:** nobody has listened to the new takes, in the game or on their own.

## Zero kept a secret, and a first hint about Sota — 2026-11-01

Hapadona pointed out that Mio has always lived in Hoshikawa, so nobody there should meet Zero for the first time; everyone knows the voice on her wrist, but Mio slides away whenever someone asks, and nobody, Renji included (her pick), knows it is a robot in the city. The gate scene now has Zero greet Yui as an old friend and Mio pass the terminal off as an old line terminal that talks too much; she tells Renji the train's news came over the old wires; Renji's rest line, the homecoming, Chiyo's and KOMA-7's first meetings lose every line that said Zero is in the city. Sota, the city AI's spy, gets his first hint: he asks who is on the other end of the terminal and wants to hear first when the train is due, and at the homecoming Zero sees one signal by the village go dark for a moment. Seventeen lines changed or were added (three new Sota beats at the end of his first meeting, so no key shifted), with their Japanese and Chinese; ten stale takes were removed and the eleven rewritten cast lines are in `Prologue.Unrecorded` until they are voiced. `tools/build_fonts.py` rebuilt the four subset fonts for two new kanji (拾, 逃).

A second round the same day: Zero never speaks first when anyone but Mio is there. Mio calls him an AI terminal that only answers queries and reminds him on her way out of the room, so at the gate Yui asks him what is in her bag, at the briefing and the homecoming Renji asks him about the patrols and the signals, and KOMA-7 and Sota query him; he answers in polite terminal Japanese. Yui's clinic meeting has Mio ask the question Zero used to, and the homecoming's narration sends Mio home alone before Zero talks about the lanterns. The train now carries rice, dried fish and tins as well as medicine and runs through Hoshikawa Station on platform two; Renji takes only the medicine and leaves the food for people who need it more. Two beats were added (KOMA-7's and Yui's first meetings end one later), 15 more stale takes were removed, and `Prologue.Unrecorded` now lists the 27 cast lines the two rounds changed. The fonts were rebuilt again for the new characters.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW`; the voice-file check covers the cast's 55 recorded lines. Unit tests 57, e2e 4 and `build_voice.py --check` (114 lines) pass.
- **Not yet:** the 27 rewritten cast lines have no voice, and nobody has read the new lines in the game.

## Yui's and Renji's Japanese voices — 2026-11-01

Yui and Renji joined Mio and Zero in the voice cast: `Prologue.Cast` names the four voiced speakers, and every other speaker stays silent. Yui speaks with kano and Renji with Sho, the owner's picks; her three audition takes went in unchanged and the other 24 lines were rendered through the ElevenLabs connector (`eleven_v4`, one take each). Each download was checked for an MPEG header and its key.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW`. The voice-file check now covers the cast's 80 lines (52 before), Renji opens the briefing on `Renji/Briefing.0.mp3` where he used to stay silent, and Chiyo, outside the cast, still speaks without a voice. Unit tests 57 (the voice test now fails on a voice folder for anyone outside the cast), e2e 4 and `build_voice.py --check` (109 lines) pass.
- **Not yet:** nobody has heard Yui's or Renji's lines in the game or on speakers, Sho was never auditioned on these lines, and there is no Metal run.

## Review fixes on the opening — 2026-11-01

Hapadona's review of PR #29 found two faults. Skipping the waking scene before Mio's rise left her cover in its sleeping shape, so the scene's end now lays it folded and stops any tween still running. `view.gdshader` blended its sky with `smoothstep(0.03, -0.03, …)`, whose reversed edges are undefined in GLSL, so it is now `1.0 - smoothstep(-0.03, 0.03, …)`.

- **Self-test:** **679 checks pass headless** in `en`, `ja` and `zh_TW`. New: after a restart, skipping the waking scene at its first line leaves the cover folded. The check failed before the fix. Unit tests 57 and e2e 4 pass.
- **Not yet:** the shader change is unseen under Metal.

## Japanese voice for the longer opening — 2026-11-01

The 31 Mio and Zero lines the longer opening wrote or changed (`Prologue.Unrecorded`, now empty) were voiced through the ElevenLabs connector: Mio's fourteen with Yuki, Zero's seventeen with Koume, `eleven_v4`, one take each, about 958 credits. Each download was checked for an MPEG header and a length over half a second; nothing was auditioned or picked.

- **Self-test:** passes headless in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). All 52 Mio and Zero lines outside `Prologue.Unvoiced` now load their mp3 (21 before), and the waking scene opens on Zero's voice rather than silence. Unit tests 57, e2e 4 and `build_voice.py --check` (109 lines) pass.
- **Not yet:** nobody has heard the new takes, in the game or on speakers, and there is no Metal run.

## The waking scene's ending, Zero's setting and the garden under the engawa — 2026-11-01

The owner found the waking scene's end abrupt, the house floating in the sky from the engawa, and Zero described wrongly: it is a caring robot in the city whose knowledge the city limits to what its work needs, not the railway's AI. The scene now ends with Mio deciding to take the news to Renji, Zero minding her missed meal and her "Let's go"; the scene camera swings round her over 1.6 s to the follow camera, facing the door, instead of cutting; Zero packed the medicine onto the train rather than reading a timetable (Intro.9–19, Briefing.2, RenjiRest.0, KOMA-7's lines, both translations, the glossary). The house stands on posts and stones over a lawn with a step, stepping stones, an eave, hedged sides and a terrace's stone edge, past which the painted paddies lie.

- **Self-test:** **678 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New: the follow camera takes over after the waking scene looking at the door; the garden, underfloor and terrace edge exist. The per-frame camera measurement now covers the swing back (largest step 0.05 m, turn 3.9° a frame). The CJK font subsets were rebuilt for the new characters. Unit tests 57, e2e 4 and `build_voice.py --check` (109 lines) pass.
- **Captures:** the engawa and the staged shoji shots before and after, and the swing back frame by frame, under xvfb and software Vulkan. Shapes and placement only.
- **Not yet:** no Metal run; Intro.17–19 and KOMA-7.3 are new unrecorded lines (31 in all), and KOMA-7.3's old take was removed.

## Tripo props in Mio's room — 2026-10-31

The owner made the telephone, the tools, the wire spool and screw tin, and the desk lamp in Tripo Studio and sent them to Blender on her Mac. They were saved from her Blender session there, imported static and pushed. In the cloud, `World.Room()` now places them where the boxes stood.

- **Self-test:** **676 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono); no check named the boxes. Unit tests 57 and e2e 4 pass.
- **Captures:** before and after, under xvfb and software Vulkan, from five fixed cameras with the HUD hidden and the staged shots. Shapes and placement only.
- **Not yet:** no Metal run.

## Blender bedding in Mio's room — 2026-10-31

The owner found the futon, pillow, quilt and the clutter on the floor primitive, and chose to have the bedding made in Blender here while she makes the telephone and tools in Tripo Studio, so the floor props are unchanged for now. `tools/build_bedding.py` builds the futon, pillow and cover; the cover is cloth dropped onto her own body, and its shape keys push it into her lap as she sits up (over the wake clip's 0.6–2.2 s) and fold it in half at the futon's foot as she gets up.

- **Self-test:** **676 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). Changed: asleep, her knees, feet and hands lie under the cover, at least 2 cm under its surface; the toe tips are no longer checked, since those bones float above her boots. New: after the waking scene the cover lies folded. Unit tests 57 and e2e 4 pass.
- **Captures:** Blender workbench previews of the three states, and in-game captures under xvfb and software Vulkan from three fixed cameras with the HUD hidden, plus the staged shots. Shapes and placement only. The first tries simulated the cover over her moving through the wake clip: a decimated, deforming collider and her jacket's loose flaps flung the cloth off her. It now drops onto a still, voxel-remeshed body for each pose. Self-collision flung the folded cover's layers apart, so the fold is worked out instead.
- **Not yet:** no Metal run.

## Codex art in Mio's room, and a calmer opening camera — 2026-10-31

The owner found the flat-coloured room plain. Codex's art from `assets/art/room/` (made in its own pull request) is now wired into `World.Room()`: tatami, plaster, cedar, washi and quilt textures laid triplanar in each box's frame at the densities of a trial on the Mac the owner saw (tatami 2 repeats a metre, plaster 1, cedar 1.6, shoji 1.25, quilt 2), the cedar's grain turned along the beams, rail, engawa boards and shoji bars, Shio's photograph on a quad in its frame, and the view through the shoji, a painting `view.gdshader` draws on a box round the house by view direction, as a sky is. The flat garden, paddies, hills and trees are gone. The futon is longer and the blanket reaches past her toes, which stuck out of its end while she slept, and folds in half at the futon's foot when she gets up.

The owner asked whether the staged scenes changed view too often: complete view changes are fine about once in ten lines, movement is fine. The intro changed shot 13 times in 17 lines, the gate 12 in 14 and the briefing 11 in 14, and every change to a character shot was a hard cut. Now a scene cuts only where it starts; the intro moves five times (onto the futon as she wakes, down to the tools, out to the room as she rises, to the shoji, round to her face for the train), the gate once (over Mio's shoulder for the letter) and the briefing twice (to Yui and back), each a two-second glide.

- **Self-test:** **675 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New: asleep, her knees, toes and hands lie under the blanket; the room's surfaces are the room art and the painted view casts no shadow; through the waking scene and the gate the camera's largest step is 0.05 m and turn 0.8° a frame (a cut fails at 0.2 m or 6°); the face shot for the train news is in front of her. The old check that the scene cut to her face at her first answer is gone with that cut.
- **Captures:** a throwaway script under xvfb and software Vulkan, before and after, of the staged room shots, the photograph and four free views from inside and on the engawa. Shapes and placement only. The first pass found the painting's clamped edges smeared into streaks when seen sideways or down from the engawa; it now mirrors past its sides and fades to its own sky and ground past its top and bottom. A side and a top view of the sleeping pose showed her boots out of the blanket's end before the fix and covered after.
- **Not yet:** no Metal run of this wiring; the earlier Metal trial on the Mac used a flat painted quad instead of the shader.

## A longer opening in Mio's room, Yui and Renji's Tripo models — 2026-10-30

The owner asked for a longer opening: Mio waking at home and talking with Zero, more of the goal, other characters such as Yui, and the 3D characters acting each visual-novel line. The opening now plays narration over the city and the valley, the `Intro` in Mio's room (its own small map), the `Gate` scene with Yui outside her door and a rewritten briefing; the cast follows the 2026-10-23 name table. Yui's and Renji's Tripo Studio models replace the villager rig for them.

- **Self-test:** **672 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New checks follow the opening from black, Mio asleep on her futon with her sword left behind, waking, sitting up to her terminal and rising on their beats, the scene camera cutting to her face, the tatami under her feet, the photograph and the door, the valley coming back with Yui waving at the gate, Yui running west and waiting at the workshop, her line before Renji has heard, walking on to the clinic after the briefing, and a restart that puts her back at the gate and replays the opening. Yui's and Renji's models pass the Tripo resident checks (looping four-second idle, textures, deformation, grounding, collision, still hips and feet).
- **Unit tests:** 57 pass, among them a new one that every Mio and Zero line has its mp3 or is listed in `Prologue.Unrecorded`. `tools/build_voice.py --check`: 106 Japanese lines match `Prologue.cs`. `check_mio_export.py`: 65 bones, 18 clips, 47,980 triangles.
- **E2E:** `just e2e` passes 4. Starting play now skips the narration and the waking scene, walks out of the door with E and skips Yui's scene; outside her door the camera faces west, so the steering test expects her to run down -X.
- **Mac:** `mio.glb` was rebuilt there with the six new clips (`import_tripo_mio.py` under Blender 5.2, which needed `patrol_clips.py` to read an action's curves through its channel bag).
- **Captures:** `tools/review_dialogue.gd` under xvfb and software Vulkan, shapes and framing only. They found four faults, all fixed: a cut between two shots of one scene never happened (the camera stayed on the first), Zero's emblem sat in the middle of every staged shot over the actor, the two-shot put both characters behind the portraits, and outside her door the follow camera was pushed into her house's eaves.
- **Not yet:** no Metal run and nothing heard on speakers. About 27 of the new Mio and Zero lines have no voice (`Prologue.Unrecorded`); Yui's and Renji's portraits are the old ones.

## Stardust is kept through a defeat — 2026-10-29

The owner asked to remove the death penalty so the money stays with the player. `Game.Die()` now only enters the defeat screen; the dropped marker, the pickup on touch, the toast, the defeat-screen line and the minimap star are gone, and so are their two translated strings. The 2026-10-25 entry below describes the drop as it was verified then.

- **Self-test:** **618 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). Four drop-and-recover checks became one: after a fall and the recovery at the village, Mio still has her 300 stardust. The language checks no longer measure the removed line.
- **Unit tests:** 56 pass. **E2E:** passed in CI on the pull request.
- **Not yet:** no Metal run, so the defeat screen without its stardust line has not been seen on screen.

## The owner's patrol robot and drone, with keyed clips — 2026-10-28

The owner built a new patrol robot and a drone in Tripo Studio from Codex four-views, rigged the robot without clips, and asked for them wired in with animations made here.

- **Import:** `tools/import_tripo_patrol.py` and `tools/import_tripo_drone.py` in background Blender 4.0.2 in the cloud container, from GLBs exported on the Mac out of her Blender scenes. `patrol.glb`: 65 bones, 38,927 triangles, 2048 px maps, 1.83 m, seven clips. `drone.glb`: no skeleton, 35,299 triangles, 1024 px maps, 1 m, its halo split into a `Rotor` mesh (10,165 triangles).
- **Clips:** `tools/patrol_clips.py` keys idle, walk, run, guard (the windup, baton overhead), attack2 (the strike), stagger and death (to a slumped kneel) from per-bone poses, feet kept level, baked at 24 fps. Judged from its Blender contact sheets and from `tools/review_patrol.gd` (new) in the game under Mesa software Vulkan: five frames of each clip from the front and one from the side. Shapes only.
- **Code:** a `RobotKind` names its model; patrols and scouts share `patrol.glb`, the drone uses `drone.glb`, spins its rotor in flight, tips back on a hit and, shut down, drops to the ground tipped forward with its rotor still. `tools/build_characters.py`, which built the old robot, is gone.
- **Self-test:** **621 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). Changed: the drone is its own rotor model with no skeleton; its rotor turns as it patrols; shut down, the rotor stops and it lies on the ground tipped forward; a rest rights it.
- **Unit tests:** 56 pass. **E2E:** 4 pass, both in the cloud container.
- **Not yet:** no Metal run, and nobody has played against the new clips, so their timing against `Enemy.cs`'s windup and strike is unchecked by hand.

## Drones: small flying robots to level on — 2026-10-28

The owner asked for a new kind of enemy, a mini-patrol flying robot, easy to kill so Mio can level up on it.

- **Code:** each kind of robot is now a `RobotKind` row in `scripts/Enemy.cs` (model, health, strike share, model scale, patrol reach, stardust, flies), replacing the `Scout` flag. `Enemy.Drone`: 6 health (three 2-point sword hits, one full combo, from the front), 30% of a patrol's strike (15 vitality) and never the perilous sweep, every hit staggers it out of its windup, 0.7 scale, 60% of a patrol's loop, `Stats.DroneReward` 25 stardust. It is `drone.glb` (the entry above), a floating `CharacterBody3D` whose origin eases to `World.Height()` + 0.1 m (bobbing 8 cm) with the model 0.75 m above that, so every reach and height check reads it as a walker's, with a sphere collider at 1.1 m; its `Rotor` spins in flight, a hit tips it back, and shut down it drops to the ground tipped forward. Five `World.DroneHomes` on the relay road: the switchback's foot, three along the forest valley, one on the high road, each over 16 m from any patrol or scout. `Game.Regroup()` brings them back with the scouts. No new text or sound.
- **Unit tests:** 56 pass (two new): the drone is weaker, smaller, lighter-hitting and cheaper than a scout and dies to a full combo; every drone home is on a trail floor of the relay road, over 16 m from the other robots.
- **Self-test:** **621 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New: five drones on the relay road; a drone is its own rotor model with no skeleton, smaller, weaker and lighter than a scout; with its physics running it patrols holding 0.1 m over the ground, its rotor turning; three real attack presses from the front shut one down, each hit playing its stagger, for 25 stardust; shut down, its rotor stops and it lies on the ground tipped forward; resting at the Starwell brings it back home, aloft and upright. The first run caught a drone on the switchback's middle blocking the walk up it, so the two on the narrow trails sit 2 m off their middles.
- **Captures:** `tools/review_drones.gd` (new) under Mesa software Vulkan in the cloud: close, side, beside Mio, in the forest valley and shut down. Shapes and placement only.
- **E2E:** 4 pass in the cloud container.
- **Not yet:** no Metal run and no hands-on fight.

## Settings: voice and music volume — 2026-10-25

The owner asked for a settings sub-menu to adjust the sound volume separately for the voice cast and the background music.

- **Code:** `scripts/Volume.cs` adds a `Voice` and a `Music` bus under Master at startup. The dialogue voice player and Mio's shout player (`Game.Bark`) play on `Voice`, every `Music.cs` track on `Music`, and the sound effects stay on Master. A volume is a whole number of steps, 0 to `Volume.Steps` (10), at `LinearToDb(level / 10)`, with 0 at -80 dB; it is kept in `user://settings.cfg` under `[audio]` beside the language, and `--self-test` ignores the saved values and never saves. `GameMode.Settings` opens from a Settings button on the title screen and the pause menu and closes back to whichever it came from (Esc or Back); two bare `HSlider`s take focus, the arrow keys, the d-pad and the mouse, and `Hud.Settings()` paints them as bars ticked at each step with a diamond at the end. Moving the Voice slider plays one of Mio's shouts if none is sounding.
- **Translation tables:** 92 interface strings to 95 in each of `ui.ja.json` and `ui.zh_TW.json` (Settings, Voice, Music), glossary rows added. 設, 楽 and 樂 needed `tools/build_fonts.py`; nothing was dropped.
- **Unit tests:** 47 pass (four new): each step quieter than the last and the bottom silent; both volumes start full; the screen's words translated in both tables.
- **Self-test:** **590 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono, dummy audio driver). New: both buses exist under Master at full volume; the voice player and every music track sit on their bus; the pause menu's Settings button opens the screen on the voice slider; through real key events, left lowers the voice bus one step and leaves the music alone, down moves to the music slider, three lefts set the music bus on its own, a bus above 0 is not muted, a slider at 0 mutes its bus, down from the last slider reaches Back, Esc and the Back button close to the pause menu, reopening shows the levels set; the title screen's Settings button opens it and Esc returns to the title; the volumes round-trip through a `ConfigFile` and an out-of-range saved value clamps. The fixed-width list adds the Settings button and the language loop draws the Settings screen in each language.
- **Captures:** Mesa software Vulkan under xvfb (`tools/review_languages.gd` now captures `settings` and `settings-title`); shapes and layout only.
- **Not yet:** the mouse was not exercised (headless and xvfb windows have no pointer, so injected clicks never reach the slider); nobody has heard the Voice slider's shout or the music change on speakers; no Metal run.

## Relay road and battle music from ElevenLabs — 2026-10-25

- **Tracks:** `assets/audio/relay.ogg` (40.0 s, 20 bars at 120 BPM, 593 KB) and `battle.ogg` (51.2 s, 32 bars at 150 BPM, 770 KB), 44.1 kHz stereo Vorbis, each exactly one loop cut from a 90 s ElevenLabs Music take on Hapadona's Mac (ASSETS.md has the requests and cut points). Imported `loop=true`, `loop_offset=0`, so the whole file repeats. They replace the synthesized `relay.wav` and `battle.wav`, and `tools/build_audio.py` no longer writes those.
- **Seams:** measured on the Mac (the cut points sit on bar lines and the wrap is sample-exact), and previewed as `artifacts/music/relay-ingame.mp3` and `battle-ingame.mp3` (each file three times). The owner listened to the first cuts (intro once, then the loop): the relay track was fine, and the battle track was to lose its intro. Nobody has listened to these one-loop files yet. Both files start mid-waveform, which could click on a cold start; in the game every track fades in from silence over 1.5 s, so it cannot.
- **Levels:** the new takes measure −10.6 LUFS (relay) and −10.3 LUFS (battle) against the placeholders' −17.9 and −18.3, so `Music.Tracks` plays both at −24 dB, which puts them where the placeholders were (about −34.5 LUFS). Set by measurement, not by ear.
- **Tests:** the self-test passes 571 checks headless in `en`, `ja` and `zh_TW` (cloud container, dummy audio driver); new: the relay and battle streams are Vorbis looping whole from the start. Unit tests pass 43 and e2e 4.
- **Metal** (Hapadona's Mac, M1 Pro, Mobile renderer, engine-injected input): the graphical self-test passes 571 checks in `en` on the PR's head, the new loop check and every music check among them, with no error or warning lines and no audio messages. The first launch after cloning the import cache into a fresh worktree stopped at "Chiyo idle animates the rig" (76 checks in, far from the music); the same build rerun unchanged passed in full.
- **Not yet:** nobody has heard the tracks in the game, so the −24 dB levels are untested by ear.

## Stardust, levels, stamina and the save point — 2026-10-25

The owner asked for one Souls-like currency for level-ups and purchases, levels raised a stat at a time at a save point (Hoshikawa's the only one), and the stats HP, SP (running spends it), ATK and DEF.

- **Code:** `scripts/Stats.cs` holds the stat table, every tunable (rewards 150 / 60, cost 100 + 50 per level, run drain 20 SP/s, regen 40 SP/s after 0.5 s, winded until 30%) and `Growth`; `Game.Rest()` / `GameMode.Rest` is the save point's screen at the well (`World.SavePoint`, named `World.SavePointName`); `Game.Die()` drops the carried stardust at the fall and `Game._Process` takes it back on touch. Items gained a `Price`; only the resonance cell has one, because remedies refill on rest.
- **Self-test:** 617 checks pass headless in `en`, `ja` and `zh_TW` in a cloud container (590 before). New: running spends stamina, run dry Mio only walks until it is back to 30%, then runs again, and a dodge roll with Run held spends none; a shut-down patrol or scout pays its reward, once; the well is lit and its prompt names it; E rests Mio, brings back the scout she shut down but not the patrols, and freezes play under its screen; Raise buttons for every stat, Enter on one spends the level's cost and fills the stat, the cost rises, buttons disable and Back takes focus when she cannot afford anything; ATK and DEF scale a sword hit and a strike; Buy fills the resonance cells to what she can carry; a fall drops the stardust where she fell, recovering at the village leaves it, walking back takes it, a second fall loses the first. The language checks add the new strings' widths and the new screen's redraw. The stamina drain is switched off for the long runs across the valley and checked on its own.
- **Unit tests:** 54 pass (47 before): the stat table, its translations, the cost curve, `Growth.Raise` / `Buy`.
- **Fonts:** `tools/build_fonts.py` re-cut the four subsets for the new text (the Japanese run first listed 井 戸 屑 倒 買 御 as missing); the self-test's glyph check is what caught it.
- **Not yet:** no Metal run and nobody has played it by hand: the stamina and stardust numbers are first guesses. The stardust has no icon of its own (a star drawn in code) and the well's glow is a sprite and a light, not art; neither has a sound of its own (both borrow `heal`).

## Background music by area and danger — 2026-10-25

The owner asked for livelier music on the relay road and battle music under danger.

- **Code:** `scripts/Music.cs` keeps one looping player per track and crossfades toward the one `Game._Process` wants: `battle` while any living robot is out of `PATROL` (chasing, winding up, striking, recovering, staggered, stunned or broken) and for `Music.Calm` (3 s) of play after, else `relay` on the Old Relay Road, else `valley`. A pause, the items screen or a scene keeps the fight's music; a defeat ends it. A faded track pauses where it is. `Game._ExitTree` now stops every `AudioStreamPlayer` below it, the music's included, keeping the shutdown leak fix.
- **Tracks:** `relay.wav` and `battle.wav` were synthesized placeholders from `tools/build_audio.py` (22.05 kHz mono, 1.2 MB together); the ElevenLabs tracks above replace them.
- **Self-test:** 570 checks pass headless in `en`, `ja` and `zh_TW` in a cloud container (Godot's dummy audio driver), after the rebase onto the item system. New: only the valley's track plays at the start; in the relay plaza the relay track is at its level and the valley's paused; Komorebi brings the valley's back; a pursuing robot brings in the battle track, which outlasts the robot's shutdown and then gives way to the relay track; restarting the prologue from the pause menu while a scout is after Mio drops the battle track for the valley's (this check failed before `Retry()` cleared the fight). The unit tests pass 43, two of them new: each region's track and the battle override, and every track's file exists.
- **Not yet:** nobody has listened to the music or the crossfades on speakers, and there was no Metal run.

## Items: an item table, an inventory and the items screen — 2026-10-25

- **What changed:** `scripts/Items.cs` holds the item table and `Inventory`, which `Player.Inventory` holds. Remedies and the remedy pouch move into it (H still uses a remedy straight away; the pouch is a key item that raises the remedies Mio carries to four), joined by the wrist terminal (a key item she starts with) and the resonance cell, a new supply that restores one Resonance Cut charge, of which she carries up to three and which resting does not refill. Two cells lie on the relay road, behind the terrace's patrol and at the forest valley's eastern bend; `World.Pickups` replaces `World.Pouches`. The items screen (`GameMode.Inventory`) opens with I over play or from the pause menu's new Items button, freezes play, and closes back to where it opened with I, Esc or Back: supplies and key items in slots, the selected one's icon, name, count and text, and E or Use to spend a supply. A pickup's banner carries its icon. The items borrow the remedy, resonance and Zero icons.
- **Translation tables:** 80 interface strings to 92 in each of `ui.ja.json` and `ui.zh_TW.json`: the screen's five words, four item names and four texts added, `REMEDY POUCH` removed, the pause screen's E/H/ESC line given I. New glossary rows for the cell, the terminal and the screen's words. The new characters (使品池滿耗聲返音) needed `tools/build_fonts.py`; the same run dropped 36 characters only the strings #21 removed had used.
- **Unit tests:** `dotnet test tests/unit` passes 41; new `ItemsTest`: the table is well formed (unique ids, icons on disk, consumables and only they have a use, `Raises` names an item), every name and text is in both tables, the starting kit, the pouch's raise, and a spent item keeping its slot until a reset.
- **Self-test:** **556 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New: the starting kit; the pouch's banner icon and key-item row; each cell on standable ground, taken once, not spent at full charges, restoring one; a recovery refilling remedies but not cells; a remedy blocked mid-attack keeping its count; through real key events, I opening the screen on the first slot with a slot per item, play frozen under it, E using the remedy shown, the arrow keys moving the selection, key items hiding Use, I closing to play; the pause menu's Items button, its Use button spending the last cell (whose slot stays, Use disabled), Esc and Back closing to the pause menu; restart restoring the pickups and the kit. The fixed-width list adds the screen's words and the longer controls line, and each item's name must fit beside its icon and its text wrap in five lines.
- **Captures** (software Vulkan under Xvfb, 1440×900; layout only): `tools/review_languages.gd` in all three languages now adds `hud-pickup` (the E prompt at a resonance cell), `hud-obtained` (its banner with the icon) and `items` / `items-cell` (the screen showing the remedy and the cell); every name, text, count and button sits in its box in each language. The script keeps Mio invulnerable for these, since the terrace's patrol killed her at the first cell.
- **E2E:** CI's godot-e2e job passes on the PR.
- **Metal** (Hapadona's Mac, engine-injected input, not a hands-on session): the graphical self-test passes 556 checks in `en`, `ja` and `zh_TW` with no error lines, and `review_languages.gd`'s captures match the cloud ones, except that the unselected slots' 1 px borders broke into gaps where the HUD draws below 1:1; they are now 2 px, the selected one 3 px. The cell on the ground is small and pale, easy to miss.
- **Rebased onto the combat animation** (2026-10-25): 562 checks pass headless in `en`, `ja` and `zh_TW` and the unit tests pass 41; the remedy check now waits out the longer keyed swing (70 frames) before healing. Not rerun on Metal.
- **Not done:** no hands-on check yet; the thicker borders are not recaptured on Metal.

## Combat: Mio's combo and Resonance Cut animations — 2026-10-24

The owner found the attacks and Resonance Cut lame and asked for a connected three-swing combo and a fancier skill, made in Blender.

- **Clips:** `tools/mio_combat.py` keys attack1–3 and skill on the Tripo rig by two-bone IK from a few poses per clip (hand, blade direction, hips, torso, feet); the other eight clips are still Tripo's. Rendered in the cloud with Blender 4.0.2 (`tools/preview_mio_combat.py`, Workbench contact sheets from the front and the side) and judged frame by frame: attack1 a high windup into a diagonal cut, attack2 a rising backhand ending raised over the right shoulder, attack3 a hop into an overhead slam and a deep lunge, skill a crouch, a leap spinning twice and a slam to one knee with the blade in the ground. Feet stay on the floor except in the hops; measured in Godot from the trial GLB, the foot bones keep 0.17 m and the toes 0.01 m off the ground through attack1 and attack2.
- **Timing:** the NLA export keys frame 1 at 1/24 s, so the clips key pose *f* at (*f* + 1)/24 s and Player.cs's hit, link and slam times match what is drawn; the first in-game recording, made before this, showed the hit-stop catching attack1 still at the top of its windup.
- **Self-test:** 536 checks pass headless in `en`, `ja` and `zh_TW` with a trial GLB (`preview_mio_combat.py -- --glb`, the committed model with the four clips swapped in, never committed). New: a landed swing starts a hit-stop that wears off; a second press chains into attack2 at attack1's link, well before its end; the trail emits during the swing, its ribbon holds the blade's tip and spans the outer 0.36 m of the blade; two swings lunge Mio 0.94 m forward; Resonance Cut's slam leaves its wave. The skill's recast waits grew to its 1.3 s plus the slam's hit-stop. Unit tests pass 35.
- **In game:** `tools/review_combat.gd` recorded the combo and the skill against a patrol with Movie Maker, under software Vulkan (lavapipe, xvfb) in the cloud and under Metal on the Mac, at 1280×800: chained swings with no return to idle between them, the third swing's gold ground ring, the skill's closing ring at the cast and its 5.5 m wave at the slam, and hit-stops of 3, 3 and 6 frames on the three blows (counted from frame differences).
- **Sword trail:** neither first recording showed it. Setting `TopLevel` in `_Ready` kept Mio's spawn transform, so the ribbon's global vertices were drawn about 31 m away; it now resets to the identity, and the self-test checks the ribbon's bounds hold the blade's tip. Read through a `BoneAttachment3D` it also trailed a frame behind the blade, up to 0.7 m in a swing; it now reads the hand bone's pose. Shown at full size it was a pale sheet over the whole sweep, so it now covers the outer half of the blade, stays jade, peaks at 60% and lasts 0.12 s (0.3 s through the skill). Checked in cloud captures of attack1.
- **Mac rebuild:** the first rebuild passed 536 checks headless in all three languages and under Metal (M1 Pro), but against the cloud trial its right arm differed by up to 30°: the importer pointed the clips' blade along the hilt's axis, the preview along the curved blade's hilt-to-tip chord. The importer now seats the sword before keying and both read the chord through `mio_combat.sword()`. Rebuilt again from that: `import_tripo_mio.py` printed TRIPO_EXPORT_COMPLETE, `check_mio_export.py` passed (65 bones, 12 clips, 47,980 triangles), `compress_textures.py` changed nothing, and the self-test passed 536 checks headless in `en`, `ja` and `zh_TW` and under Metal in `en`. Every arm, hand, spine, hip and leg rotation in attack1–3 and skill now matches the cloud trial within 0.22°. A first Japanese run stalled after HOSHIKAWA_READY while two other runs shared the machine; run alone it passed in 90 s.
- **Metal recording:** `review_combat.gd` under Metal, judged frame by frame: the jade trail ends at the sword's tip over the outer half of the blade in every swing, a tall arc in the leaping slam and a level band round Mio in the skill's spin; the blade stays in line with hand and forearm from the windup to the kneel, the feet stay planted except in the slam's leap, and nothing sinks or floats. With one sample per drawn frame the ribbon shows straight segments in the fast spin.
- **Effects:** after the owner approved the animation and asked for better effects, `scripts/Effects.cs` replaced the old burst (a growing torus and eight boxes) with flashes, sparks and cut streaks, and added dust, gathering motes, a column of light and a screen tint; the trail got a spline and a shader. Recorded with `review_combat.gd` under software Vulkan and judged frame by frame: each landed swing flashes on the plating with sparks flying past the robot and a thin streak along the blade's path, and the robot flares white for the hit-stop; the third swing's arc is gold and throws dust; the skill's motes close in during the crouch, the spin draws a level ring of jade round Mio, and the slam shows two rings, the column, dust, jade sparks and the stunned robot's crackle. The first take's column was an opaque white cylinder filling the close camera, so it is now thinner, half as bright, shorter-lived and drawn mostly at its edges, with Mio visible inside. Headless the dummy renderer lists no shader uniforms, so the effects fade through `SetShaderParameter` rather than a property tween. New self-test checks: a landed swing leaves sparks and a cut streak, the slam its column, and a stunned robot crackles.
- **Sound:** after the effects the owner asked for ElevenLabs sounds with Mio's voice. `swing`, `impact`, `guard` and `deflect` are now ElevenLabs takes, with a new `slam` at Resonance Cut's slam (the relay keeps the synthesized `skill`) and a `stun` short-circuit once per slam that catches a robot; Mio shouts in Yuki's voice on every swing and the finisher (at first the first two swings shouted only half the time, and the owner heard nothing on them in the recording, so now every swing shouts), calls 共鳴斬 at the cast and cries out when hit (ASSETS.md lists prompts and takes). Takes were picked by their spectrograms and waveforms, not by ear. The self-test passes **538 checks** headless in `en`, `ja` and `zh_TW`; new: every combat sound and Mio's five shouts load. Unit tests pass 35. The self-test mutes sound, so which sound plays when was checked in a `review_combat.gd` recording with its audio (software Vulkan): its spectrogram shows the swings, clangs and the third swing's せいやぁっ in the combo, then 共鳴斬 at the cast, the slam's boom 0.78 s later and the stun's crackle to the end. A verbose headless run of the same script first reported swing, impact, slam and stun wavs still in use at exit: leaving the tree only pauses a player, so a sound still playing at quit leaked, and the long stun makes that likely. `Game._ExitTree` now stops every audio player, not just the ambience and the voice, and the verbose run reports nothing in use. A Movie Maker recording still reports one resource in use at exit; Movie Maker mixes audio only as it writes each frame, so the stun still sounding at the last frame is probably never released there. A second recording, after every swing was made to shout, shows はっ and やっ on the first two swings in its spectrogram.
- **Rebased onto the UI redesign** (2026-10-25): 540 checks pass headless in `en`, `ja` and `zh_TW`, and the unit tests pass 35. The redesign dropped the Resonance Cut toast and shortened the empty-charges message to `REST TO RECHARGE`, and the rebase keeps both. Its `Game.Flash()` icon shared field names with the slam's screen tint, so the tint's fields are now `TintColor` and `TintTime`. Nothing was re-recorded or run under Metal after the rebase.
- **Not yet:** nothing has been played by hand, and nobody has listened to the new sounds on speakers.

## UI redesign: icons and keycaps instead of text — 2026-10-25

- **What changed:** the play HUD keeps three kinds of text: the objective (one line, with a crest per patrol on the relay road, dimmed as each is shut down), the name of what E acts on, and short banners. Region subtitles, the chapter line, the footer, the enemy plate's name and hint sentence, the vitals and skill labels, SENSORY LINK and the always-on controls panel are gone. Vitals: Mio's face cut round from her dialogue portrait, two bars, a pouch icon per remedy she can carry and an H keycap. Resonance Cut: its icon in a ring (lit while cast), a dot per charge (flashing red when tried with none left) and a Q keycap. The enemy plate has a panel, the SIRIUS crest and a TAB keycap until locked. Over a robot, a `Sprite3D` badge replaces the text label: 危 (perilous, red), finish and shutdown (gold), stunned (jade); the plain windup keeps its ◇. Deflect and posture break flash an icon in the middle of the screen; GUARD and the Resonance Cut toast are gone; a remedy shows +45 over Mio. Toasts are titles only, except the prologue's ending. The title screen draws the logo and the chapter name; pause drops its subtitle and shows the key list on a card; defeated drops its subtitle and puts an R keycap by its button; dialogue shows E and ESC keycaps and Zero's emblem image. Residents' name labels show only within 17 m of the camera. Mio's portrait now imports with mipmaps, since the HUD draws its face at about a fifth of its size.
- **Translation tables:** 134 interface strings to 80 in each of `ui.ja.json` and `ui.zh_TW.json`: 58 removed, 4 added (`Clear the old relay road`, `REST TO RECHARGE`, `Return to Hoshikawa`, `LADDER`), their wording taken from the strings they replace. No new characters, so the fonts were not rebuilt.
- **Unit tests:** `dotnet test tests/unit` passes 35. `EveryStringTheCodeShowsHasATranslation`'s floor on how many shown strings it finds drops from 80 to 50; it finds 58.
- **Self-test:** **534 checks pass headless** in `en`, `ja` and `zh_TW` (cloud container, Godot 4.6.2 mono). New: all 13 icons and the logo load; residents' labels have a visibility range; a stunned robot's badge is the stunned icon, it turns to shutdown once Mio stands behind it, and clears when she shuts it down. The ladder and pouch checks read the prompt's icon instead of its text. The fixed-width list drops the region and chapter lines and adds `Clear the old relay road`, `Return to Hoshikawa` and the title's chapter line.
- **Captures** (software Vulkan under Xvfb, 1440×900; shapes and layout only): `tools/review_languages.gd` in all three languages under `artifacts/i18n/<lang>/`, and a robot's stunned and shutdown badges under `artifacts/ui-code/`.
- **Metal:** on the owner's Mac (Apple M1 Pro, Metal 4.0, Mobile renderer) the graphical self-test passes 534 checks in `en`, `ja` and `zh_TW` with no error or warning lines. `review_languages.gd -- --lang=en` there draws every icon crisp on a transparent ground, the keycaps clear of their text, Mio's round face and the logo; the stunned badge over a patrol shows with no box in `hud-village.png`. In that run's `hud-patrol.png` the HOSHIKAWA region toast covered the patrol's badge: the script put Mio 0.9 m under the junction's floor, which pushed her back south over the region line. It now stands her on the floor found by a ray; the cloud recapture shows the stunned badge whole under the capture's own toast.
- **E2E:** CI's godot-e2e job passes on the PR.
- **Not done:** no hands-on check of how the icons read in play.

## Combat: robots shut down from behind — 2026-10-24

- **Rules:** a patrol has 500 health and a scout 300; from the front Mio's sword takes 2 health and 5 posture and no longer staggers it; attacking within 60° of its back (`Enemy.BehindDot`) in finisher reach shuts it down outright. A robot neither moves nor turns while it recovers after a swing, a deflect or a stun, whether or not Mio is still in its sight. Strikes take 50 vitality, 75 for the perilous sweep, 60% of that from scouts. Resonance Cut stuns every robot within 5.5 m for 4 s and deals no damage; it has 3 charges and no cooldown, refilled by `Player.Rest()`: Aki, Emi and `Respawn()` (recovering at the village, restart). Deflect, posture break and the frontal finisher are unchanged. The constants are at the top of `scripts/Enemy.cs` and `Player.MaxSkillCharges`.
- **Unit tests:** `dotnet test tests/unit` passes 35; new: only a robot's back within 60° counts as behind, whatever the height.
- **Self-test:** **532 checks pass headless** in `en`, `ja` and `zh_TW` in a cloud container with Godot 4.6.2 mono. New or changed checks: Emi refills the charges; a perilous hit takes 75 and a patrol's real windup strike 50; a frontal swing takes exactly the chip damage; Resonance Cut spends one charge, stuns at 4.2 m without harm, casts three times and then refuses; a robot facing Mio cannot be shut down even stunned, one with its back to her can, and the attack kills it; the stun holds and wears off under the robot's own physics; a recovering robot stays put and keeps its facing after Mio leaves its sight; a stunned robot keeps its back turned while Mio is placed behind it, and the attack key shuts it down. Not run graphically: no Metal run, no capture of the new HUD charge counter or robot hints, and no hands-on feel check of the numbers.

## Texture compression — 2026-10-22, updated 2026-10-23

Every model texture (the 87 Godot extracts from `assets/models/*.glb` and the 20 copies under `assets/art/*-import/`, 107 in all) now imports VRAM Compressed with mipmaps; the 34 normal maps are flagged as normal maps. The first pass compressed 80 maps, 25 of them normal maps. After the rebase onto the Tripo batches 1 and 2, `compress_textures.py` compressed their 27 maps (boulder, relay, barricade, viaduct pier and span, shelter, overlook, signpost and ladder, each Color, NormalGL and ORM), and no other `.import` changed. Nothing else changed: the UI, portraits, fonts, foliage atlas, bark and village atlases keep their settings. No Tripo or ElevenLabs credits were spent.

- **Format:**
  - S3TC (`compress/high_quality=false`): DXT1 for colour, DXT5 with alpha, BC5 (RGTC) for the normal maps.
  - BC7 (`high_quality=true`) was tried first and dropped: its CPU encoder had imported 32% of the maps after ten minutes, about 35 minutes for all of them, which a cold cache in CI's 30-minute e2e job could not afford. S3TC imports all 80 in 4.7 s on the M1 Pro.
- **Video memory** (Metal, the village square after `Start()`, `Performance.RENDER_*_MEM_USED`):

  | | Before | After |
  |---|---|---|
  | With batches 1 and 2: video memory | 2917.2 MB | 854.0 MB (−71%) |
  | With batches 1 and 2: textures | 2636.4 MB | 573.3 MB (4.6× smaller) |
  | With batches 1 and 2: buffers | 76.2 MB | 76.2 MB |
  | First pass: video memory | 2506.8 MB | 779.3 MB (−69%) |
  | First pass: textures | 2233.5 MB | 506.0 MB (4.4× smaller) |
  | First pass: buffers | 73.1 MB | 73.1 MB |

  "Before" with the batches is main at the batches' merge, measured in a checkout of the same tree (`artifacts/tex-compression/rebase2/memory-{main-uncompressed,after}.log`). The batches' nine models take 67.2 MB of maps compressed, against 301.9 MB uncompressed: 11.2 MB for each 2048² set (relay, viaduct pier and span, shelter, overlook) and 2.8 MB for each 1024² set (boulder, barricade, signpost, ladder).

  A 4096² colour map went from 67.1 MB to 11.2 MB, a 4096² normal map to 22.4 MB, and a Tripo prop's three 2048² maps to 11.2 MB together. Geometry was never the cost: every mesh in the valley holds 73 MB of buffers.
- **Still large:** the eleven 4096² character maps (Mio, Chiyo, KOMA-7, Sora, Nao, Toma) now take 156.8 MB: three BC5 normals at 22.4 MB, eight colour and metallic-roughness maps at 11.2 MB. Halved to 2048² they would take 39.2 MB, saving another 118 MB. Not done here.
- **Render cost:** `render_cost.gd` reports the same draws and primitives before and after at all three viewpoints. First pass: 1075 / 1017 / 1165 draws, 3,202,585 / 2,964,494 / 3,081,424 primitives. With the batches: 1223 / 1299 / 1304 draws, 2,891,446 / 2,701,026 / 2,715,223 primitives, exactly as batch 2 recorded them uncompressed.
- **Close-ups** (Metal, before/after under `artifacts/tex-compression/{before,after}/`):
  - `eaves-front`, `eaves-kura` and `house-kura-front`: the Tripo houses under the eaves.
  - `prop-well`: the well.
  - `mio-portrait-close`, `mio-portrait` and `dialogue`: Mio's face in the portrait views and the dialogue background.
  - `koma7/`: KOMA-7's front, side, back, face, idle and dialogue views.
  - Side-by-sides: `artifacts/tex-compression/{mio-face,prop-well,eaves-kura,koma7-face}-before-after.png`.
  - The batches' models (`artifacts/tex-compression/rebase2/{before,after}/`, in English): the shelter from its footpath and under its eaves, two signposts close up and the overlook's plaque. Side-by-sides: `artifacts/tex-compression/rebase2/*-before-after.png`, and `signpost-1-zoom3x-before-after.png` at three times size. The mean per-channel difference is 2–5 levels out of 255; the board's grain is a little softer with mipmaps, and shows no blocks even at three times size.
  - Result: no block artifacts at these distances. The mean per-channel difference is 1–11 levels out of 255, mostly the wind on the foliage and grass; KOMA-7's panels, eyes and leaf emblem match. Mio's skin is slightly smoother now that her maps have mipmaps, and her irises read a shade less saturated.
- **Self-test:** `SELF_TEST_PASS` headless and on Metal, 500 CHECK lines each, before the rebase onto the map redesign (`artifacts/tex-compression/self-test-{headless,metal}-en.log`). After it: headless, 521 CHECK lines (`self-test-headless-en-rebased.log`), and `just unit` passes 34 of 34. The Metal run was not repeated after that rebase. After the rebase onto the Tripo batches: `SELF_TEST_PASS` headless and on Metal, 521 CHECK lines each (`artifacts/tex-compression/rebase2/self-test-{headless,metal}-en.log`), and `just unit` passes 34 of 34.
- **Tooling:**
  - `tools/compress_textures.py` writes these settings into the `.import` files: every model texture, or only the images named.
  - Godot extracts a GLB's maps as Lossless and never re-extracts one whose `.import` already exists, so the settings can only follow a first import. `import_character.py` now imports in Godot (`--godot`, default `GODOT_MONO`), compresses the new model's maps and imports again.
  - Mio's own importer does not; after it, run `compress_textures.py` and re-import.
  - In this checkout the re-import after the second rebase recompressed batch 2's maps, but it kept the Lossless caches it already had for batch 1's twelve maps, though their `.import` files had changed. Deleting those twelve files from `.godot/imported/` made Godot import them again, compressed. A fresh checkout, as in CI, imports from the committed settings.

## Tripo batch 2: Cedar Pass and the roadside — 2026-10-23

The Cedar Pass shelter, the valley overlook, the signposts and the teahouse ladder are now Tripo models (140 credits, `ASSETS.md`). The Cedar Pass and canyon-choke boulders, the quarry sled and the pouch's crate reuse earlier models at no cost.

- **Placement:** the shelter's slab and the overlook's deck stand 3 cm proud of their levelled pads, as the old floor and deck did, with box colliders fitted to the slab, posts and bench, and to the deck, both rails and the bench. The shelter's slab is wider than the old floor, so it is centred on the pad: on its first placement its front edge reached past the pad, where the ground falls away, and the self-test caught Mio stopped by a 13 cm step. The shelter's whole mesh is a camera-only collider. The five signposts' lettering sits on the blank board on both faces. The ladder's walk box, hinge, trestle and swing are unchanged; only its mesh is new.
- **Self-test:** **521 checks pass** headless in `en`, `ja` and `zh_TW`, and graphically under Metal in `en` (`artifacts/tripo-batch2/logs/self-test-{headless-en,headless-ja,headless-zh_TW,metal-en}.log`). Normal walking still reaches the overlook deck and the shelter floor, and the ladder is still lowered from the terrace, walked down and up, and drawn up again by a restart. `just unit` passes 34.
- **Render cost** (`render_cost.gd`): draws 1223/1299/1304 at the village viewpoints (batch 1 recorded 1231/1307/1310), primitives 2.89M/2.70M/2.72M, CPU 0.80–0.83 ms. With the scene frozen, hiding batch 2's models (the shelter, overlook, six signpost models, ladder and 41 reused boulders) removes 43 draws and about 290k primitives at Cedar Pass (−8, −184), 18 draws at the overlook and 18 at the relay junction. Draw counts repeat exactly between runs; primitive counts drift by up to 120k at the overlook and the junction, so only Cedar Pass's is given.
- **Metal captures** (`artifacts/tripo-batch2/captures/` in Japanese, the Mac's own language, and `captures-en/` under `--lang=en`): the shelter from the footpath, under its eaves and from behind; the overlook, its bench and its plaque; each of the five signposts up close; and the ladder drawn up on its trestle and lowered, from the terrace and from the junction. Nothing floats or shows air under it, and the longest lettering, Komorebi's in English, fits inside the signpost's board frame.

## Tripo batch 1: the relay road's props — 2026-10-22

The relay road's last placeholder props are now Tripo models (250 credits, `ASSETS.md`): the boulder, the relay cabinet, the viaduct's pier and deck span, and the station road's barricade.

- **Placement:** the 13 rockfall boulders and the 27 at the cliffs' feet keep their positions and sizes, each resting its flat base on the lowest ground under its footprint, sunk 5% of its size. The relay's door faces the plaza with the Jade "Offline terminal" lit in its window, and the antenna mast stands behind it on the plinth. The nine piers reach from the deck down to 0.3 m under the plaza, or into the hillside, and the seven spans fill their 9 m bays, the bay over the road still missing. Three barricades close the station road at x 41. The piers, boulders, plinth, cabinet and barricades have fitted colliders (the old pillars and boulders had none); the spans, out of reach, still have none.
- **Self-test:** **521 checks pass**, headless and graphically under Metal, in `en` (`artifacts/tripo-relay/self-test-{headless,metal}-en.log`); the road east from the plaza still stops Mio at its barrier, and the relay check still reaches the relay from the plaza. `just unit` passes 34.
- **Render cost** (`render_cost.gd`): draws 1231/1307/1310, primitives 2.855M/2.661M/2.697M, CPU 0.88–0.97 ms. Hiding the new models in the village view removes 43 draws and 87k primitives (the viaduct 22 draws, the relay and barricades 7, the boulders 14); boulders are culled beyond 80 m. At the relay plaza (9, −158) the frame is 733 draws and 2.21M primitives.
- **Metal captures** (`artifacts/tripo-relay/captures/`): the relay from the front, beside its window, obliquely and from behind; the viaduct from the plaza, from either side and from under a span; the barrier from the road and close up; the rockfall from above and close up; and three scattered boulders. No model floats or shows air under it. One scattered boulder lies inside a quarry block, as its sphere did, and stays hidden there.

## Map redesign, phase 2: the relay road — 2026-10-22

The relay road between the river and the viaduct now runs 164 m (z −14…−178) through a block of mountain cut by trails, and Cedar Pass, the Cedar River with its valley and Komorebi moved 100 m north (the play area is now z −300…80). Everything is placeholder geometry or reused models; no Tripo, Codex or ElevenLabs credits were spent.

- **Layout:** `World.Trails` lists nine trails, each a polyline of (x, level, z) with a half width; `RelayGround()` makes each a level floor and raises the mountain between them, meeting at a cliff where floors touch at different levels. The junction just over the bridge; the east switchback up to the teahouse terrace on the cliff above the junction; the high road; the relay plaza under the broken viaduct; and the forest valley west from the junction to the old quarry's dead end. The station road leaves the plaza east beside the viaduct: the way in for the relay road's extension toward the station, closed in the prologue by a wooden barrier at x 41 (solid), a sign (`E · STATION / ROCKFALL · ROAD CLOSED`) and, behind it, a rockfall: the unpainted `Rockfall` trail is a talus ramp rising 4.2 m up the cutting's end, with thirteen boulders resting on the lowest ground under each.
- **Things on it:** the scatter (trees, boulders, grass and wildflowers) draws from its own generators (7207, 7211), and the countryside still draws, and drops, everything it once placed there, so the rest of the valley is unchanged. The countryside's first boulder is now its first one outside the relay road; the self-test pins it there. Lanterns every 15 m up the switchback and the high road, a signpost at the junction, the ruined teahouse (the Copper Kettle's Tripo model, `World.OldTeahouse`), quarry blocks and a sled, the remedy pouch on a crate, the relay and the viaduct.
- **Robots:** the three patrols guard the junction, the teahouse terrace and the plaza. Four scouts on `patrol.glb` (60 health, 0.86 scale, 60% damage, half the wander) watch the switchback's corner, the high road, the forest valley and the quarry; the mission counts only the patrols. A robot no longer pursues Mio on another level (more than 2.5 m above or below it), so the terrace patrol does not walk off its cliff.
- **Shortcut and pouch:** the teahouse ladder is hinged at the terrace's brow and, drawn up, lies back over the terrace on a trestle. Lowered from beside its hinge (`E` within 2.2 m of a point 1.8 m east of it and 1 m behind the brow), it swings up over the hinge and down at 37.5° to the junction and is walkable both ways. The pouch raises the remedies carried from 3 to 4. Both survive a recovery at the village; `Restart()` resets them.
- **Road paint:** `World.RoadGap()` goes into the terrain's UV2.y and the shader fades the paint from 2 to 3.3 m; the shader's copy of `RoadX` is gone. The minimap draws the painted trails across the relay road.
- **Unit tests:** `dotnet test tests/unit` passes 34. New: the paint runs unbroken from the shrine steps to Komorebi's hall; a flood fill from the square reaches no relay-road ground more than 2.8 m off a floor (the mountain above the cliffs); with the switchback's first leg blocked, the junction cannot reach the terrace and the quarry cannot reach the plaza. After the first Metal review: no step anywhere in the relay road's ground, walked in 5 cm strides along every metre line (it finds 286 on the version that review saw).
- **Self-test:** **521 checks pass headless** in `en`, `ja` and `zh_TW` in a cloud container with Godot 4.6.2 mono. New checks: the buildings per region; three patrols and four scouts; the walk up the switchback to the terrace, along the high road into the plaza and on to Komorebi; the drawn-up ladder blocks the junction and cannot be lowered from below; lowered from the terrace it walks down and back up; the pouch makes four remedies; both survive a recovery and reset on restart, even mid-swing; scouts are smaller and hit lighter; the quest completes with the scouts standing; the road east from the plaza stops Mio at its barrier.
- **Metal, first round (6b117b4, M1 Pro):** the self-test passed graphically with 519 checks. `render_cost.gd`: draws 1153/1216/1240 (phase 1: 1122/1065/1209), primitives 2.746M/2.507M/2.589M (phase 1: 3.200M/2.980M/3.122M), CPU 0.76–0.79 ms, 120 fps. Its captures found:
  - the drawn-up ladder standing as a free 10 m pole leaning back over the terrace: it now lies back on a trestle;
  - two straight trenches just outside the play area beside the relay road (3.9 m deep in the east, 1.5 m in the west), where the edge's 15–20 m ridges eased down to the uplands' 3.5 m before the cliff rose: an edge already 5–10 m up keeps its level, and the deepest closed hollow along both sides is now under 0.5 m;
  - a 0.5–0.7 m step across the mountain from (−62, −84) to (−3, −99), where the nearest point on the forest valley's trail jumped from one reach to another: `RelayGround()` now blends reach by reach rather than trail by trail;
  - a quarry block half in the wall and floating 1.2 m: it moved onto the floor, and each block now rests on the lowest ground under its corners;
  - a cedar pushing into the forest valley's wall: valley trees were kept within 3.8 m of the path.
- **Metal, second round (7a783d1):** the self-test passed graphically with 520 checks. `render_cost.gd`: draws 1144/1207/1232, primitives 2.722M/2.480M/2.570M, CPU 0.83–0.85 ms, 120 fps. All five fixes held: the drawn-up ladder lies about 17° back on its trestle, not buried at its hinge, and from the junction only its end shows at the brow; lowered, it rests from the brow onto the junction; every quarry block sits on the floor; along x = ±66 the ground rises outward and no hollow holds more than 0.12 m; the old crease line is a smooth, rounded ridge. It found:
  - the forest valley sparse, only two cedars left on its floor: its cedars are now placed along its path instead, 36 tries of narrow cedars (sugi only, 0.8–1.15 scale) 2.5–3.6 m either side, so it reads as a forest and their boughs keep off its walls;
  - cosmetic, left: the stone escarpment at x ≈ ±68, now standing on the relay road's high edges, runs ruler-straight for about 80 m; the broken viaduct reads as two gateposts with timber beams rather than a railway (placeholder geometry, for the art tasks).
- **Komorebi's region** now starts at z −232, where its level ground and its sign begin; gameplay screenshots on Metal showed the sign under the Cedar Pass banner.
- **Metal, third round (022393e):** the self-test passed with 521 checks (graphically in `en`, headless in `ja` and `zh_TW`). `render_cost.gd`: draws 1201/1264/1289, primitives 2.878M/2.646M/2.727M, CPU 0.77–0.80 ms, 120 fps; about 57 draws and 160k primitives more than the second round, most likely the valley's cedars. The station road's barrier, sign and boulders stand on the ground, the sign draws 封 in Traditional Chinese, the valley reads as a cedar-lined path with no bough in its walls, and at Komorebi's sign the banner reads Komorebi. It found:
  - the viaduct pillar at x 15.5 standing on the brow of the plaza's east cliff, its plaza side hanging up to 3 m over the slope (its mirror at x −11.5 by 1.3 m): each pillar now stands on the lowest ground under its footprint;
  - seven pairs of valley cedars 0.7–2.4 m apart, their trunks doubled: a cedar now keeps 3 m from the others, over 48 tries (26 stand, none closer than 2.4 m);
  - the rockfall, six boulders at the foot of the cut's end wall, reading as a cul-de-sac: seven larger boulders now heap up the end wall behind them;
  - cosmetic, left: the boulders are the stone atlas on spheres, like every boulder in the valley, until the rock outcrops art task.
- **Metal, fourth round (f53c966):** the self-test passed graphically with 521 checks. `render_cost.gd`: draws 1199/1262/1287, primitives 2.869M/2.636M/2.717M, CPU 0.80–0.81 ms, 120 fps. Every pillar is buried 0.5 m at its lowest corner, and the 26 valley cedars stand at least 3.07 m apart. It found:
  - the heaped boulders set at the ground under their centres, so three hung on the cut's end wall with up to 5 m of air under them and three sat on the plateau above: the cut now ends in a talus ramp (the `Rockfall` trail) and each boulder rests on the lowest ground under it;
  - four pairs of brow trees on top of the relay block 1–1.8 m apart: brow trees and valley cedars now share the 3 m spacing;
  - cosmetic, left: one cedar's long lower bough crosses the view at eye level mid-valley.
- **Metal, fifth round (0027dc3):** the self-test passed graphically with 521 checks. `render_cost.gd`: draws 1190/1253/1278, primitives 2.823M/2.590M/2.677M, CPU 0.77–0.81 ms, 120 fps (the thinned brow trees). The station road now reads as a road buried under a slide: the talus climbs from 4.3 m to a landing at 8.5 m and the thirteen boulders heap up it to the brow behind the barrier, none with air under it. The cliffs above the ramp leave the cut's end in a rounded grass hump 4–5 m above the block's brow, merging into the slope that rises east. Of the 92 trees on the relay block, none stands within 3 m of another.

## Map redesign, phase 1: the valley's natural edges — 2026-10-22

The valley is now closed by its own terrain, and its water follows the land. Everything inside the play area (|x| ≤ 64, z −200…80) keeps its place. No Tripo, Codex or ElevenLabs credits were spent.

- **Edges:**
  - Beyond the play area `Outside()` carries the edge's height outward into an 8–12 m cliff and the mountains behind it.
  - Under the mountains the ground eases within 12 m of the edge to a level 3.5 m upland, so the river beds no longer run on as straight trenches across the range (the first Metal review measured them at 3–4 m deep). Nothing at the edge carries on as a crease either: the second review saw faint lines running out from the play area's corners, where the old channel filling switched direction.
  - South-west of Hoshikawa the ground runs down a beach under the sea instead. Four rocky capes break the shore, each narrowing and sinking towards its tip. Further from the valley, the headlands ease into mountainsides instead of standing as sheer sea cliffs.
  - The `Valley boundary` boxes and the ridge mesh are gone. The machine-city silhouette stands behind the eastern range (x 150–174).
- **Water:**
  - Both valley rivers flow west.
  - The Hoshikawa springs at 35 m in a fold of the eastern range and bends down its slope as a torrent. It drops over two falls of about 6 m into its gorge, crosses the valley at sea level and enters the sea.
  - The Cedar River springs at 45 m just under the range's 52 m summit further north, runs straight down its fall line and falls 9 m and then 5 m into Cedar Pass. It leaves through a slot in the western hill and a canyon closed by a boulder choke, then runs south-west down its own valley to a mouth on the bay, 70 m west of the Hoshikawa's.
  - Every fall has straight reaches on both sides. In the first Metal review, a bend just above each fall let the upper gorge floor show through the curtain.
  - Deep gorges open into V-shaped valleys, and above the falls into broader mountain valleys.
  - The second Metal review found the headwater gorges dead straight with squared-off heads, like cut channels. Each headwater now follows the range's folds: the Hoshikawa its natural valley line, the Cedar its fall line, which it used to cross at an angle. The floors wander in width. A spring's ravine starts as a fold in the hillside and cuts down over its first 24 m, where the water appears. Where a reach would run with the hillside lower than its water, its bank stands as a 2 m levee instead of letting it spill.
  - The walls follow a level and distance smoothed over the course, so bends leave no creases on them. A fall's step crosses the walls near the river and fades out within about 20 m.
  - Steep reaches (17–43%) now read as white water. Seen from below they used to read as pale gravel roads: the shader measured depth vertically, and up a steep reach that comes to nothing, so the water was clear. Depth is now measured square to each cell's sloped surface, and reaches steeper than about 1 in 8 break into streaks racing downhill. From above, the fourth review saw those streaks change direction cell by cell; they now run along each reach, and neighbouring cells share their normals.
  - A reach's water fills whatever of its ground lies under its level within 16 m of its course and is joined side to side to it. Water near the Cedar's mouth used to stop short of its banks in 4 m steps. The third Metal review found a pool standing in a hollow beyond the Cedar's levee beside its upper fall, cut off from the channel; such hollows now stay dry. The fourth review still saw the hollow painted as wet mud, under a thin sheet of water that the 4 m cells carried across the levee: joining is now traced on 1 m cells even under the 4 m water, and outside the play area the wet band is painted only around water that is there.
  - Outside the play area, water is laid on the terrain's own 1 m or 4 m grid, so no shore can surface.
  - The only invisible walls are off the beach (0.5 m deep) and behind the boulder choke.
- **Rendering fixes from the two Metal reviews:**
  - The 4 m terrain's cells along the 1 m ground's edge fan out to its vertices, so the two meshes share their edge. The first review saw sky through cracks at the join, and the second saw a dark notch at the waterline where the skirt that replaced those cracks showed. The skirt is gone, and a 4 m water cell on the join now counts the 1 m vertices too.
  - The wet band at every waterline is painted per pixel from the ground's height above the water (`World.Shore()`, carried in the terrain's UV2), so its edge follows the ground's own contour. Painted per vertex, it zigzagged across the 1 m triangles on the canyon wall behind the choke; widening it on steep rock only reduced that, and the third review still saw a sawtooth there. Inside the valley the band along the river and brook is a little narrower than before, now exactly the 35 cm it was meant to be.
  - The fourth review found a dry ring round the paddies, where the ground just outside a floor read as far from water. Ground away from any water in the valley now reads as the band's edge, so a paddy's wet floor fades out across one cell, as it did before. Beyond the valley it still reads as far from water: there the same fade spread over a 4 m cell, and the fifth review saw 2–3 m brown halos round every gorge reach. The sixth then saw no wet edge at all on those banks, the grass showing through the shallow margins, because a 4 m bank vertex beside the water read as far from it too; ground within one 4 m cell of a reach's water and above its level now carries its own height up the band, as in the fourth version. The seventh found the ground under the Cedar's upper curtain painted as grass, showing through it, because no reach's water covers it; the ground under each fall's curtain and a metre either side now counts as joined, so it reads wet.
  - `terrain.gdshader` samples the atlas with gradients from the unwrapped uv. It stops at mip 3 and fades into each cell's mean colour by mip 5, so the dashed grid along tile edges on distant slopes is gone.
  - Rock is projected from whichever side faces it, so cliffs are no longer streaked.
  - The far sea planes run 2 km west and 1.3 km south of the range, past any view. From the Cedar mouth the second review saw the old plane's straight end.
- **Unit tests:** `dotnet test tests/unit` passes 32. The new ones check that:
  - rivers never run uphill;
  - each course ends in a valley river or the sea at its level;
  - no reach, steep ones included, runs dry;
  - a flood fill from the square cannot reach more than 16 m past the edge.

  The flood fill counts ground under 50° as standable, allows a 1.24 m jump step, lets anything steeper be slid down only, and treats the walls as blocking.
- **Self-test:** **502 checks pass headless** in `en`, `ja` and `zh_TW` (`SELF_TEST_PASS` each), in a cloud container with Godot 4.6.2 mono. The first and third to eighth versions also passed natively on Metal (M1 Pro, 502 checks each). The old "northern map edge remains physically closed" check is replaced. New checks:
  - both rivers flow west;
  - the sea is still and at the river's level, outside the play area;
  - four falls run the waterfall shader;
  - every course has gorge reaches;
  - a chest-height ray north of Komorebi hits `Terrain collision`, and no boundary box exists;
  - a chest-height ray west into a cove hits `Invisible wall` where the seabed is more than 0.4 m under the water.
- **E2E:** `dotnet test tests/e2e` passes 4 against the headless game (godot-e2e v0.1.2).
- **Render cost** (`render_cost.gd`'s three village viewpoints):
  - First version, on Metal: draws 1118/1062/1208, primitives 3.225M/2.995M/3.154M, CPU median 0.73–0.82 ms, 175–215 fps.
  - Second version (92696dd), on Metal: draws 1123/1069/1212, primitives 3.22M/3.00M/3.12M, CPU median 0.77–0.81 ms, 118–120 fps at the display's cap.
  - Third version (789aec2), on Metal: draws 1123/1066/1210, primitives 3.201M/2.980M/3.122M, CPU median 0.73–0.78 ms, 120 fps at the display's cap.
  - Fourth version (83d4cac), on Metal: draws 1122/1065/1209, primitives 3.200M/2.980M/3.122M, CPU median 0.72–0.78 ms, 120 fps at the display's cap.
  - Fifth version (9181132), on Metal: the same counts as the fourth to within 8 primitives, 120 fps at the display's cap.
  - Under Mesa's software Vulkan in the cloud, 1b7fd57 → the first version: draws 1047/1002/1118 → 1126/1085/1194, primitives 3.086M/2.981M/2.839M → 3.104M/3.009M/2.881M. This version's first viewpoint reads draws 1123, primitives 3.201M; the run timed out at 1 fps before the other two.
- **Captures:**
  - The first version's ten `review_map.gd` views were taken natively on Metal. That review found the trenches, the cracks at the join, the tile grid, the notched curtains, the rectangular coast and the Cedar outlet's canal-like route, all fixed above.
  - The second version's twelve views were taken natively on Metal. That review found the pale steep reaches, the straight headwater gorges, the creases on the gorge walls and at the corners, the notch and the zigzag at the join, the sea plane's end and the stepped water near the Cedar's mouth, all fixed above.
  - The third version's twelve views, on Metal, confirmed those fixes and found two things left: the cut-off pool beside the Cedar's upper fall and a reduced sawtooth behind the choke, both fixed above. It also noted that the steep reaches' outlines step a metre cell at a time, visible from mid-distance and from the air.
  - The fourth version's views, on Metal, confirmed the pool and the sawtooth gone and found the dry ring round the paddies, the hollow's mud and water sheet, and the streaks' patchwork, all fixed above.
  - The fifth version's views, on Metal, confirmed those three fixed and found the brown halos on the 4 m ground, fixed above.
  - The sixth version's views (b89a4c9), on Metal, confirmed the halos gone and the earlier fixes holding, and found the 4 m banks with no wet edge, fixed above.
  - The seventh version's views (dc8f44c), on Metal, matched the fourth's wet edge with the hollow still dry, and found grass under the Cedar's upper curtain, fixed above.
  - The eighth version's views (c3c164b), on Metal, with close-ups of both upper falls, confirmed wet ground under every curtain, with the rock beside each reading as spray-wet, and found nothing new.
  - Each round of fixes was checked in the same twelve views under Mesa's software Vulkan (lavapipe, `xvfb-run`), which shows shapes and placement only.
- **Not re-measured:** render cost after the fifth version. The sixth to eighth changed only the wet band's input, not the geometry.
- **Limits:**
  - The cliffs still use the stone atlas, so they read as coursed masonry. A cliff texture is the separate art task A1.
  - The cliff tops are sharp creases.
  - Distant terrain beyond mip 5 is each material's flat mean colour.
  - Steep reaches are sloped sheets of white water, not stepped cascades; their outlines step a metre cell at a time, and their streaks turn abruptly where one reach meets the next.
  - Where the 4 m water meets the 1 m water (x = ±104), as above the Cedar's upper fall, its edge steps 4 m at a time.
  - The Cedar's steep stone near bank in the village shows almost no wet edge: the band is 35 cm high, and that bank is nearly vertical.
  - Up close, the terrain's 1 m cells show as a row of small brown spikes along the foot of each fall's curtain.
  - From the air the capes are flat-topped shelves. From the ground they read as rocky headlands.
  - The machine city's boxes look like a bar chart when there is no fog.
  - No physical keyboard/mouse session is claimed.

## Old-model cleanup — 2026-10-21

Every authored (pre-Tripo) model leftover is removed except `villager.glb` and `patrol.glb`, which stay on purpose. No Tripo or Codex credits were spent, and no game code changed.

- **Kept:**
  - `villager.glb` (58 bones): Ren, Aki, Hana, Emi and Yui, the five residents with no `World.TripoResidents` entry.
  - `patrol.glb`: the three hostile robots.
  - Their Blender build: `build_characters.py` (patrol), `refine_humans.py` (villager) and `amber-iris.png`.
  - The 2D Mio key art and turnaround sheets, which are design references rather than models.
- **Removed:**
  - 28 textures (about 50 MB) that Godot had extracted from old GLB exports of Mio, Chiyo and KOMA-7. None is embedded in a current GLB, and a fresh `--import` recreated none.
  - Every authored-Mio texture (face, hair, skin, fabric and iris paint, with their generation records, material notes and turnaround landmarks).
  - The earlier dense Tripo Mio's two 4K textures.
  - The authored Mio's build scripts `mio_illustrated.py` and `mio_turnaround.py`.
  - The authored Mio's Blender QA scripts `check_mio_{eye_cheek,eye_rim,hair,lids,orbit_contour}.py` and `render_human_review.py`.
- **`refine_humans.py`:**
  - It now builds only the villager. Its hero (Mio) branches, scarf and sword are gone.
  - It saves `assets/source/villager.blend`. Previously it overwrote `characters.blend`, whose `HumanV2_mio` scene `import_tripo_mio.py` still takes Mio's sword from.
  - Built in a scratch copy with factory-startup Blender, the old and trimmed scripts give the same `villager.glb`: identical glTF JSON (apart from Blender's `.NNN` name suffixes), vertex, UV, weight, skin and animation data, and the same triangles with the same winding. Only the triangle order in three index buffers differs, and it differs between the old script and the committed GLB too.
  - The committed `villager.glb` is unchanged.
- **Checks:** `dotnet build` and a headless `--import` are clean. The self-test passes 500 checks headless in `en`, `ja` and `zh_TW` (`SELF_TEST_PASS` each). The last native Metal run passed 462 checks before the rebase onto the language PR and was not repeated. `just unit` passes 28 and `just e2e` passes 4.

## Komorebi revamp — 2026-10-21

Komorebi redone to Hoshikawa's standard with existing assets and one new Blender tree: no Tripo or Codex credits. Hoshikawa is unchanged. Its well, notice board, handcart, scarecrow and hasa rack moved into shared helpers that add the same nodes in the same order, and its seeded streams draw as before.

- **Houses:** `World.KomorebiHouses` places the five buildings through `Minka()` with Hoshikawa's styles and sizes:
  - the lodge is the thatched farmhouse;
  - the Mountain Clinic is the clinic;
  - the Weavers House is the workshop;
  - the Orchard Store is the kura;
  - the meeting hall is the hall.

  The lodge, clinic, weavers and store face the road. The hall faces down the road from its north end, its back at z −181.78, inside the level ground (z > −182). Komorebi's ground is level, so the houses have no pads. The old `House()` and its awnings, banner, chest and worktable are gone. Door paths run from the road to the lodge and the clinic, and one crosses the road from the weavers' door to the store's.
- **Residents:** Nao, Emi and Yui stand beside their door paths facing the road, and Toma faces the east lane. Their lines are unchanged.
- **Square:**
  - the basin and box benches became a Tripo well (the same colliders and camera-only roof as Hoshikawa's), a notice board and two bench props;
  - two stone lanterns flank the hall;
  - six lamps replace seven;
  - the north festival masts moved to z −166.
- **Courtyards:** each of the three courtyard keyaki has three shrubs in place of nine sphere plantings, drawn from Komorebi's own generator (seed 5101).
- **Orchard:** a new `kaki` persimmon tree from `tools/build_props.py` (2,368 / 2,576 triangles, keyaki bark and leaves, no new material). Rebuilding left every other tree GLB byte-identical. Each tree consumes three `rng` draws, as `OrchardTree()` did. Fourteen persimmons per tree hang on the crown's lower outside as merged spheres; the sphere canopies and stems are gone.
- **Packing station:** the box table became a Tripo handcart, three barrels and a hasa rack along the fence. Six strings of hoshigaki hang under the store's front eave.
- **Gardens:** a Tripo scarecrow stands in the nearer cabbage bed.
- **Self-test:** **500 checks pass headless** in `en`, `ja` and `zh_TW` (phase 4d had 385). The last native Metal run passed 462 checks before the rebase onto the language PR and was not repeated (Forward Mobile, Apple M1 Pro). The house checks now run over both tables, replacing "Komorebi keeps its buildings":
  - each house sits on level ground;
  - it is Tripo's textured, brightened style with its footprint on the ground;
  - its sign hangs under its eaves;
  - its eaves stop the camera but not the player;
  - its front wall stops the player.

  New checks:
  - the Komorebi well is checked like the village well;
  - both stone lanterns, the handcart, the notice board and the scarecrow are textured, brightened, grounded and solid;
  - there are nine persimmon trees and nine courtyard shrubs;
  - 126 persimmons hang inside the orchard's crowns, the lowest 1.37 m up;
  - Komorebi's trees are grounded and meet the ground round their trunks.

  The walk to each resident takes the new approaches. `just unit` passes 28 cases (new: Komorebi houses stand on level ground, off the road except the hall, and in the Komorebi region). `just e2e` passes 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`):
  - at the three Hoshikawa viewpoints, draws 1086/1034/1159 → 1044/986/1134 and primitives 3.124M/2.872M/3.023M → 3.204M/2.965M/3.083M (Komorebi is in view far up the valley);
  - an ad-hoc run at Komorebi (0, 4.6, −138) and (0, 4.6, −158): draws 350/193 → 303/173, primitives 1.39M/1.06M → 1.87M/1.35M;
  - CPU median 0.24–0.75 ms.
- **Captures:** before (b573c77) and after pairs, in native Metal, of 20 `review_revamp.gd` views, in `captures/komorebi-revamp/`:
  - the overview from the Cedar Bridge side, the road, the square, the well, the hall, the orchard, the persimmons, the packing station, the scarecrow and the beds;
  - each house from the front and through the gameplay camera under its eaves.
- **Limits:**
  - The signpost and the south festival masts are still boxes.
  - The persimmons are spheres, not part of the tree model.
  - The handcart carries Hoshikawa's rice bales.
  - The hall stands on the road's painted end.
  - The kura's eaves view looks down over its roof, as Hoshikawa's does.
  - No physical keyboard/mouse session is claimed.

## Languages: Japanese and Traditional Chinese — 2026-10-21

The game now runs in English, Japanese and Traditional Chinese (Taiwan wording, `zh_TW`). Every drawn string goes through `Localization`: UI text is keyed by its English wording and registered with the `TranslationServer`, dialogue by scene position (`Intro.1`). Game state (speaker, script, objective, region, resident names) stays English, so quests and the self-test do not depend on the language. The Japanese voice plays under all three.

- **Translations:** 70 dialogue lines and 121 UI strings per language, written by Claude, not by a native speaker. The Chinese kanji names (蓮 千代 秋 花 空 直 繪美 冬馬 結衣, 零, 天狼, 千代奶奶) are proposals marked **?** in `assets/dialogue/glossary.md`.
- **Language choice:** `--lang=` beats `user://settings.cfg`, which beats the OS locale. The self-test forces English unless `--lang=` is given. The menu buttons on the title and pause screens switch at runtime and save the choice.
- **Fonts:** Noto Sans/Serif JP and TC subsets (1.3 MB, OFL) built by `tools/build_fonts.py`. Each language uses its own face, so Han characters take the right regional shapes; the language buttons draw each name in its own face, and the subset includes those names (繁 and 文 were missing until a review found it; a machine with CJK system fonts had hidden it by falling back).
- **Unit tests:** `just unit` passes 27 cases (16 before). The new ones check that every string the code shows has a translation, that every beat matches the English script, that ja and zh_TW translate the same keys, that format placeholders survive, that no translation is left over from removed code, and the language choice order.
- **Self-test:** **423 checks pass headless in `en`, `ja` and `zh_TW`** (385 before; the 38 new ones cover glyph coverage, the language buttons' own names in their own faces, fixed-width boxes, wrapping, labels, buttons, which button holds focus on the title and pause screens, restart and language switching). `just self-test` and CI run all three.
- **Mutation check:** with a placeholder broken in `ui.zh_TW.json` and `Homecoming.7` deleted from `zh_TW.json`, three unit cases fail (beat coverage, placeholder match, ja/zh key parity); restoring both files passes all 27.
- **Captures:** `tools/review_languages.gd --lang=<code>` writes 14 views per language into `artifacts/i18n/<code>/`: title, both intro scenes, the Ren and Zero briefing, Hana and KOMA-7, Chiyo's narration, Nao's lodge, the patrol and village HUD, the pause menu, the defeat screen and the two homecoming scenes. They were taken with software GL in the cloud (Xvfb, `gl_compatibility`, Mesa llvmpipe), not Metal. I looked at the HUD, pause, defeat and dialogue views in Japanese and Chinese and found the panels, toast, menu buttons and text box holding their text with no overflow; English matches what it was.
- **Limits:**
  - No native-speaker review of either language.
  - No Metal or physical keyboard/mouse run of this change. A graphical run on the Mac is still to do.
  - Zero's six relay reminders have Japanese and Chinese text but no voice (`Prologue.Unvoiced`).
  - There is no `--lang=pseudo` mode.
  - `just e2e` was not run here; CI runs it.

## Mio polish, second pass — 2026-10-20

From the first pass's summary image the user asked for more polish. This pass took the flaws visible there.

- **Face:** flat-texture close-ups before and after show the pale patch and grey smudge beside her left eye, the strand strokes crossing both brows, pale squares on her right cheek and small cheek flecks gone. The first pass had filled from only the lightest skin; this one solves a smooth fill from the surrounding skin texels. Hair-strand faces at her left temple keep the bake's grey.
- **Grip:** the measured hilt ran along the hand, within 11° of the bone from wrist to knuckles, so the closed fingers wrapped nothing. The importer now fits a circle to each curled finger and seats the hilt through their centres, blade out of the index side. Blender close-ups in idle, guard, attack1 and walk show the hilt across the fist; in-game captures under Metal show the guard block held horizontally and the ready stance with the blade upright.
- **Ready stance:** the attack1 frame raised her left hand to her head. The stance now takes the held guard's left arm, at her waist; the combo sheet shows all three attacks starting and ending in it.
- **Dodge:** the roll spends less time lying on her back. Game frame 10 now samples source frame 34 (sitting up) instead of 32.4, and frames 11-15 give the rise the time. A first version jumped from source frame 26 to 34 in one game frame, turning her hips 107° in 40 ms (review on PR #10); the even speed-up keeps the largest per-frame hip turn at 64°, against 55° for even sampling.
- **Checks:** `check_mio_export.py` passes (65 bones, 12 clips, 47,980 triangles). After rebasing on main's environment revamp, **385 checks pass headless and in native Metal**, both `SELF_TEST_PASS`; `just e2e` passes 4 and `just unit` 16.
- **Evidence:** `artifacts/mio-polish/mio-polish2-summary.jpg`, `ingame2.jpg`, `selftest2-*.log`, `build2.log`; scripts in `artifacts/mio-polish/second-pass/`.

## Environment revamp, phase 4d boat and washing steps — 2026-10-20

Two Tripo props on the river's village bank: 80 credits, balance 475 → 395 (task ids and prompts in ASSETS.md). The river's course is unchanged. No building or character changed, and the seeded streams draw as before; only where they place is filtered.

- **Boat:** Tripo's flat-bottomed boat (7,854 triangles) floats at `World.BoatRest`, x −13, bow upstream. Its keel is 0.14 m under the water and 0.25 m over the bed, and every vertex is inside the river sheet, more than 5.5 m from the bridge. `World._Process` bobs it in place (2.5 cm heave, about 1.5° roll and 0.5° pitch on unrelated periods), and a box collider rides with it. A `field_post` stands at the water's edge 2.6 m upstream, with a box collider; two stretched `field_rail` lengths make the rope sagging to the bow.
- **Washing steps:** Tripo's steps (8,826 triangles) descend the higher bank at `World.Kawabata`, x 10. Four treads land at 0.50, 0.30, 0.11 and −0.09 m, and the slab at −0.30 m, 8 cm over the water. `HamletGround()` cuts the bank under the treads, blending in 0.35 m inside the walls. The river's edge at z −4 there is now 0.03 m, still 0.41 m over the water, and the highest edge anywhere is still −0.106 m. The colliders are a top-tread box, a ramp under the treads' nosings, a slab box and a sloped box for each wall.
- **Clearing:** `World.Landing()` keeps reeds and river stones off both spots. The river's reeds drop from 5,976 to 5,814 blades and its stones from 25 to 23; every draw still runs, so the rest keep their places. The Cedar River is unchanged.
- **Self-test:** **385 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; phase 4c had 379). The new checks, beside the river ones:
  - the boat is Tripo's textured, brightened model under 10k triangles, its keel under the water and over the bed, its gunwale 0.4 m above the water, all inside the river sheet and clear of the bridge;
  - it bobs in place within its 2.5 cm heave;
  - a ray meets its collider;
  - the mooring post stands on `Height()`, and its rope runs from the post to within 0.25 m of the hull;
  - the steps are Tripo's textured, brightened model under 10k triangles, their base under the bank or the water;
  - Mio walks from the bank down to the slab (−0.30 m) and back up to the bank (above 0.45 m), on the floor.

  The reeds check now also keeps the landings clear.

  The rig check for each Tripo resident's idle now seeks the clip to 0 before stepping it 1 s. `ActorVisual.Play(..., restart: true)` does not restart a clip that is already playing. The comparison therefore depended on how long earlier checks had run, and the boat's 20-frame bob check moved Chiyo's idle onto a matching pose.

  `just unit` passes 16 cases and `just e2e` passes 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`):
  - draws 1082/1030/1155 → 1086/1034/1159 (the two models and their shadows);
  - primitives 3.097M/2.827M/3.013M → 3.124M/2.872M/3.023M;
  - CPU median 0.69–0.75 ms;
  - fps capped at 120.
- **Captures:** before (45646c1) and after pairs, in native Metal, of six `review_revamp.gd` views, in `captures/hoshikawa-phase4d-boat-steps/`:
  - new: boat-bank, boat-far, kawabata-bank and kawabata-far;
  - river-bridge and bridge-village-bank.

  Two after-only close-ups: boat-close, and kawabata-close with Mio on the slab. `pipeline.jpg` puts the Codex references beside Tripo's previews.
- **Limits:**
  - The boat only bobs. It does not drift on the current, its rope does not move with it, and it cannot be boarded.
  - The washing steps' collision is a ramp, so walkers glide down rather than step.
  - No water ripples round the boat or the slab.
  - No physical keyboard/mouse session is claimed.

## Environment revamp, phase 4c bridges and banks — 2026-10-20

Both river bridges rebuilt and the river banks dressed, with no Tripo credits spent and the river's course unchanged. No building, character or existing seeded scatter stream changed.

- **Bridges:** `World.TimberBridge()` builds both from props:
  - 21 and 33 `plank` boards (new, 12 triangles, one atlas board wide and one tile long, so no seam crosses the deck), each jittered and every other one turned end for end (own generator 4441);
  - three `field_rail` log stringers, and a log cap on each pair of stone piers;
  - `field_post` posts every 2 m, with a top rail and a knee rail each side.

  The walkers' colliders are the flat bridges' own: one slab with its top at the old deck height (0.82 m and 4.1 m) and a box along each top rail. The stone piers, now footed 0.4 m into the ground, are solid.
- **Stone bridge:** `Height()`'s causeway now stops at the terrain mesh's z −13 and −3 rows, so the river runs open under the deck. Two stone abutments hide the one-metre slopes down to the natural banks, and two bents of piers stand in the water. Under the deck the bed is 1.5 m below the water.
- **Banks:**
  - The Cedar River gets reeds (own generators 4451/4455; 2,538 blades) at its waterline, clear of the Cedar Bridge's embankments.
  - Both rivers get pebble spills just above the waterline and the odd half-sunk rock just below it (own generator 4461): 15 along the Cedar River and 25 along the river, clear of both bridges and the brook's mouth.
  - The waterline search is now `Waterline()`, shared with the river reeds, whose 5,976 blades are unchanged.
  - Pebble spills, half-sunk rocks and bank stones now get numbered names, so the water wheel's clearance check sees every one, not just the first.
- **Self-test:** **379 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; phase 4b had 375). The new checks:
  - each bridge is its planks on three stringers over stone piers, footed at least 0.3 m in the ground and under the deck;
  - a ray meets the stone bridge's deck at 0.82 m over a bed more than 1 m under the water;
  - the Cedar River's reeds stand only where it holds water and clear of its bridge;
  - more than ten stones line each river, none within 5.5 m of a bridge.

  The baked-props check now lists the plank. The terrain continuity check's bridge exemption now covers the approaches dropping into the river. Both existing walks still cross the decks: village to countryside, and relay over Cedar Bridge into Komorebi (deck floor ≥ 3.8 m). `just unit` passes 16 cases and `just e2e` passes 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`):
  - draws 1083/1032/1157 → 1082/1030/1155;
  - primitives 3.066M/2.794M/2.984M → 3.097M/2.827M/3.013M (+1.0–1.2%, the river stones);
  - CPU median 0.69–0.74 ms;
  - fps read 120/120/121, capped again on this run, so not comparable with phase 4b's.
- **Captures:** before (10089fe) and after pairs, in native Metal, of eight `review_revamp.gd` views, in `captures/hoshikawa-phase4c-bridges-banks/`:
  - river-bridge;
  - new: bridge-village-bank, bridge-far-bank and bridge-deck;
  - cedar-river;
  - new: cedar-bridge-west, cedar-banks and cedar-deck.

  The wet gravel banks read along the Cedar River's water.
- **Limits:**
  - The Cedar River is dry from x ≈ −56 to −2. The hill at (−29, −116) lifts its bed up to 3.7 m above the 0.7 m water sheet, which runs buried under it. Reeds and stones skip that stretch. This predates phase 4c and is left for the river-course decision.
  - The deck slab is one collider, so the planks' gaps and jitter are visual only.
  - No physical keyboard/mouse session is claimed.

## Environment revamp, phase 4b water wheel and scarecrow — 2026-10-20

Two Tripo props for the fields: 80 credits, balance 555 → 475 (task ids and prompts in ASSETS.md). No building, character or seeded scatter stream changed.

- **Water wheel:** Tripo's wheel (8,196 triangles after `tools/cut_glb.py` removed a stray floating log) turns in the brook beside the sluice at `World.WheelAxle`. Its 1.3 m rim dips 0.29 m under the water and clears the bed. `World._Process` turns it at the brook's flow speed over its radius (0.35 rad/s), its bottom moving downstream with the water. Crossed `field_rail` legs cradle the axle, standing on the brook bed and at the far waterline through `Height()`; a new `trough` prop carries its water over the sluice board to the channel on two posts. The wheel has a cylinder collider; the legs, trough and posts have box colliders. One pebble spill and one bank stone that stood in its frame are dropped (the pebbles' draws still run, so the others keep their places); the reeds already skipped the sluice's stretch.
- **Scarecrow:** Tripo's scarecrow (8,489 triangles) stands in paddy 1 at `World.Scarecrow`, facing the fields' fence opening, with a pole collider. The rice hills within 0.6 m of its pole are left out after their draws.
- **Self-test:** **375 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; phase 4a had 368). The new checks, beside the paddy and brook ones:
  - the wheel turns, its bottom moving downstream (7.5 cm in 10 frames, on the 1.3 m rim);
  - the wheel is Tripo's textured, brightened model under 10k triangles, its rim at least 0.2 m under the water and every vertex at least 5 cm over the terrain mesh;
  - its four legs and two trough posts stand on the ground;
  - a ray meets its collider at the rim;
  - no reed, pebble spill or bank stone stands inside it;
  - the scarecrow stands in a paddy, with no rice blade within 0.35 m of its pole;
  - the Tripo props loop now covers the scarecrow too: textured, brightened, under 10k triangles, grounded within 5 cm, 1.7 m tall and solid.

  The baked-props check now lists the trough. The brook edge burial (−0.170 m), river edge, brook mouth, footbridge and z 33 climb-out checks all still pass. `just unit` passes 16 cases and `just e2e` passes 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1083/1032/1155 → 1083/1032/1157. Primitives 3.068M/2.794M/2.953M → 3.066M/2.794M/2.984M; the shrine viewpoint sees the wheel. CPU median 0.69–0.77 ms. Fps read 193/238/208, now uncapped, so it cannot be compared with phase 4a's capped 120.
- **Captures:** before (6d139eb) and after, in native Metal, of `review_revamp.gd`'s paddy-sluice and paddies-wide views, and three new after-only views: water-wheel (from the bank below it, with the trough), water-wheel-far (from the far bank, its legs in the brook) and scarecrow. `captures/hoshikawa-phase4b-wheel-scarecrow/` holds them, with the Codex references beside Tripo's previews in `pipeline.jpg`.
- **Limits:**
  - The trough is dry, and no water falls from the wheel's buckets or the trough's spout.
  - The trough and its posts block the bank path between the brook and the fence at z 37; the brook bed and the fields' fence opening are the ways round.
  - The wheel's frame is the fence's timber props, not part of the Tripo model.
  - No physical keyboard/mouse session is claimed.

## Environment revamp, phase 4a water and fields — 2026-10-20

The river, brook and farm fields, with no Tripo credits spent. No building, character or seeded scatter stream changed.

- **Water:** `water.gdshader` is rewritten for the river, the brook and the Cedar River. It reads the depth texture for the water depth under each pixel, giving clear shallows over the bed, blue-green depths, a soft shore fade and a thin foam band. Flowing ripple normals drift along X on the rivers and down the brook toward its mouth (`flow` per material), with a fresnel sky reflection. The old stripes are gone. In native Metal (Forward Mobile) the depth texture works: the captures show shallow edges over gravel and deep teal mid-river. Headless runs draw nothing, so there the shader only compiles. Its no-depth fallback (water reads 2 m deep, the old opaque look) was not exercised. The per-vertex wave is still 3.5 cm and every edge stays buried: brook edges 17 cm, river edges 10.6 cm, and the brook mouth still sits on the river's edge vertices.
- **Banks:** the terrain's vertex red is dryness from `World.Shore()`. `terrain.gdshader` paints wet earth darkening to gravel within 35 cm above each waterline, and on the paddy floors. The road constants are untouched and `TerrainTest` passes.
- **Dressing:** reeds in clumps along the brook and both river banks, clear of the stone bridge, the footbridge, the footpaths and the sluice (5,976 blades; own generators 4421/4425). There are 21 pebble spills at the brook's waterline and six half-sunk rocks mid-stream, clear of the footbridge and the z 33 climb-out (generator 4410). The bank stones, stepping stones and footbridge are kept.
- **Paddies:** `World.Paddies` holds four 6.2 × 8.4 m paddies. `Height()` levels each one 6 cm below the lowest ground it covers: −0.057 / 0.100 / −0.055 / 0.167 m, terraced up the slope toward +X. `RiceFields()` lays the aze as a 0.25 m heightfield over the terrain mesh, crests 25 cm above the higher ground beside them, with a trimesh collider you can walk on. Each paddy has its own still water (`paddy.gdshader`: sky sheen, muddy margin, faint ripples) 8 cm over a wet mud floor. There are 520 rice hills of two or three jittered tufts in two tones: `Grass("Rice")` keeps seed 2207, the paler hills are 2219, and the hill layout uses generator 2213. Aze grass uses 4431/4433. An irrigation channel runs from a sluice board on the brook bank, through a gap in the x 24 aze, into paddy 2 (x 24.4–30.6, z 30.4–38.8). A hasa rack of straw sheaves stands at z 40.7, beyond the paddies' z 39.2 aze, with a box collider.
- **Fences and beds:** `Fence()` places weathered post and split-rail props. `Merge()` bakes them, and their colliders are separate bodies, since a rail is stretched to its span. The node names stay `Fence post` and `Fence rail N` (148 rails), and the rail check now measures each rail's mesh bounds. Komorebi's beds grow 32 cabbages and 48 daikon in place of the sphere crops.
- **Self-test:** **368 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; phase 3 had 360). The new checks:
  - all three sheets run the water shader, and the brook flows toward its mouth;
  - each paddy floor is level within 1 mm under its still water, with the aze cresting at least 17 cm above it (four checks);
  - the aze never sit more than 2 cm under the terrain mesh;
  - a ray onto the middle aze hits its collider;
  - the reeds keep off the footpaths and both bridges.

  The baked-props check now lists all thirteen Blender props. The fence-collision, rice-field route, footbridge, brook climb-out, garden-soil and first-boulder checks all still pass. `just unit` passes 16 cases (new: `PaddyFloorsAreLevel`) and `just e2e` passes 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1071/1029/1140 → 1083/1032/1155. Primitives 2.992M/2.749M/2.853M → 3.068M/2.794M/2.953M (+1.6–3.5%), from the rice, reeds, aze grass and props. CPU median 0.70–0.76 ms. Fps read 119–120 in every run this session, including one with the old water shader swapped back in, so the cap is the display, not this change. It cannot be compared with phase 3's 207–252.
- **Captures:** before (a15e599) and after, in native Metal, from the same points. These are `review_revamp.gd`'s new river-bridge, brook-close, paddies-wide, komorebi-beds and cedar-river views and the existing rice-paddies, plus `review_hamlet.gd`'s river, brook-bridge, brook-mouth, overview and east row. New after-only views show the paddy sluice and the hasa rack. `captures/hoshikawa-phase4a-water-fields/` holds the pairs.
- **Limits:**
  - The channel water is a flat strip 4 cm over the ground, not carved into `Height()`: the 1 m terrain mesh cannot hold a 60 cm ditch. It reads as a narrow grey ribbon.
  - The pebbles, rocks, reeds and sluice have no collision.
  - The Cedar River got the shader and wet banks but no reeds.
  - The hasa rack holds straw while the rice is green.
  - No physical keyboard/mouse session is claimed.

## Environment revamp, phase 3 houses — 2026-10-20

The other five Hoshikawa buildings (Kisaragi Workshop, Seed & Grain, Village Assembly, Hoshikawa Clinic, Mori Farmhouse) are now Tripo models, placed with the teahouse by one generalised `Minka()`. Five image-to-model calls, 40 credits each, no retries: 200 spent, 555 left. No character or terrain landform changed; four table centres and sizes did (ASSETS.md).

- **Captures:** `tools/review_revamp.gd` gained, per house, a front view, a 45° oblique view and the gameplay spring camera half a metre out from its front wall. `tools/review_hamlet.gd` gained a west-row view. These and the square, east row and overview were taken before (668b06e's code, identical to bbd7b10's) and after, in native Metal, framed from the same points. `captures/hoshikawa-phase3-houses/` holds the before/after pairs and a pipeline sheet per house (reference, Tripo preview, before, front, oblique, eaves).
- **Models:** 16,575 / 16,866 / 15,939 / 16,360 / 15,764 triangles (workshop, kura, hall, clinic, farmhouse) with 2048² maps, all under the 20k budget. Each stands on its pad, every vertex within 10 cm of its base on `Height()`'s level ground.
- **Eaves:** the self-test measures the camera-layer hit straight up from beside each sign: workshop 3.67 m, kura 3.05 m (its door hood), hall 4.10 m (its porch ceiling; the main eave is 3.6 m), teahouse 4.02 m, clinic 3.69 m, farmhouse 2.91 m. Only the teahouse and the hall's porch reach the brief's 4 m: at 4 m the other walls would be 12–14 m wide. In the eaves captures the spring arm stops under the workshop, hall, clinic and farmhouse eaves. The kura's eave overhangs only about 0.4 m, so the camera rises past it, as it did past the `Minka()` kura's.
- **Self-test:** **360 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; the pilot fix had 355). The five archetype checks became the teahouse's model check for every house: under 20k triangles, textured and tinted, taller than 6 m, footprint on the level pad. The eaves check now casts from beside each sign and asserts the hit is within 0.3 m of the table's eave height. The wall check, which only the teahouse had, runs for all six and stops at the model's front wall within 10 cm. The decks-and-steps check became a check that each of the four pots stands within 3 cm of the deck or ground under it. All four village corridors stay clear and the water edges stay buried. Both runs exit 0 with `SELF_TEST_PASS`. `just unit` passes 15 cases, `just e2e` 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1127/1071/1216 → 1071/1029/1140, since the timber frames' merged cells and roof meshes are gone. Primitives 2.773M/2.563M/2.642M → 2.992M/2.749M/2.853M (+7–8%), from the five 16k-triangle models in the colour and shadow passes. CPU median 0.68–0.75 ms; fps 207–252.
- **Limits:** the hall's front view has the well in the foreground, as before. The workshop model is open at its doorway, with its interior modelled; the walls box keeps the player out. No physical keyboard/mouse session is claimed.

## Environment revamp, phase 3 pilot fix — 2026-10-20

The user reviewed the pilot and asked to fix only the teahouse's eaves camera and its floating sign and lantern. No Tripo calls; the other five buildings are unchanged.

- **Eaves camera:** the model is re-imported at 7.2 m (was 5.93 m) from the same `teahouse-tripo-2k.glb`. Its eave underside is now about 4.0 m up at the front (was 3.3 m; the Minka's was 4.1 m). In the eaves-under view the spring arm again frames Mio from above the sign, as it did under the Minka eaves. I didn't raise the camera-only stop above the 3.3 m eave instead, because the camera would then sit inside the model's roof.
- **Sign and lantern:** the sign hangs at 3.2 m on two cords up into the eave, and the chochin hangs on its own cord with dark rims. Front close-ups show both cords meeting the eave beam.
- **Fit:** the walls are 9.7 × 6.5 m and stay on the pad's level apron. The roof (12.1 m) overhangs the apron's edge, so the teahouse check now tests the model's footprint, its vertices within 10 cm of its base, against `Height()`, instead of the whole bounding box. The tea bench, umbrella and stepping stones keep their places, since the front wall did not move. All four village corridors stay clear.
- **Self-test:** **355 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro). The wall check also asserts that the camera-layer eave over the front is more than 3.8 m up. Both runs exit 0 with `SELF_TEST_PASS`. `just unit` passes 15 cases, `just e2e` 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1127/1071/1216, unchanged; primitives 2.772M/2.561M/2.641M → 2.773M/2.563M/2.642M from the cords and rims. CPU median 0.79–0.89 ms.
- **Captures:** the teahouse front and oblique, the three eaves views, the dialogue background and the east row, before (7c50cdf) and after, in native Metal.

## Environment revamp, phase 3 pilot — 2026-10-20

One Tripo building, The Copper Kettle teahouse, replaces its `Minka()` version. The other five Hoshikawa buildings stay on `Minka()` for comparison. No character, terrain or pad changed.

- **Captures:** `tools/review_revamp.gd` gained a front and an oblique view of the teahouse, framed from the ground at its centre. These, the three eaves spring-camera views, the dialogue background and the `review_hamlet.gd` east row, square and overview were taken before (5bb7119's code) and after, in native Metal.
- **Model:** 16,282 triangles with 2048² maps, 5.93 m tall against the Minka's 7.2 m to its ridge. In game it stands on its pad, inside the pad's flat apron, and its front wall is where the old one was. Its eaves are lower: their underside is about 3.3 m up at the front, against the Minka's 4.1 m. In the eaves-under view the spring arm now stops right behind Mio, because it meets that lower eave sooner.
- **Self-test:** **355 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; phase 2b had 354). For the teahouse, the archetype check is replaced by a model check: under 20k triangles, textured and tinted, grounded on the pad, taller than 5.5 m, and its bounds inside the pad's flat apron. The sign check now casts up against every array mesh under a building instead of meshes named "roof", so for the teahouse the first face above the sign must be the model's eave underside. The eaves check is unchanged and passes against the model's trimesh. A new check casts at the front wall on layer 1 and stops at the model's wall line (3.5 m). Both runs exit 0 with `SELF_TEST_PASS`. `just unit` passes 15 cases, `just e2e` 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1139/1071/1230 → 1127/1071/1216, primitives 2.72M/2.57M/2.60M → 2.77M/2.56M/2.64M. The Minka teahouse's merged material cells and its roof mesh cost more draws than the one model. Its 16k triangles, drawn in the colour and shadow passes, add up to 2% primitives where it is in view. CPU median 0.82–0.91 ms; fps 182–197.
- **Limits:** the other five buildings are still `Minka()`. No physical keyboard/mouse session is claimed.

## Environment revamp, phase 2b — 2026-10-19

The Tripo well and the cedar props (benches, lamps, barrels) are brightened. Three more Tripo models replace box-built props: the stone lantern (all four), the handcart and the notice board. No character, building or terrain changed.

- **Captures:** `tools/review_revamp.gd` gained three views framed from the ground under the prop: a village lantern, the cart and the notice board. All 22 views were taken before (4a1de3e) and after, in native Metal.
- **Models:** 7,748 / 8,168 / 7,605 triangles with 2048² maps. Tripo previews and in-game views from front and back show no baked-texture errors. The first capture showed the notice board's blank back to the road, so it was turned 180°.
- **Self-test:** **354 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; the pilot had 348). The six new checks cover each placement: under 10k triangles, textured and tinted, standing on `Height()` within 5 cm at the expected height, and solid to a ray at hip height. Both runs exit 0 with `SELF_TEST_PASS`. `just unit` passes 15 cases, `just e2e` 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1140/1072/1230 → 1139/1071/1230, primitives 2.63M/2.48M/2.50M → 2.72M/2.57M/2.60M. Each Tripo model adds a draw, which roughly offsets the merged primitive cells it replaced. The extra ~47k triangles, drawn in both the colour and shadow passes, account for the primitives. Four lanterns did not justify a MultiMesh. CPU median 0.72–0.80 ms; fps 150–241.
- **Limits:** the plant pots, field fences and Komorebi's benches are still box-built. The lanterns' paper screens no longer glow. No physical keyboard/mouse session is claimed.

## Environment revamp, phase 2 pilot — 2026-10-19

One Tripo prop (the village well) and five Blender props (lamp, bench, barrel, bamboo fence post and bay) replace box-built versions. No character, building or terrain changed.

- **Captures:** `tools/review_revamp.gd` gained seven fixed prop close-ups (two stone lanterns, the well, a bench, a street lamp, stored barrels and the bamboo fence). Their before shots were taken on the phase-1 build from the same coordinates, in native Metal.
- **Well:** the Tripo model has no baked-texture errors (renders from four sides and of its maps). In game it stands on `Height()` within 5 cm, its posts block the player, and its roof stops the camera. It reads darker than the surrounding props because Tripo's albedo is dark.
- **Props:** all five are baked by `Merge()` (2,382 static primitives and props into 244 meshes). Node names and colliders are unchanged, so the `Plant pot` and `Fence rail` checks still pass without edits. The bench reads very dark, because the cedar atlas cell is dark yakisugi.
- **Self-test:** **348 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; phase 1 had 345). The three new checks cover the baked props, the well's model and the well's collision. Both runs exit 0 with `SELF_TEST_PASS`. `just unit` passes 15 cases, `just e2e` 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1126–1129/1045/1212 → 1140/1072/1230, primitives 2.59M/2.48M/2.47M → 2.63M/2.48M/2.50M. That is +11 to +27 draws, from the props' three materials plus the well's own material, which is not merged. A first pass with stone and rope materials cost 1159/1092/1253, so those two were dropped. CPU median 0.74–0.82 ms; fps 119–120.
- **Limits:** the stone lanterns, plant pots, field fences and Komorebi's benches are still box-built. No physical keyboard/mouse session is claimed.

## Environment revamp, phases 0 and 1 — 2026-10-19

Vegetation, light and the camera at the eaves, so the environment matches the Tripo characters. No character model changed.

- **Captures:** `tools/review_revamp.gd` (twelve close-ups, including the spring camera at the tea house eaves and a dialogue background) and the nine `review_hamlet.gd` views, before and after, from the same viewpoints in native Metal. One close-up viewpoint was moved after the first pass, because it sat inside the workshop; its before shot was retaken from an `origin/main` worktree. Comparisons are in `artifacts/hoshikawa-revamp/compare/`.
- **Foliage:** the new atlas's alpha is clean: corners 0, no blue-tinted opaque pixels, 77–81% of each sprite's visible pixels fully opaque. Close up, the sakura reads as small blossoms, not large torn-paper flowers. Two artifacts were traced and removed. One was a dotted pattern on the cards: shadow acne from cards self-shadowing, plus alpha-to-coverage dithering cards that were faded edge-on. The other was a brown core on backlit crowns, where shadows blocked the transmitted light. Crowns now cast but do not receive shadows, and alpha-to-coverage was dropped.
- **Seeded streams:** `countryside scatter is unchanged` still passes (first boulder pinned). Meadow seed positions keep their `rng` draws. Extra tufts and colours come from per-field generators. `villageRng` keeps its draws, and nothing draws from it after the lawn loop. The rice plants never drew from a stream.
- **Camera:** in the eaves shots the spring arm now stops under the tea house roof instead of rising through it. A new check per Hoshikawa building casts up from under the front eave: the camera layer is hit and layer 1 is not.
- **Self-test:** **345 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro; main had 339 — the six new ones are the eaves checks). Both exit 0 with `SELF_TEST_PASS` and no shader errors. `just unit` passes 15 cases, `just e2e` 4.
- **Render cost** (`render_cost.gd`, `--disable-vsync --fixed-fps 60`): draws 1164/1098/1246 → 1126–1129/1045/1212, primitives 2.25M/2.21M/2.15M → 2.59M/2.48M/2.47M (+12–15%), from denser tree crowns and blade grass. Grass casts no shadow and its chunks drop beyond 90 m. CPU median 0.7–0.9 ms; fps is unchanged within run-to-run noise. The first viewpoint now varies by up to 3 draws between runs, likely a grass chunk at its visibility-range edge.
- **Limits:** the distant ridge mesh and the terrain textures were not changed in this phase. No physical keyboard/mouse session is claimed.

## Mio movement and combat polish — 2026-10-18

The user found the jump looked unwired, walking too fast, the dodge too short and the attack combo jerky. They also asked for a sword grip, the face strokes, the render-cost rise and attack2's timing.

- **Jump:** it was wired. Tripo's preset hops with straight legs, so once its height was removed the airborne frames looked like standing. `review_jump.gd` (its bone names updated for the new rig) now shows a crouch at takeoff, knees tucked in the air and a crouch on landing.
- **Walk and run:** walking drops from 4.3 to 2 m/s. In a game probe of planted-toe speed, the walk's foot slide fell from 3.09 to 0.36 m/s and the run's from 5.13 to 1.86 m/s. Tripo's run is a jog, so at 7.8 m/s some slide remains.
- **Dodge:** the whole 1.6 s roll used to be squeezed into 0.42 s. It now plays crouch, roll and rise in 0.6 s, at 7 m/s, so the distance is unchanged (4.2 m). Invulnerability is 0.4 s and the cooldown 0.85 s.
- **Combo:** Blender renders show all three attacks starting and ending in the same ready stance. The fastest right-hand frames are 7 of 15 for attack1 and 8 of 20 for attack3. attack2's short backhand spans frames 2–11 around its hit at about frame 7.
- **Grip:** close renders in idle, walk, guard and attack1 show the right fingers wrapped round the hilt.
- **Face:** before/after flat-texture renders show the cheek strokes, the dark band beside her left eye, the nose-bridge streak and smaller marks gone. A slightly paler patch remains beside her left eye.
- **Render cost:** primitives are unchanged from the previous build. The rise since the 65-bone rig was traced to level-of-detail choice. Old and new Mio meshes have identical LOD levels and the same mesh bounds. At the default LOD bias, Godot now draws the full-detail mesh (239,794 primitives per frame for Mio, against 121,334 before). At bias 0.01 both builds draw the same 2,030,620. Nothing is broken, and the change was left as it is.
- **Self-test:** `camera-relative walking` now expects 1.5–2.5 m in a second. **339 checks pass headless and in native Metal** (main had 339). Both exit 0 with `SELF_TEST_PASS`; the native log has no input restores. `just unit` passes 15 cases and `just e2e` 4, including Mio's steering test at the slower walk.
- **Evidence:** `artifacts/mio-polish/`.

## Zero's Japanese voice — 2026-10-18

- **Audio:** 18 Koume mp3s (eleven_v4, 44.1 kHz mono, 2.4 MB) in `assets/audio/voice/ja/Zero/`, one per Zero beat, each imported as `AudioStreamMP3`. `python3 tools/build_voice.py --check` passes for all 31 Japanese lines.
- **Self-test:** the voice-file check now covers all 31 Mio and Zero beats. Zero's opening line plays `Zero/Intro.0.mp3`, Mio's reply cuts it off and plays her own, and Ren, who has no voice files, stays silent. **339 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro); both runs exit 0 with `SELF_TEST_PASS` and no leak or error output.
- **Limits:** as for Mio's voice, the checks confirm which file plays, not how it sounds; no native-speaker review and no physical keyboard/mouse session.

## Unit and e2e test suites — 2026-10-18

- **Local runs:** in a Linux cloud container with Godot 4.6.2.stable.mono.official and .NET SDK 8.0.131: `just unit` passes 15 cases in under a second, `just e2e` passes 4 cases in about 30 s (one headless game start each), and the existing self-test passes 338 checks headless on Linux in 20 s.
- **CI:** the first GitHub Actions run of PR #8 (ubuntu-latest, Godot 4.6.2 from `chickensoft-games/setup-godot`) passed all three suites: 15 unit cases, `SELF_TEST_PASS` with every check, and 4 e2e cases in 26 s. The e2e job took under three minutes with an uncached import and then saved `.godot/imported` (480 MB) for later runs.
- **Mutation checks:** shifting a terrain-shader road constant, inserting an intro line before Mio's voiced beats, moving `NightFalls` and moving the clinic onto the road each fail the matching unit test; letting Escape only pause, and reversing Mio's forward input, fail the pause and steering e2e tests, which leave `scene_tree.json`, engine logs and process output under `test_output/`.
- **Limits:** e2e runs headless, so failure artifacts carry no screenshot. A windowed run under Xvfb with software Vulkan (llvmpipe) did not reach its first capture within four minutes, so CI does not attempt rendered runs; the Metal graphical self-test stays a local check. E2E input is engine-injected; no physical keyboard/mouse session is claimed.

## Mio's Japanese voice — 2026-10-18

- **Audio:** 13 Yuki mp3s (eleven_v4, 44.1 kHz mono, 1.1 MB) in `assets/audio/voice/ja/Mio/`, one per Mio beat, each imported by Godot as `AudioStreamMP3`. `python3 tools/build_voice.py --check` confirms `ja.json` still matches `Prologue.cs`.
- **Self-test:** five new checks. Every Mio beat in a named scene has an mp3 longer than half a second. Zero's opening line plays nothing. Mio's reply plays `Intro.1.mp3` and keeps playing once its text is completed. The homecoming plays `Homecoming.6.mp3`. Esc stops the voice. **338 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro); both runs exit 0 with `SELF_TEST_PASS` and no leak or error output.
- **Limits:** the checks confirm which file plays and that the player reports playing; nobody listened to the in-game mix during the run, and the Japanese readings were not reviewed by a native speaker. No physical keyboard/mouse session is claimed.

## Mio's Tripo Studio clips — 2026-10-16

The user rigged the low-poly Mio in Tripo Studio and made her clips there. Two bridge sends and one FBX download carried no animation or an incomplete set; the third bridge send held all fifteen actions.

- **Preservation:** the bridge scene was saved unchanged with `save_as_mainfile(copy=True)`. The open session was not edited.
- **Identification:** six frames of every action were rendered and the right hand's path was traced, to match each action to its prompt. The weak first attack1 and the unused slash and standing_relax presets were set aside.
- **Same mesh:** the animated send's vertices and UVs equal the first send's exactly, so the repaired textures apply unchanged.
- **Timing:** each clip keeps the previous clip's length. Measured in the exported game copy, the fastest right-hand frame is 7 of 15 for attack1 (hit at about 6), 5–6 of 16 for attack2 (about 7), 8 of 20 for attack3 (about 8) and 12–16 of 31 for skill (about 17).
- **GLB audit:** `check_mio_export.py` passes: 65 bones, 12 clips, 47,980 triangles, maximum skin weight-sum error 9.69e-8, exact embedded base-color and normal bytes. The GLB is 8.6 MB.
- **Poses:** Blender renders of all 12 clips beside the previous ones, and close renders of the sword hand in idle, walk, guard and attack1, show the sword held in the right palm.
- **Self-test:** the player rig checks now expect 65 bones and Mixamo bone names. **333 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro). Both runs exit 0 with `SELF_TEST_PASS`, and the native log has no input restores.
- **Render cost:** draw calls are unchanged. Primitives rose by 118,460 at each of the three viewpoints compared with the dense-rig low-poly build (2,133,766 → 2,252,226 at (0, 31)). The triangle count is the same, so this is more passes over Mio, probably shadow cascades; the cause was not investigated.
- **Captures:** `tools/review_tripo.gd` saved all eleven views in the current village. They and side-by-side comparisons with the previous build are in `artifacts/mio-tripo-animation/`.
- **Limits:**
  - Tripo's hands stay open, so the sword rests in an open palm.
  - attack2's swing opens its clip, so it lands about two frames before the hit.
  - The guard loop is the held block played forward and back.

## Low-poly Mio — 2026-10-16

The user sent a 47,383-triangle Mio over Tripo DCC Bridge. It replaces the 150,600-triangle decimation of the dense import.

- **Preservation:** the live bridge scene was saved unchanged with `save_as_mainfile(copy=True)`, and the open session was not edited. All repairs ran in background Blender on copies.
- **Identification:** renders of "3d fantasy character model" match the in-game Mio's hair, coat, scarf and satchel. Its surface lies a median 5 mm from the dense import at the same scale, so it is a separate Tripo generation, not a reduction of it.
- **Texture repair:** before/after renders of the head from front, both three-quarters and back show skin and white gone from the bangs, side locks and strands behind the ears. Eyes, ears and collar are unchanged. Outside the repaired texels, the JPEG re-save changes the base color by a mean 0.35/255.
- **GLB audit:** `check_mio_export.py` passes: 41 bones, 12 clips, 47,980 triangles, maximum skin weight-sum error 1.27e-7, and embedded base-color and normal bytes equal `assets/art/mio-lowpoly-*`. The GLB is 8.0 MB, down from 17.4 MB.
- **Deformation:** Blender renders of all 12 clips beside the previous model's showed matching poses. Close renders of run, attack1, attack3, skill, guard and stagger showed no tearing or stretching.
- **Self-test:** **333 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro), the same count as main. Both runs exit 0 with `SELF_TEST_PASS`. The native log has the two expected `TEST_INPUT_RESTORE` lines.
- **Render cost:** `render_cost.gd` primitives fell by 69,060 at each of the three viewpoints. Draw calls did not change.

  | viewpoint | draws | primitives (before → now) |
  |---|---|---|
  | (0, 31) | 1164 | 2,202,826 → 2,133,766 |
  | (0, 16) | 1098 | 2,158,544 → 2,089,484 |
  | Shrine steps | 1246 | 2,100,611 → 2,031,551 |

- **Captures:** `tools/review_tripo.gd` saved all eleven views of both the previous and new GLB in the current village. Both are in `artifacts/mio-lowpoly-integration/`.
- **Limits:**
  - The first in-game captures showed a greyer, noisier face than the previous model. The bake's broken normals were then flattened, and Tripo's roughness/metallic maps were replaced by the previous matte values.
  - A fine dot pattern from the sun's soft shadow remains on the face in close views. The previous model shows the same pattern in the same view, and it disappears when Mio casts no shadow.
  - The dark strokes near the eye corners come from Tripo's bake and were left as they are.

## Sora, Nao and Toma Tripo integration — 2026-10-16

Three Tripo Studio characters reached a live Blender session over DCC Bridge as rigged FBX, and nothing had saved them.

- **Preservation:** the scene was saved without change through the Blender MCP (`save_as_mainfile(copy=True)`), leaving the open session's file path and state as they were. The save reopened in background Blender with three 65-bone armatures, three meshes and twelve packed textures.
- **Identification:** renders of each character were matched to the v3 four-view references. anime is Sora, female is Nao and adventurer is Toma.
- **Originals:** the per-character originals were split from that save. Its hash was unchanged afterwards.

| | Sora | Nao | Toma |
|---|---|---|---|
| Source triangles = GLB triangles | 19,591 | 19,530 | 18,215 |
| Height (Blender audit of the GLB, soles at 0) | 1.78 m | 1.64 m | 1.74 m |
| Ankle above ground (self-test) | 0.129 m | 0.093 m | 0.146 m |

- **GLB contents:** each GLB holds one mesh, a 65-joint skin and a closed four-second `idle`.
  - The maximum skin weight-sum error is 9.69e-8.
  - Embedded base-color and normal bytes equal the source textures. Roughness and metallic are combined by Blender.
  - Godot uses the default scene import settings, matching `koma7.glb`.
- **Code:** `World.TripoResidents` now holds the asset, height and label height of all five Tripo residents, replacing the Chiyo/KOMA-7 conditionals. Chiyo and KOMA-7 keep their exact previous values.
- **New checks:** IntegrationCheck runs the same set over all five residents.
  - rig contract, own GLB, looping idle that moves the rig, planted foot, textured material, terrain placement
  - collision capsule fitted to the table height
  - idle length (six seconds for KOMA-7, four for the others)
  - ankle 0–0.2 m above ground
  - hips and feet fixed at five points through the idle
- **Results:** before merging main, 323 checks passed: 272 plus 51 new. After merging main's visual-novel prologue (282 checks on its own), **333 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro). Both runs exit 0 with `SELF_TEST_PASS`, and neither log has warnings, errors or input restores. The existing Komorebi walk-to-service checks still reach Nao and Toma with their new capsules.
- **Render cost:** `render_cost.gd` draws fell at all three viewpoints, because each model is one surface where the shared villager had several. Primitives rose 0.4–4.4% at the same viewpoints.

  | viewpoint | draws (main → now) | primitives (main → now) |
  |---|---|---|
  | (0, 31) | 1229 → 1164 | 2,110,640 → 2,202,826 |
  | (0, 16) | 1154 → 1098 | 2,149,466 → 2,158,544 |
  | Shrine steps | 1311 → 1246 | 2,054,133 → 2,100,611 |

- **Captures:** `tools/review_villagers.gd` saved front, face, idle, side, back and real-dialogue captures for each, under `artifacts/{sora,nao,toma}-integration/`. All 18 were inspected. After the merge, the dialogue capture first finishes the typed-out line, because the capture stops processing. It was recaptured: the visual-novel layout shows each resident's portrait opposite Mio, with the full line and the 3D model behind. Hashes, the GLB audit, and the import, test, review and render-cost logs are in `artifacts/villagers-integration/`.
- **Limits:**
  - The heights are judgement calls; the references give ages and builds but no heights.
  - The idles are authored, because Tripo supplied no animation.
  - All input was engine-injected.

## Scene 1 visual-novel dialogue — 2026-10-16

The prologue's conversations now play as visual-novel scenes: portraits, name plates, typed-out lines, narration and Zero's link emblem.

- **New checks:** ten. Beginning the journey opens on Zero. Mio has a portrait and Zero has none. A line types out, the first press completes it, and the intro takes exactly two presses per line. Chiyo's first meeting mentions Shio, and talking to her again plays only her usual line. The homecoming's night falls before Mio mentions her mother, and Zero's next line changes the subject. Esc skips the rest of a scene, and restarting the prologue from the pause menu replays the opening. Keys go in through `Input.ParseInputEvent`; no physical keyboard or mouse was used.
- **Headless:** 282 checks pass (was 272), exit 0 with `SELF_TEST_PASS`, and the log has no warnings or errors.
- **Graphical:** this run was in a Linux container with no GPU, under xvfb with Mesa's software OpenGL and `--rendering-method gl_compatibility`, not native Metal on the Mobile renderer. All 281 checks pass at 640×400 on commit `3ead5f1` (before the resident portraits), exit 0 with `SELF_TEST_PASS`. The log's only errors and warnings are the container's: no audio device and no V-Sync control. Software rendering made the run take about two hours; an earlier attempt at 1440×900 was stopped after 142 passing checks.
- **Captures:** `tools/review_dialogue.gd` under the same xvfb setup, inspected by eye: the intro (both speakers and a line mid-typing), Ren's briefing, Zero's line in it, Hana with KOMA-7, Chiyo's closing narration, nightfall and the line about Mio's mother. Recaptured after the Codex portraits: Mio and the resident she speaks with stand at either side, head to hip above the text box, the listener dimmed, with Zero's emblem between them. The night overlay darkens the frame from "Night falls" onward.
- **Portraits:** the portrait check covers Mio and all ten residents. With `yui.png` moved away it fails with `SELF_TEST_FAIL`. How the eleven were generated, cut and checked is in `assets/art/portraits/portraits-generation.md`.
- **Native Metal:** on the owner's Mac, `tools/review_dialogue.gd` ran graphically on commit `8b4a35d` under Metal and printed `DIALOGUE_CAPTURE_OK`; the nine captures show the Codex portraits placed as above, with Mio left facing right and the resident right facing left. That Mac's headless self-test also passed.
- **Not covered:** the full graphical self-test under native Metal.

## Static geometry merge — 2026-10-14

Draw calls fell by 70–76%, and the frame looks the same. Before the change, World's static boxes, spheres and cylinders were 2,675 separate meshes. Each cost a draw call, and most cost a second one in the sun's shadow pass. `World.Merge()` now bakes them into 233 meshes, one per material and 32 m cell, after `_Ready` builds the world. The originals stay hidden, so colliders and every name-based check still work.

| `render_cost.gd` viewpoint | Draws before → after | Primitives before → after | Median CPU render ms before → after |
|---|---|---|---|
| (0, 31) | 4666 → 1229 | 2,024,204 → 2,110,640 | 1.92–1.94 → 0.77 |
| (0, 16) | 3897 → 1154 | 2,074,466 → 2,149,466 | 1.64 → 0.71 |
| Shrine steps | 5389 → 1311 | 1,996,473 → 2,054,133 | 2.16–2.30 → 0.79–0.80 |

- **Measurement:** draws and primitives repeat exactly under `--fixed-fps 60`. The CPU times come from back-to-back runs on the same machine, at load average about 5. fps read 118–120 both before and after, so a cap limits it, not the render.
- **Primitives:** they rise about 4%, because a merged 32 m cell is drawn whole when any part of it is in view.
- **Materials:** `Mat()` now returns one shared material per colour, emission and `twoSided`, which cut its materials from 916 to 101. `Merge()` groups by material reference. Grouping by serialized material content gave the same draws but took about 300 ms at startup; the merge now takes 80–93 ms. Five call sites used to set `CullMode` on a `Mat()` result, and they now pass `twoSided` instead. World clears the cache in `_ExitTree`, and six `--verbose` quit runs report no leaked resources.
- **Exclusions:** transparent materials, `PlaneMesh`, meshes with visual children and meshes under any non-`Node3D` parent are not merged.
- **Pixel diff:** frames captured at the three viewpoints match the pre-change frames. The (0, 31) view has no pixel off by more than 4/255. The other two views have 1 and 2 pixels over 25/255, at triangle edges. Normals use the inverse transpose, because many spheres are scaled unevenly.
- **New check:** the merged meshes must hold exactly the hidden originals' 165,084 triangles, with the same world-space bounds. Removing the per-object transform from `Merge()` makes it fail.
- **Results:** 272 checks pass headless and in native Metal. Both runs exit 0 with `SELF_TEST_PASS`, and neither log has warnings or errors.

The frame-rate recheck below predates this change; its draw counts are now the "before" column. Probes, frames, diffs and logs are in `artifacts/perf/`.

## Brook mouth joint — 2026-10-14

The dark line where the brook strip met the river sheet is gone.

- **Cause:** there were two height steps at z −4. The brook sat 2 cm below the river (−.40 against −.38). And the water shader's 3.5 cm wave is computed per vertex. The river's edge has a vertex every 1.26 m, so it followed the sine. The brook's mouth row had only its two side vertices, 4.2 m apart, which is almost exactly one wave period (4.19 m), so that edge rose and fell flat. The gap between the edges reached about 7 cm and showed the dark channel bed through it.
- **Fix:** both sheets now sit at `World.WaterLevel` (−.38). The brook's mouth row reuses the river sheet's own edge vertices and fans into the strip's first full row at z −3.
- **Checks:** a new check requires every mouth vertex to lie on the river's vertex grid at the river's level, spanning the brook's full width. The brook-edge check now takes the strip's sides as the lengthwise edges that only one triangle uses. Its old rule, edges that don't cross the brook's centreline, also caught the mouth fan's inner edges over open water. On the old two-vertex strip both rules pick the same edges. The highest brook edge is now −0.168 m (was −0.188), still beyond the 4 cm margin.
- **Results:** 271 checks pass headless and in native Metal. Both runs exit 0 with `SELF_TEST_PASS`, and neither log has warnings or errors.
- **Captures:** a throwaway probe filmed the joint from two angles at eight moments across one 2π s wave period, on the old and new code. The line shows in most old frames and in no new ones. In a pixel diff of a whole frame, only the joint and the brook's west waterline change. The waterline moves because the brook is 2 cm higher.
- **Side effect:** part of the mouth now falls outside a shadow that used to cover it. The patch has stair-stepped shadow-map edges like those already on the river. It is not the water shadowing itself: turning off shadow casting on both water meshes changes only 311 pixels.

Evidence is in `artifacts/hamlet/joint/`: the probe, the before/after frames, the contact sheets, `review/` recaptures and both self-test logs.

## Shutdown audio leak — 2026-10-14

The intermittent shutdown error is fixed. It was "1 resources still in use at exit" plus an ObjectDB leak warning, printed after `SELF_TEST_PASS`.

- **What leaked:** `--verbose` names `res://assets/audio/valley.wav` and its `AudioStreamPlaybackWAV`, both at reference count 1. This matches the earlier verbose logs in `artifacts/tripo-jump/`.
- **Cause:** the ambience player stops its playback when it leaves the tree at quit. The AudioServer only drops a stopped playback, and the stream it holds, on the audio thread's next mix step. When the engine shut the AudioServer down first, both leaked.
- **Fix:** `Game._ExitTree` stops the ambience and blocks for 100 ms, so that mix step runs first. Every quit path goes through it: the self-test, the HUD Quit buttons, closing the window and `--quit-after`.
- **Evidence:** the repro is `Godot --headless --verbose --path . --quit-after 120 -- --play`. Without the fix it leaked in 6 of 20 runs, and in 20 of 20 in a control rerun just after the fixed runs. With the fix it leaked in 0 of 40.
- 270 checks pass headless and in native Metal, both runs with `--verbose`, and neither log reports a leak.
- The verbose graphical log also shows 15 "Image format RGB8 not supported by hardware" warnings. These appear only under `--verbose`; the non-verbose graphical log of the same tree has none.

Evidence, including every repro run log and both self-test logs, is in `artifacts/shutdown-leak/`.

## Frame-rate recheck — 2026-10-14

The minor fixes and the river widening cost nothing measurable. `main` (`d78ff65`) and `3670287` were measured back to back with `tools/render_cost.gd`, at the same three viewpoints as before, with vsync off and `--fixed-fps 60`. Repeat runs gave identical draw and primitive counts.

| Viewpoint | Draw calls (main / base) | Primitives (main / base) |
|---|---|---|
| (0, 31) | 4666 / 4665 | 2,024,184 / 2,023,554 |
| (0, 16) | 3897 / 3898 | 2,074,446 / 2,074,692 |
| Shrine steps | 5389 / 5389 | 1,996,457 / 1,996,771 |

- Primitives differ by at most 0.03%.
- Median CPU render time is 1.75–2.43 ms on both commits, and uncapped fps is 123–156 on both (Apple M1 Pro, Metal, Forward Mobile). The run-to-run spread is larger than any difference between the commits.
- Absolute fps is not comparable with the 118–120 fps recorded below. Other apps put the machine's load average between 9 and 56 during these runs, and vsync no longer caps at 60 Hz: a vsync-on run reached 110–144 fps.
- GPU render time reads 0 under Metal Forward Mobile, so the probe does not sample it.
- The old `fps.gd` probe left the mouse captured after `Start()`, so moving the real mouse turned the camera, and runs varied 6× in draw calls. `render_cost.gd` releases the mouse. Without `--fixed-fps`, walking actors still shift the counts by a few draws between runs.

Evidence, including `summary.txt` and every run log, is in `artifacts/hamlet/fps-recheck/`.

## River banks — 2026-09-30

The Hoshikawa river sheet now ends inside its banks. **270 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro). Both runs exit 0 with `SELF_TEST_PASS`, and neither log contains warnings or errors.

- A new check samples both long edges of the river sheet against the 1 m terrain mesh. It skips only the stretch where the brook strip carries on from the edge. Before the fix, the edges were up to 0.86 m above the ground (x = 36 on the village bank). Now they are at least 10.6 cm below it.
- The sheet was 4.8 m wide, narrower than its dip, so both edges hung over the dry hollow. It is now 8 m wide (z −12 to −4).
- Widening alone could not fix the village bank at x ≈ 34–38 and x ≈ −58 to −62. There the terrain's swell troughs left the ground within 1 cm of the water for over 10 m. `BaseHeight` now adds a 0.3 m village-side bank centred on z = −4. The countryside bank already met the water within 3.25 m and is unchanged. The brook's bed is still carved to −0.95 m.
- The brook strip now starts at the sheet's new edge (z −4). The brook-edge check no longer excludes the mouth's first metre: every brook edge is at least 18.8 cm below the bank.
- The first-boulder pin, the terrain continuity grid and the 31 village trees are unchanged.
- After the self-review, both edge checks require at least 4 cm of burial, up from 2 cm. Water's vertex wave lifts edges by up to 3.5 cm, so a 2 cm limit could pass an edge that still breaks the surface at a crest. The measured margins are unchanged (18.8 cm brook, 10.6 cm river), and 270 checks pass again headless and in native Metal. Those logs are `selfreview-headless.log` and `selfreview-graphical.log`. One headless run printed a resource-in-use error and an ObjectDB leak warning at shutdown, after `SELF_TEST_PASS`. A headless rerun was clean, matching the intermittent shutdown report recorded under the 81-check run below.
- The self-review's remaining nits are now written down and the behaviour is unchanged. The sign check fails when no roof is overhead, and its message now says so; all six signs hang under their eaves. A probe confirmed the brook-mouth boulder skip removes exactly one boulder, at (19.1, −4.2) on the −0.95 m channel bed, so its z > −9 window stays. `CLAUDE.md` now notes that the water sheets depend on the dip, bank and channel in `Height()`. 270 checks pass headless and in native Metal, both runs clean (`nits-headless.log`, `nits-graphical.log`).

Frame rate was not re-measured. Evidence is in `artifacts/hamlet/river/`: both test logs, and `review_hamlet.gd` captures including a new `river` view. `before/` holds the same `river` and `brook-mouth` views from the previous commit.

## Hamlet review minors — 2026-09-29

The ten minor findings deferred from the hamlet's whole-branch review are fixed. **269 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro). Both runs exit 0 with `SELF_TEST_PASS`, and neither log contains warnings or errors. Each new check below failed before its fix:

- Brook water edges stay under the bank's 1 m mesh triangles. They were up to 0.46 m above the mesh; from z −4.5 south they are now at least 8 cm below it. The strip's half-width is 2.1 m, and it starts flush with the river sheet, which removes the dark seam where the two met. The mouth's first metre still lies over the river's dip, as the river sheet's own edges always have.
- No countryside boulder sits in the brook mouth. The boulder there is skipped only after its random draws, so the first-boulder pin still passes.
- Potted plants stand clear of decks and steps. The hall's pots now flank its porch step, and the clinic's stand on the engawa.
- The shrine mound's mesh faces are at most 25°. They were 32.4°; the mound's falloff radius grew from 11 to 14 m.
- Village grass keeps off the footpaths, which are now the shared `World.Footpaths` data.
- Fence rails follow the ground. A rail's two ends were up to 0.81 m apart in height above ground. Rails now run post to post, in every fence including Komorebi's.
- Every Hoshikawa sign hangs clear of its roof. The hall's sign had clipped its porch roof; it now hangs 0.25 m lower.
- The terrain continuity grid now extends north to z −8.9. This caught a 0.38 m step at z = 0 in `BaseHeight` that predates the hamlet; the village flattening now fades in over 3 m. The old bridge causeway (|x| < 4.5, z < −3) is skipped because its banks are steep by design.
- Each resident's talk spot is standable: the dialogue check now lets physics settle the player for 10 frames before `Interact()`. This check passed on its first run. It hardens the old teleport-only dialogue check rather than reproducing a defect.

The foliage back-face shading was checked with a render probe, since headless runs have no renderer. A leaf card lit from above measured luminance 1.000 from above and 0.627 from below. With `cull_disabled`, Godot flips `NORMAL` on back faces. After `foliage.gdshader` undoes that flip, both sides read 1.000.

Frame rate was not re-measured for these changes. Evidence is in `artifacts/hamlet/minors/`: both test logs, `foliage-probe.txt`, and eight `review_hamlet.gd` captures. These include a new `brook-mouth` view. The `terrace` camera was also moved, because the earlier capture had it inside a keyaki crown.

## Organic hamlet — 2026-09-29

Hoshikawa was rebuilt as an organic hamlet. The changes are new terrain terms in `Height()`, six Japanese building archetypes, a brook and footbridge, a terrace, a shrine, generated tree models and village dressing. The C# build passes with the expected NU1900 warning, and so does the Godot import. **242 checks pass headless and in native Metal** (Forward Mobile, Apple M1 Pro). Each run exits 0 with `SELF_TEST_PASS`, and neither log contains runtime warnings or errors. The new checks cover:

- every house corner on a level pad within 5 cm;
- the carved brook, the footbridge carrying the player, and climbing out of the brook channel;
- walking up the torii steps onto the shrine plateau;
- reaching the west terrace by its ramp;
- ray-cast clearance of the spawn → rice-field route;
- archetype roofs, with Komorebi's buildings unchanged;
- each tree species loading with game materials and standing grounded (31 village trees and shrubs);
- the first countryside boulder's exact position, so the seeded scatter stream stays fixed.

Three more checks were added after the whole-branch review:
- `Height()` has no step larger than 0.1 m across a 5 cm grid of the village. This caught a 0.48 m step where two house aprons overlapped; the pad blend is now continuous.
- Every face of the 1 m terrain mesh along the brook banks is at most 40°. The banks were 44°; the widened channel brings them to 37.4°.
- Each village trunk's base meets the ground on every side, so no base floats on a slope. Trunks now start 0.5 m below ground.

All previous route, dialogue, combat and quest checks still pass. These are engine-injected checks, not a physical keyboard/mouse session.

Frame rate: at the 60 Hz vsync cap the village holds 59–60 fps at three viewpoints. With vsync off it reaches 118–120 fps, against 144–160 fps at the base commit, so the new trees and buildings cost about 1.5–2 ms per frame. No visibility ranges were needed.

Evidence is in `artifacts/hamlet/`:

- `headless-test.log` and `graphical-test.log`;
- `fps.txt`;
- `before-after.png`, comparing `--overview`, `--portrait` and the `original-village` landscape view;
- `final/`: seven `review_hamlet.gd` captures plus the six `review_valley.gd` captures;
- `task1`–`task5/`: per-step captures;
- `before/valley/`.

Running `review_valley.gd` during this work overwrote the gitignored `artifacts/countryside/` renders. They were regenerated from base commit `7c3af66` in a scratch worktree and restored, but they are re-renders, not the original files. Generated textures are used unedited, with two exceptions: the foliage atlas had its blue key removed, and the bark atlas was split into quadrants. Provenance is in `ASSETS.md`.

## Shared character importer — 2026-09-20

`tools/import_character.py` now handles saved Blender, GLB, glTF and FBX models; Chiyo and KOMA-7 rebuild through small compatibility presets. `tools/check_character_import.py` passes in Blender 5.2.1, exercising all four formats, transformed multi-mesh skinning, source/texture preservation, grounding, clip renaming and actual animated samples, optional authored idle, static meshes and invalid-input/overwrite guards. This is a local export-ready-model workflow, not automatic rigging or combat retargeting; Mio's specialized importer remains unchanged.

Both production NPC GLBs were rebuilt with the shared importer. Chiyo retains 41 bones, 89,999 triangles, a 1.58 m height and breathing idle; KOMA-7 retains 65 bones, 96,316 triangles, a 1.25 m height and head-turn idle. Every embedded image matches the preceding exports byte for byte, including combined roughness/metallic maps. Original source hashes and Mio/villager/patrol GLB hashes are unchanged. The exporter still reports the existing sampler-combination warning and Chiyo's four-influence skin-weight normalization warning.

C# build and Godot asset import pass. **138 checks pass both headless and in native Metal**, each exiting 0 with `SELF_TEST_PASS` and no runtime warnings/errors. The build retains the expected NU1900 audit-feed warning. Fresh front, face/idle, side, back and dialogue captures were inspected, with front views compared directly to the preceding exports; no visible import regression was found. This uses engine-injected input, not physical keyboard/mouse testing. Evidence: `artifacts/generic-import/`; per-asset source hashes/options/export reports: `artifacts/model-imports/{chiyo,koma7}/build.json`. Usage and the reproducible importer check are in README's import section.

## KOMA-7 Tripo integration — 2026-09-20

KOMA-7 now uses the supplied cream-and-jade gardener model instead of the patrol robot variant. The source has 65 bones and no actions. The game copy retains all 48,138 source vertices / 96,316 triangles, scales to 1.25 m, and includes one authored six-second head-turn idle. His capsule and label fit the smaller model; village position, dialogue and role are unchanged.

C# build and Godot asset import pass. **138 checks pass in both headless and native Metal runs**, each exiting 0 with `SELF_TEST_PASS` and no runtime warnings/errors in the final logs. Checks cover the exact KOMA-7 model and rig, textured material, idle playback/deformation/duration, fitted collision, stationary hips/both feet, dialogue, and the existing movement/combat/quest/restart behavior. The build retains the expected NU1900 vulnerability-feed warning. These are engine-injected integration checks, not a physical keyboard/mouse acceptance session.

The 24,144,100-byte GLB audit confirms 65 bones, 96,316 triangles, a closed six-second animation and normalized skin weights (maximum sum error 9.78e-8). Embedded base-color and normal images match the original packed bytes. Four original 4K texture files are preserved; Blender combines roughness and metallic for glTF. The original `.blend` and Mio/Chiyo/villager/patrol GLB hashes are unchanged. Blender reports a sampler-selection warning while combining texture nodes; the exported material and textures were inspected in Godot.

Six native captures were inspected: front, face, idle, side, back and dialogue. Front/face/idle/dialogue use the actual village placement. Side/back temporarily place KOMA-7 on the street, grounded by a physics ray, for an unobstructed view; review close-ups hide his name label. Evidence and reproducible capture script: `artifacts/koma7-integration/` and `tools/review_koma7.gd`. Sandbox-only Blender startup/editor-directory failures were resolved by running the installed applications with their normal permissions.

## Chiyo Tripo integration — 2026-09-16

Chiyo's supplied 41-bone model replaces her shared villager instance. The original contained no actions; the game copy has a four-second authored breathing idle with stationary hips/feet, a 1.58 m height, and 89,999 triangles. Her placement uses the existing terrain height, with her label and capsule fitted to the new model. She faces the village road and retains her existing dialogue.

C# build and Godot import pass. **124 checks pass in both headless and native Metal runs**, each printing `SELF_TEST_PASS`, exiting 0, and showing no runtime warnings/errors. New checks verify Chiyo's exact rig and source scene, idle playback/loop/deformation, planted foot, textured material and terrain placement. The existing dialogue, player movement/jump, combat, other residents and full quest/restart checks still pass. The expected NU1900 audit-feed warning remains in the build.

The exported GLB audit verifies normalized four-joint skinning (maximum weight-sum error 1.42e-7), 89,999 triangles, the closed four-second animation loop, and unchanged embedded base-color/normal bytes. Roughness and metallic maps are combined by the glTF exporter. The original Chiyo source and Mio/villager/patrol runtime hashes are unchanged. Native front, face, side, back and dialogue captures were inspected. The front/face/dialogue show her actual village placement; side/back temporarily move her to the street in the capture process to avoid building occlusion. No separate physical keyboard/mouse acceptance session is claimed. Evidence: `artifacts/chiyo-integration/`.

## Tripo jump correction — 2026-09-13

The source jump contains five hops. The runtime export now retains frames 1–13, removes the extra vertical travel and maps ascent/descent to player velocity. Contact recovery starts only after a physical landing; long falls hold the descent pose. The original Tripo source remains unchanged, and all eleven other animation channel payloads match the preceding export byte for byte.

C# build and Godot import pass. All **118 gameplay checks pass**, including standing, running, consecutive jumps and long falls. Native before/after recordings and sampled bone motion confirm the repeated bouncing is gone. These checks use engine-injected input, not a separate physical keyboard session. The build retains the NU1900 audit-feed warning. Verbose self-test shutdown identifies the outstanding resource warning as `assets/audio/valley.wav` and its audio playback instance; it is not an animation assertion failure. Evidence and reproduction commands are in `artifacts/tripo-jump/README.md`.

## Second arrangement review fixes — 2026-09-13

Moved the lodge/store signs onto their awnings, supported all three workshop tables, placed the clinic marker clear of its window planter, and hung orchard fruit below the canopy with stems. Also moved Ren clear of the workshop table after the close-up exposed his overlap.

The C# build passes with the existing NU1900 audit-endpoint warning. All **81 headless integration checks pass**; the final run exits 0 without warnings or errors. Thirteen native Metal captures were inspected, with passing checks for both signs' visibility past the awnings and Ren's table clearance. Evidence and the retained first-run certificate-store error are documented in [the fix results](/Users/chanwaichan/workspace/sirius/artifacts/arrangement-fixes-2/RESULT.md). No new physical keyboard/mouse session is claimed.

## Asset arrangement follow-up — 2026-09-13

All **81 integration checks pass** in headless Godot and the native Metal renderer. Both final runs exit 0 without runtime errors or warnings. Earlier headless runs intermittently reported one resource still in use during shutdown; the original occurrence remains in `headless-test-first.log`, and its intermittent cause is not established. The C# build succeeds with the existing NU1900 vulnerability-audit endpoint warning.

The controller now walks onto the shelter and overlook floors without jumping, reaches each Komorebi service from the street, enters both growing areas through fence openings, and reaches Hoshikawa's rice fields. Closed fence sections have collision. Raycasts against the real terrain collider measure a maximum 0.051 m separation for the new garden surfaces. The original combat, dialogue, bridge route, mission and restart checks still pass.

Early graphical attempts were interrupted by OS focus changes releasing injected input. `graphical-focus-check.log` records focus loss at physics frame 116 and the held movement action disappearing. The test now maintains its intended held actions across those resets; the late-guard check waits until the actual deflect window closes. The final graphical log records restored run, forward and guard actions and still passes every check. This is engine-injected input validation, not a physical keyboard/mouse acceptance session. Gameplay input handling is unchanged.

Evidence is under `artifacts/arrangement-after/`: `headless-test.log`, `graphical-test.log`, `audit.log`, and the rendered arrangement captures. `tools/review_arrangement.gd` reproduces the inspection views, including rice-plant contact in `rice-grounding.png`. The original review is retained in `artifacts/arrangement-review/REVIEW.md`; pre-edit source copies are text files in `artifacts/arrangement-before/`.

## Countryside expansion — 2026-09-12

C# build passes with the existing NU1900 audit-endpoint warning. The expanded map passes **71 checks** in both headless Godot and the native Metal renderer, with `SELF_TEST_PASS`, exit 0 and no runtime errors or warnings in the final logs.

The real player controller traverses the new route from the relay through the viaduct and across Cedar Bridge into Komorebi, then returns via the overlook and shelter. Checks cover all 11 buildings and 10 residents, Emi's recovery service, the northern collision boundary, and the original combat and complete relay mission. This is engine-driven input validation; no separate physical keyboard/mouse session is claimed.

Evidence: `artifacts/countryside-headless-test.log`, `artifacts/countryside-graphical-test.log`, and six inspected landscape renders under `artifacts/countryside/`. Regenerate the renders with `--script res://tools/review_valley.gd`. The pre-expansion world sources are saved as text under `artifacts/countryside-before/`.

## Earlier character validation

Latest character import and graphical gameplay check validated locally on 2026-09-09 with Godot **4.6.2 Mono**, .NET 8 target, and Apple M1 Pro / native Metal rendering.

| Gate | Result |
|---|---|
| C# build | Pass, 0 errors. One NU1900 warning: NuGet vulnerability-audit endpoint unreachable. The required Godot packages were available and restored. |
| Asset import | Pass: generated PNGs, audio and three animated GLBs. |
| In-engine gameplay integration | **57 checks passed**, `SELF_TEST_PASS`, exit 0. |
| Final graphical integration runtime log | No errors or warnings. |
| Visual inspection | Village, terrain, character rig, combat feedback, dialogue and title screen inspected using actual Godot-rendered screenshots. |
| Physical keyboard/mouse session | Not repeated for this model revision. Engine input actions were exercised by the integration check. |

The integration check covers actual physics movement, running, jumping, landing, dodge displacement and invulnerability, walking from the village across the bridge, all six NPC conversations, mission acceptance, deflection timing, guard posture, unblockable strikes, one-hit-per-swing behavior, skill range/cooldown, posture break/finisher, healing, enemy patrol and pursuit, an enemy's own timed attack, pause, relay activation, mission completion and fresh restart.

Final graphical command:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . --fixed-fps 60 --log-file artifacts/human-graphical-test.log -- --self-test
```

Evidence:

- `artifacts/village.png`: final normal gameplay view.
- `artifacts/village-overview.png`: village layout.
- `artifacts/combat-deflect.png`: timed-deflect feedback during the integration check.
- `artifacts/mission-complete.png`: completed prologue dialogue with Ren in the village.
- `artifacts/title.png`: illustrated entry screen.
- `artifacts/human-graphical-test.log`: detailed local results; runtime logs are git-ignored.

Frame-rate readings in screenshot logs are brief local samples, not a sustained benchmark. No hosted build, export-package testing, or physical input validation is claimed.

## Mio model from turnarounds — 2026-09-09

| Asset | Skinned meshes | Triangles | Vertices with significant blended weights |
|---|---:|---:|---:|
| Mio | 15 | 157,979 | 27,023 |
| Shared human villager | 14 | 133,500 | 24,063 |

The full-body and head sheets were generated before this revision and retained in `assets/art/`. Five calibrated reference planes are stored in the `MioTurnaroundGuides` Blender scene, outside the runtime export. The existing 58-bone, 12-clip rig and deformable base are retained; both mesh coordinates and bone rest positions use the same reference fit. Sleeve weights were corrected at the authored cross-sections.

`python3 tools/check_mio_export.py` passes against the final GLB: finite geometry, normalized four-weight skinning, valid bone indices, all named clips, polygon budget, and byte-for-byte identity of all four embedded source textures. Godot's extracted new costume and head-sheet PNGs also match the source bytes. `artifacts/mio-export-check.json` records the exact asset hash.

Godot Mono import passes. The latest Blender facial volume revision passes all **57 checks**, reports `SELF_TEST_PASS`, exits 0 and has no errors or warnings. An earlier turnaround revision had an intermittent timed-deflect failure while Blender was rendering; its failed log remains at `artifacts/turnaround-first-graphical-test.log`. No C# gameplay changes were made.

The latest Godot integration log and inspected Blender front, profile, three-quarter, clay, full-body, running and raised-arm renders are collected in `artifacts/MIO_BLENDER_REFINEMENT.md`. The preceding model, source and renders are preserved in `artifacts/face-volume-before/`. The model still simplifies the reference's fine cloth folds, ornaments and facial nuance; passing functional checks does not establish visual parity.

The preceding satchel revision initially failed the running-speed check; the unchanged rerun passed all 57 checks. The failure is preserved in `artifacts/satchel-first-graphical-test.log`; its intermittent cause remains unresolved.
# Tripo player replacement — 2026-09-13

Mio now uses the user-provided Tripo model. Final GLB validation passed with 41 bones, 12 clips, 150,600 triangles, normalized skin weights and exact matches to both packed 4K textures. The four supplied clips deform the imported skeleton and remain centered on the physical controller. C# build, Godot import and the final in-engine self-test passed (105 checks); native village captures verify the model and animation poses. The build reported one NU1900 warning because NuGet vulnerability metadata was unavailable. Details, backups, the recovered Blender session and remaining hand/cloth limitations are in `artifacts/tripo-integration/README.md`. Earlier model-specific counts below are historical.
