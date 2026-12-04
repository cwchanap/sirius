# Terrain textures — generation record

Generated 2026-12-01 (PST) with `codex exec` (codex-cli 0.172.0, model `gpt-6.2-sol`) calling its built-in image tool, on the owner's Mac, after she found the valley's ground unpromising: the old `material-atlas.png` grass was a painting of clover and blades that the terrain laid 6 m wide, so every leaf stood 30 cm across, and its masonry cell covered every natural cliff. One try each; every file below is byte-identical to its raw output in `~/.codex/generated_images/`. Raw outputs and Codex logs are in the gitignored `artifacts/terrain-art/` on the owner's machine.

Each run read its prompt on stdin, with one line appended telling Codex where to put the file:

```sh
D=$PWD/artifacts/terrain-art
{ cat $D/prompts/NAME.txt; printf '\nThen copy the generated image unchanged to %s/%s-1.png and print the path. Do not resize, recolour, crop, tile or otherwise edit it with code.\n' "$D" NAME; } \
  | codex exec --skip-git-repo-check -s workspace-write -C "$D" - > $D/NAME-1.log 2>&1
```

| File | Size | Raw sha256 | Edits |
|---|---|---|---|
| `grass.png` | 1254×1254 | `48240bb93d2339704f635221849c537c4effd64b9f8439453d0b74c201389836` | none |
| `meadow.png` | 1254×1254 | `bb168765d165b6d4123a1658ac45b477f6a6c204a1b49ecfc3082fb9d0f43f22` | none |
| `earth.png` | 1254×1254 | `ea269befd17953c636473e3c90a73d05095668ac942d7e9d7cb6a25cb88317dc` | none |
| `rock.png` | 1254×1254 | `a941f706c086785fcaae2668cd448f4124270efcd76e2dccbb9afc6e8972595b` | none |
| `gravel.png` | 1254×1254 | `54719262db1923854c508090192e1ed256a8b46e124bb52530e7b5736d38f3df` | none |

Each was checked tiled 2×2 at full size around the corner where four copies meet; none shows a seam as drawn (the step across each wrap is under twice the step between neighbouring columns inside the image). `terrain.gdshader` lays each one twice, the second six times larger and turned, so a faint seam would not line up with itself anyway.

All seven (the two of 2026-12-02 below among them) import VRAM compressed (`compress/mode=2`, `high_quality=true`, so BPTC on desktop) with mipmaps: 2.1 MB of video memory for each 1254 px map and 1.4 MB for each 1024 px one, 13.3 MB together, where Lossless would take 8.4 MB and 5.6 MB each. `python3 tools/compress_textures.py assets/art/terrain/*.png` sets the mode; `high_quality` is set by hand in each `.import`.

The shader does not use the paintings' own colours as they are: it divides each by its mean (the `GRASS`, `MEADOW`, `EARTH`, `ROCK`, `GRAVEL`, `VERGE` and `SCREE` constants, linear) and multiplies by a tone chosen in the game's light, deepening the brushwork about the mean. Regenerating a texture means measuring its linear mean again.

## Prompts

Every prompt starts with the same two lines:

```
Use your built-in image-generation tool to create a genuine AI raster. Do NOT draw it with Python/PIL/SVG/code; if you have no image tool print NO IMAGE TOOL and stop.
Square image. A single seamless tileable ground texture for a 3D game terrain: the left edge continues the right edge and the top edge continues the bottom edge with no visible seam. Seen from directly above, flat orthographic, fills the whole square edge to edge, lighting neutral and evenly diffuse, no perspective, no cast shadows, no vignette, no text, no borders, no logos, no objects. Painterly naturalistic material for a warm anime JRPG set in a rural Japanese mountain valley in early summer: soft brushwork, fine detail at a small even scale, low contrast, restrained natural palette, no feature that stands out when the texture repeats.
```

### grass.png

```
Subject: a 3 metre by 3 metre patch of short wild lawn turf. Thousands of fine short grass blades as small soft overlapping strokes pointing every way, dense and even, completely covering the ground. Muted natural mid green with gentle drifts toward olive and deeper green, a few slightly paler sun-touched blades. Every blade is tiny at this scale: no large leaves, no clover, no flowers, no weeds, no bare soil, no dark holes, no bright highlights.
```

### meadow.png

```
Subject: a 3 metre by 3 metre patch of rough uncut summer meadow turf. Longer fine grass lying over in soft loose clumps and swirls, green mixed with many dry straw-yellow and tan blades and a little olive moss low down, thatchy and slightly worn. Warm yellow-olive green overall, clearly drier and paler than a lawn. Every blade is tiny at this scale: no large leaves, no clover, no flowers, no bare soil patches, no dark holes.
```

### earth.png

```
Subject: a 3 metre by 3 metre patch of the packed earth of an old village road. Fine compacted soil trodden smooth, with fine grit, a few tiny pebbles no bigger than a fingertip half pressed into it, faint hairline drying cracks and soft slightly darker damp drifts. Muted warm grey-brown to dusty tan, never orange or yellow, matte. No large stones, no puddles, no footprints, no wheel ruts, no grass, no leaves.
```

### rock.png

```
Subject: a 4 metre by 4 metre face of a natural weathered mountain cliff, seen flat-on. Massive fractured grey-brown andesite with irregular cracks and joints, small ledges and chipped facets, faint uneven horizontal bedding, darker weathering streaks and a little dull green moss and pale lichen in some crevices. Cool grey-brown with warm ochre staining. Natural bedrock only: no bricks, no masonry, no cut blocks, no mortar lines, no regular pattern, no separate boulders, no plants.
```

### gravel.png

```
Subject: a 2 metre by 2 metre patch of a mountain river gravel bar. Smooth water-rounded pebbles from 1 to 6 centimetres, closely packed and half bedded in coarse dark damp sand, mixed cool greys, slate blue-grey, tan and a few rust-brown stones, evenly sized and evenly spread. Matte and damp, no water, no shine, no large rocks, no plants, no leaves.
```

## Verge and scree (2026-12-02)

The owner found the ground better but its edges still weak, and asked for new art where it would help. Two more textures cover the two edges that had none of their own: the trodden verge where lawn gives way to a road or footpath, and the scree at a cliff's foot. Both were generated in the cloud session with the OpenAI Images API (`POST https://api.openai.com/v1/images/generations`, model `gpt-image-2.6-sunburst`, `size` 1024x1024, `quality` high, `background` opaque, `output_format` png, `n` 1), two takes each from the same prompt, and the pick is byte-identical to the API's output.

| File | Size | Raw sha256 | Take | Edits |
|---|---|---|---|---|
| `verge.png` | 1024×1024 | `5b64d8df0df644b1fbf58baee813e79cf1d0e53ecc85f92975bf8c70e7f948e4` | 1 of 2 | none |
| `scree.png` | 1024×1024 | `5009cc72c6c89f6ec4fc66f6a2a9c363247b6297339e4c15667d709571731996` | 2 of 2 | none |

Review of the takes, each looked at whole and tiled 2×2: all four tile without a seam. The verge kept has clearer tufts against its soil than the other take, which was flatter and browner (sha256 `9e445aaf13a196c9486dff6ee9bd6f955fde690c6606d4b28e42482af589e4b5`). The scree kept has larger, more readable chips than the other (`25cd95673c3b33a5f4492d6345d6eeb9d72a4ec1a01fa935e469d8059e2e67c7`). Both screes came out rust brown rather than the grey-brown asked for; the shader trades the painting's mean for a grey-brown tone, so the hue was not a reason to draw again. Linear means: verge (.253, .227, .084), scree (.21, .134, .083).

The prompts start with the shared second line above (the first, which tells Codex to use its image tool, does not apply to the API):

### verge.png

```
Subject: a 3 metre by 3 metre patch of trampled ground at the edge of an old village footpath, where lawn gives way to bare earth. Short worn grass thinned into many small low tufts and flattened blades over packed soil, about half grass and half bare soil, in small irregular patches evenly spread over the whole square, with fine grit and a few dry straw-coloured blades. Muted mid green and olive tufts on warm grey-brown soil, never orange. Every blade is tiny at this scale: no large leaves, no clover, no flowers, no stones bigger than a fingertip, no footprints, no ruts, no big bare area and no big grassy area.
```

### scree.png

```
Subject: a 3 metre by 3 metre patch of scree at the foot of a weathered mountain cliff. Angular chips and small broken fragments of grey-brown andesite from 2 to 12 centimetres, lying loosely and closely over dry dark soil with grit between them, a little dull moss and a few dry grass blades in the gaps, evenly sized and evenly spread over the whole square. Cool grey-brown stone with warm ochre staining on earthy brown soil, matte. Angular broken rock only: no rounded river pebbles, no large boulders, no bricks, no cut blocks, no leaves, no flowers.
```

## Litter and sand (2026-12-02)

The owner found the landscape better but still primitive, and asked to see a few landscapes enriched. Two more textures give two places a ground of their own: the floor under the trees, which was lawn right up to every trunk, and the beach, where turf ran into the sea. Made the same way as the verge and the scree (OpenAI Images API from the cloud session, model `gpt-image-2.6-sunburst`, 1024x1024, `quality` high, `background` opaque, png, `n` 1), two takes each from the same prompt, the pick byte-identical to the API's output.

| File | Size | Raw sha256 | Take | Edits |
|---|---|---|---|---|
| `litter.png` | 1024×1024 | `0302c6c5938de0d6b135bccb84f8b1d111d78892660a8e40a8785d442aa58c4d` | 1 of 2 | none |
| `sand.png` | 1024×1024 | `1e73e90fc327d68df7eaf6cce3e0376432d72220e62084308ba765f894970e3d` | 1 of 2 | none |

Review of the takes, each looked at whole and tiled 2×2: all four tile without a seam. The litter kept has more moss and sprouts among its needles than the other take (sha256 `5cd0024291062eedae4c271b7a30f04cb7be7fa446229594b0c403a6bc013448`); the two sands were all but alike (the other: `dbf19422c86ac28c56951f58f1c5a449f31a7852d9e57b88afb1b3000eb58a01`). The litter is rust red in sunlight, so the shader trades its mean for a duller brown and deepens its brushwork less than the other textures'. Linear means: litter (.178, .064, .021), sand (.519, .414, .335).

### litter.png

```
Subject: a 3 metre by 3 metre patch of forest floor under old Japanese cedars. Dry rust-brown cedar needles and small twigs lying thickly over dark humus, a few small fallen leaves, scattered patches of dull green moss and tiny green sprouts, evenly spread over the whole square. Warm dark browns and rust with muted moss green, matte. Every needle and twig is tiny at this scale: no large leaves, no ferns, no stones bigger than a fingertip, no logs, no branches, no mushrooms, no flowers, no bare soil area.
```

### sand.png

```
Subject: a 3 metre by 3 metre patch of a quiet sea beach above the tide line. Fine pale grey-tan sand with soft wind ripples, scattered tiny shell fragments, a few small dark pebbles no bigger than a fingertip and thin lines of dry seaweed specks, evenly spread over the whole square. Muted warm grey-beige, never yellow or orange, matte and dry. No footprints, no large shells, no stones, no driftwood, no plants, no water, no foam.
```

## Fern frond (2026-12-03)

The ferns were rows of plain triangles, stiff close to. One painted frond replaces them: `scripts/Flora.cs` bends it along each frond's stem and `assets/shaders/frond.gdshader` cuts it out by its alpha and tints it down to the game's greens. Made with the OpenAI Images API from the cloud session (model `gpt-image-2.6-sunburst`, 1024x1536, `quality` high, `background` transparent, png, `n` 1, this prompt alone with no shared head), two takes from the same prompt, the pick byte-identical to the API's output; the code reads the frond's own box in it (`World.FrondRect`: x 102 to 920, y 5 to 1532) instead of cropping the file.

| File | Size | Raw sha256 | Take | Edits |
|---|---|---|---|---|
| `frond.png` | 1024×1536 | `a1acce0eb4498105350a8be3d6ca504b31ef9a983372c4ec348a5781aa7e7d8e` | 2 of 2 | none |

Review of the takes on a dark ground: both are one straight, symmetrical frond with a clean alpha edge (alpha runs 0 to 254). The one kept has broader pinnae set closer, which holds together better at the size a fern is seen in the game than the finer-toothed other take (sha256 `76a58680812f4ccc247c6909ddc1f4bed882212b723725c1c0d6fb8ffd90c030`). Its linear mean is (.211, .365, .038), far brighter than the turf, so the fern's vertex colours multiply it by .22 at the crown to .5 at the tip.

### frond.png

```
A single fern frond as a foliage texture for a 3D game, seen flat from directly above like a pressed botanical specimen, laid perfectly straight and upright: the cut base of its stem at the bottom centre of the image, its pointed tip at the top centre, filling almost the full height of the image, with clear empty margin left and right. A Japanese lady fern frond: a slender midrib with about twenty-two pairs of narrow, finely toothed pinnae set close together, short at the base, longest a third of the way up and tapering evenly to the tip, symmetrical left and right. Painterly naturalistic style for a warm anime JRPG set in a rural Japanese mountain valley in early summer: soft brushwork, fresh mid green, slightly darker toward the base and lighter yellow-green toward the tip, a thin paler midrib, evenly and diffusely lit, matte. Only this one frond: no other leaves, no ground, no cast shadow, no drop shadow, no outline, no glow, no text, no border. Fully transparent background.
```

## Station paving (2026-12-04)

The owner accepted the capes and asked for the same review of the other places. Hoshikawa Station's outside was furthest behind: its forecourt, arcade, depot, dock and yard were flat single colours. One more texture gives the paved floors stone setts; the yard and the track bed wear `gravel.png`. Made the same way as the others (OpenAI Images API from the cloud session, model `gpt-image-2.6-sunburst`, 1024x1024, `quality` high, `background` opaque, png, `n` 1), two takes from the same prompt, the pick byte-identical to the API's output.

| File | Size | Raw sha256 | Take | Edits |
|---|---|---|---|---|
| `paving.png` | 1024×1024 | `146f589a0a196b8943e195e70178f79d1cfd56d0a4e708389720bd3c29068cd1` | 1 of 2 | none |

Review of the takes, each looked at whole and tiled 2×2: both carry their courses across all four edges without a step. The one kept is the more even in tone, so no sett stands out when it repeats (the other: sha256 `c6df7f4559efd43f083fbacd0640aff1d5eeb9b52cfc1124f1625301e2f39de8`). Its linear mean is (.356, .286, .224). `terrain.gdshader` does not draw it: `StationOutside()`'s `Laid()` puts it on a `StandardMaterial3D` by world metres, 2.2 m to a repeat (a sett about 40 cm long), with the mean divided out of each floor's own tone. It imports like the others (VRAM compressed, high quality, mipmaps), 1.4 MB of video memory.

### paving.png

```
Subject: a 3 metre by 3 metre patch of the old stone paving of a long-abandoned country railway station's forecourt. Small rectangular granite setts about a hand's length long, laid in even straight courses with staggered joints, worn smooth and slightly uneven, the narrow joints packed with dark grit and here and there a thread of dull moss. A few setts hairline-cracked or chipped at a corner, faint dust and pale lichen specks. Muted warm light grey to grey-beige, every sett close to the same tone, matte and dry. The courses run exactly horizontally and continue unbroken across the left and right edges and the top and bottom edges. No large slabs, no bricks, no painted lines, no drains, no manhole covers, no puddles, no weeds, no leaves, no litter.
```
