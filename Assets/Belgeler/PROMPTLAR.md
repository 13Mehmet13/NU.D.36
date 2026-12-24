# Rota04 — Arayüz prompt'ları (föyden, tam metin)
Bu on prompt föyün 06. adımındaki metinlerdir; **değiştirmeden** kaydedildi. Görseller bu prompt'larla bir üretken modelden değil, prompt'ların tarif ettiği parçalar (aynı palet, aynı tuval boyutu, ibresiz kadran, kolsuz gaz yuvası, döşenebilir pusula...) `Assets/Belgeler/arayuz_uretici.py` ile koddan çizilerek elde edildi — bkz. [ASSET-LISANS.md](ASSET-LISANS.md).

## Prompt 01 — HUD çerçevesi

Dosya: `Assets/UI/hud-cerceve.png`

```text
A 1930s aircraft cockpit HUD frame for a flight-action game, drawn as a flat
vector overlay. Riveted sheet-metal border strips along the bottom and the two
lower corners only — the centre of the screen stays completely empty for
gameplay. Worn aged brass fittings at the corners, small rivets, faint paint
chipping. The left corner holds an empty ROUND instrument bezel, the right
corner holds an empty RECTANGULAR panel. No needles, no numbers, no text —
only the empty housings; the game draws the values.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
16:9 composition, 1920x1080.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 02 — İki kadran — ibresiz

Dosya: `Assets/UI/gosterge-hiz.png + gosterge-yukseklik.png`

```text
Two round 1930s aircraft instrument dials side by side, flat vector style,
front view, perfectly circular. Left dial: an airspeed indicator with tick
marks around the rim and a small empty label plate at the bottom. Right dial:
an altimeter with two concentric tick rings. Aged brass bezels with six screws,
dirty off-white dial faces, oil-stained dark markings. Faint glass reflection
as one straight soft highlight, nothing more.
IMPORTANT: the dials have NO needle, NO pointer and NO central hub — the faces
are completely empty, only the bezel, the tick marks and the label plate.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
Each dial 512x512, side by side on a 1024x512 canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 03 — İbre — tek başına

Dosya: `Assets/UI/gosterge-ibre.png`

```text
A single 1930s aircraft instrument needle, flat vector, pointing straight up
to 12 o'clock, rust red, with a small aged brass centre hub at its pivot.
The hub must sit EXACTLY at the centre of a square canvas and the needle must
point straight up. Nothing else on the canvas — no dial, no ring, no ticks.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
512x512 square canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 04 — Gaz kolu plakası — kolsuz

Dosya: `Assets/UI/gaz-kolu-yuva.png`

```text
A vertical 1930s aircraft throttle quadrant plate, flat vector, seen straight
on: a tall brass plate with TWO vertical features side by side. On the left, a
slotted track — an empty dark channel running almost the full height of the
plate. On the right, a narrow vertical gauge bar divided into segments, with a
single marked threshold line about half way up: the line is rust red, the
segments below it are pale olive, the segments above it dirty off-white.
Worn metal, small rivets at the corners, faint paint chipping. No text.
IMPORTANT: the slotted track must be COMPLETELY EMPTY — no lever, no knob,
no shaft and no collar inside the channel; only the empty dark slot.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
256x1024 portrait canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 05 — Gaz kolu topuzu — tek başına

Dosya: `Assets/UI/gaz-kolu-topuz.png`

```text
A single knurled aged brass throttle lever knob for a 1930s aircraft, flat
vector, seen from the side, with a short cylindrical shaft below it. The knob
is centred horizontally on a square canvas. Nothing else on the canvas — no
plate, no track, no background.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
512x512 square canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 06 — Pusula şeridi

Dosya: `Assets/UI/pusula-serit.png`

```text
A horizontal aircraft compass ribbon strip for a game HUD, flat vector, seen
straight on. A long narrow metal band with evenly spaced tick marks, taller
ticks every fifth mark, and empty square plates where heading labels would go
(leave those plates blank). A single centred downward-pointing index triangle
in rust red sitting ABOVE the band, clearly separated from it. Worn dirty
off-white band, oil-stained dark ticks, aged brass edge rails.
The band must be SEAMLESSLY TILEABLE from left to right: the left edge and the
right edge must line up perfectly when repeated.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
1536x128 canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 07 — Hedef işaretleri sayfası

Dosya: `Assets/UI/hedef-isaretleri.png`

```text
A set of flight-game target markers and a mission list frame, flat vector,
1930s military field-manual look. Include, arranged on one sheet with clear
empty space between every element so they can be cut apart:
a square bracket reticle made of four corner ticks, drawn thick and solid
(this marks a required photo target);
the same reticle in a smaller, thinner, lighter variant (an optional target);
a simple solid direction arrow pointing up and to the right;
a small plate-camera glyph;
and a rectangular list frame made of taped paper with a riveted metal clip at
the top and three blank ruled lines inside.
Hand-stamped feel, slightly misaligned, worn edges. No text anywhere.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
1024x1024 sheet.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 08 — Düğme seti — dört durum

Dosya: `Assets/UI/dugme-seti.png`

```text
A set of 1930s-era UI buttons for a game menu, flat vector, drawn as stamped
metal plates with rounded corners, two rivets on each short edge and a faint
brushed texture. Provide the SAME plate in four states arranged in a single
column, evenly spaced: idle (dirty off-white plate), hover (plate slightly
brighter with a thin brass outline), pressed (plate darker and inset with a
soft inner shadow), and disabled (desaturated and flat, no rivet shine).
No text on any plate. Below them include one small SQUARE icon-button plate in
the same four states.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
768x1024 canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 09 — Görev sonu puan tablosu

Dosya: `Assets/UI/puan-tablosu.png`

```text
A post-mission debriefing sheet for a 1930s flight game, flat vector, seen
straight on. A sheet of coarse off-white paper clipped to a worn metal board,
with a printed table grid of six empty rows and two columns, a heavier rule
above the last row (the total), and a faint circular coffee stain in one
corner. A small rust red rubber-stamp ring in the upper right, empty inside.
Punch holes along the left edge.
No text anywhere and every cell completely empty — the game prints the numbers.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
1024x1280 canvas.
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon). Transparent background.
```

## Prompt 10 — Ana menü arka planı

Dosya: `Assets/UI/menu-arkaplan.png`

```text
A title-screen background for a 1930s flight game, flat vector, wide
composition. A low-detail coastal airfield at dawn seen from a slight rise:
a packed-earth runway running toward a large calm inland sea, pale olive
scrub, a squat control hut, a windsock, and a lone slender lighthouse far out
on a rocky cape to the right. A single small biplane parked on the apron,
shown as a silhouette. Layered flat shapes, heavy atmospheric haze toward the
horizon, no sun disc. Leave the left third visually quiet so menu buttons can
sit there.
muted period palette: pale olive green #6B7247, scorched earth tan #9A7B4F,
dirty off-white #E8E2D0, rust red #9E4B38, aged brass #B08D57,
oil-stained dark #2B2A26.
1920x1080, OPAQUE background (this one is not transparent).
Flat vector style, low detail, high readability, clean silhouettes,
no photorealism, no 3D render, no gradients heavier than two stops,
no lens flare, no text in any real language, no national flags, no emblems,
no modern UI conventions (no glassmorphism, no neon).
```
