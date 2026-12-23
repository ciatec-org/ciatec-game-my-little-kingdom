# AN-01 — Duck and songbird art provenance

The two original artwork sheets were generated on 2026-12-20 using the built-in OpenAI ImageGen tool with transparent background enabled. Their visual style reference was the approved four-species project comparison sheet (Chicken, Sheep, Cow, Deer). The new animals are original pixel artwork; no third-party sprites were used.

| Original sheet | Dimensions | SHA-256 | Generated image identifier |
| --- | --- | --- | --- |
| [Duck_ImageGen_raw.png](Duck_ImageGen_raw.png) | 1448 × 1086 | `c97a2d35d5cddd9ae9dbcaff31395a8f02c0ad0f353b5dca40a82e0b1aca8504` | exec-e6b94b2f-e9bf-4b40-b039-761402634278 |
| [Bird_ImageGen_raw.png](Bird_ImageGen_raw.png) | 1774 × 887 | `aec7f4c3ebeb001ab0ca2df4f3c786ec63054e52514fe00f7b4f69a13b192ca8` | exec-f4951ce2-494b-4aac-ba8b-531f16820b85 |

## Processing

The original source sheets are byte-for-byte copies. Individual frames were sampled on a uniform nearest-neighbor grid (11 source pixels per duck pixel, 10 per songbird pixel), using body-aligned crop anchors chosen by inspection. Pixels below alpha 224 were discarded; retained pixels have alpha 255. The footprints were preserved on fixed 34 × 28 and 30 × 26 transparent canvases, respectively. This cleanup only extracts existing raster artwork. No anatomy was drawn in code.

The final PNGs and their import metadata reside in `Assets/Art/Converted/Animals/Authorial/Duck` and `Assets/Art/Converted/Animals/Authorial/Bird`. Both use 100 PPU, Point filtering, uncompressed texture imports, no mipmaps and bottom-center pivots. The resting pose is the neutral idle sprite; the landing PNG is shown during the final 18% of a flight. The duck has no visible feet while swimming and no ground or water shadow.

## Generation prompts

### Duck

Create a brand-new original game asset, an animation sprite sheet of ONE small wild mallard duck floating on water for a medieval isometric pixel-art village. The reference is the user's approved chicken, sheep, cow and deer sprites, for style and pixel density only. Match their genuine sparse low-res blocky pixel art: 24 x 18 native pixel duck, compact 3/4 elevated isometric view looking toward the right, warm natural palette, muted deep green head, small ochre yellow bill, chestnut breast and cream/gray compact body. Crisp only hard square pixels, small color palette, no anti-aliasing, no black outline. Draw exactly four separate same-sized duck poses in a 2x2 grid with broad equal transparent gaps: top-left neutral floating upright; top-right slow swimming with neck slightly forward; bottom-left slow swimming with slightly different gentle neck and tail angle; bottom-right head bent forward/down to dabble at water surface, same body anchor. All four have matching body shape, dimensions, camera angle and position, consistent facing right. Feet hidden naturally underwater, no water, ripples, shadows, ground, text, backdrop, reflections or other objects. Use actual transparency. Render native pixel clusters cleanly, enlarged nearest-neighbor as needed. This is an original artwork sheet to be sliced into individual game sprites.

### Bird

Create a brand-new original low-resolution pixel-art game animation spritesheet of ONE small Eurasian sparrow-like village songbird. User-provided reference shows already-approved chicken, sheep, cow and deer, use only to match hard pixel density and elevated isometric three-quarter view. Small songbird much smaller than chicken, native resting silhouette only 15 x 13 pixels. Natural cinnamon brown and muted buff/cream, darker brown wings and fine dark eye and beak, short tail. Sparse attractive clean pixel clusters with no anti-aliasing, no heavy outlines. Exactly eight separate matching poses in a regular 4-column x 2-row array, plenty of transparent space between poses: row 1 left to right (1) neutral perched standing, (2) tiny hop with feet tucked, (3) tiny walk feet placed forward, (4) head bent down pecking. Row 2 left to right (5) flight wings up, (6) flight wings out, (7) flight wings down, (8) landing wings partly open, feet extended. All positions face right, same anatomical body size, beak, tail, colors, orientation. Torso anchor consistent between frames, restrained wingspan. Transparent alpha background only, no scenery, perch, ground shadows, water, text or effects. Crisp nearest-neighbor style, native pixel clusters visibly enlarged. Original assets for use in game.
