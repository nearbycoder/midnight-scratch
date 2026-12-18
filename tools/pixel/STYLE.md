# Midnight Scratch — Pixel Art Bible

The previous art was rejected as "built by a model with no taste": painterly AI illustrations,
glossy 3D renders and pixel fonts all mixed together. Everything is now **real, hand-placed pixel
art drawn in code** with `tools/pixel/pixlib.py`. One grid, one palette, one outline rule.

## Visual reference
The game is an original scratch-off-ticket incremental set in "Sal's Midnight Fuel & Mart", a
24-hour Route 66 gas station at 3 a.m. The *style* (not the content) follows a hand-made indie
pixel look: chunky crisp pixels, flat colour with 2–4 tone ramps, 1px dark outlines, cream paper
panels, a dark green counter mat under a lamp, saturated pinks/limes/golds for rewards.
Reference frames (style only, never copy their characters or designs):
`/private/tmp/claude-501/-Users-nearby--t3-projects-scratch/a37bfc9c-a3d5-4bb0-9126-dda063c97d2b/scratchpad/ref/*.png`

## Hard rules (non-negotiable)
1. **Native resolution.** 1 art pixel = 4 UI units on the 1920×1080 canvas. The full screen is
   480×270 art pixels. Draw at the exact native size listed in your brief. Never upscale or
   downscale finished art; never use smooth resampling.
2. **Palette only.** Use colours from `pixlib.C` exclusively. Run `palette_check(img, key)` on every
   asset before saving: it must print nothing. No semi-transparent pixels (alpha 0 or 255 only).
3. **No anti-aliasing, no smooth gradients.** Use `dither()` (Bayer) bands for light falloff, or
   hard tone steps.
4. **Outline:** every free-standing object/sprite gets a 1px `C.ink` outline around its silhouette
   (`outline(img)`, leave 1px transparent margin). Interior detail lines use the *darker ramp of the
   local colour*, not ink (e.g. dark-gold lines inside a gold coin) — this is what separates good
   pixel art from clip-art.
5. **Light comes from the top-left.** Highlight top-left edges with the lighter ramp step (1px), shade
   bottom-right with the darker step. Add a single brightest "glint" pixel or two on shiny things.
6. **Readable silhouettes first.** At 16×16 an icon must read instantly at 1× zoom. Exaggerate:
   big shapes, few details, strong contrast against both dark navy (`C.ink1`) and cream (`C.paper0`).
7. **No baked drop shadows** on props/icons/characters (the engine adds a hard offset shadow).
   Scenes/backgrounds DO include their own shading.
8. **No text baked into art** unless the brief says so (card titles, logo, prize lettering). When
   lettering is needed use `text(...)` with `name="jersey", size=JERSEY_PX` (true 1:1 grid, cap height 10; size=10 is legacy and breaks some glyphs) or
   `name="micro", size=10` (cap height 5); `k=2/3/4` for chunky display lettering. Never use
   any other font.
9. **Originality.** Everything is our own design. No real brands/logos/trademarks (no Xbox logo, no
   real gas brands, no real lottery names). Funny is good: this game is a comedy.
10. **Humour & personality.** Little story details are encouraged (a fly on the 2003 hot dog, a
   duct-taped crack, a coffee ring, a tiny "NO REFUNDS" sticker).

## Palette at a glance
ink ramp `ink ink1 ink2 ink3 grey4 grey5 white` · paper `paper3..paper0` · wood `wood0..wood3` ·
felt `felt0..felt4` · lime `lime0..lime3` · gold `gold0..gold3` · orange `orng0..orng2` ·
red `red0..red3` · pink `pink0..pink3` · purple `purp0..purp3` · blue `blue0..blue3` ·
teal `teal0..teal3` · skin `skin0..skin3`. `lighter(c)` / `darker(c)` step along a ramp.

## Workflow
* Put your generator in `tools/pixel/packs/<pack>.py` (importing `from pixlib import *` after
  `sys.path` insert — see `packs/_exemplar.py`). It must be re-runnable and deterministic.
* `save_art(img, key, slice_border=None, meta=None)` writes `MidnightScratch/Assets/Resources/Art/<key>.png`
  (native) + a 4× preview in `tools/pixel/preview/`. `meta` lands in `Resources/Data/art_manifest.json`.
* Review your own work with `contact_sheet([...], path)` and **look at it** with the Read tool. Iterate
  until each asset would hold up next to a commercial indie pixel game. Compare against the reference
  frames. Redraw anything that looks like clip-art, noise, or programmer art.
* ASCII `sprite([...], {...})` grids give the most control for icons/faces; primitives (`disc`,
  `ellipse`, `poly`, `rrect`, `line`) are fine for big shapes, then hand-fix pixels.
* Do NOT touch any C# file, the game config, or other packs' assets. Do not delete old art files
  (the integrator does that).
