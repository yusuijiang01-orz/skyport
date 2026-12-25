# Skill visual polish — 2026-12-26

Player feedback: the two skills felt like plain attacks and lacked visual
spectacle. Visual reference only: official Genshin Kamisato Ayato skill
description (https://genshin.hoyoverse.com/en/news/detail/104226) and Kazuha
official character demo (https://www.youtube.com/watch?v=zif0Lmhrivc).
Original, not replicated game art, geometry, animation or music.

- Tide: cyan converging coils/spray during actual pre-contact; diagonal
  traveling layered crescent, low wake and blue diamond foam, then distinct
  actual contact flash. The previous upright shield-like crescent is gone.
- Gale: amber gathering, actual collision-bounded spiral wake with thin
  white-gold cores, directional streaks, and a short hit-only contact burst.
- Reusable meshes, bounded per-frame vertices, no added dynamic lights,
  copied textures, scene overlay or new damage. Actual travel, cooldown and
  enemy armor rules unchanged. Stage exits/reset remove visual state.
- The Tide pose still samples the existing authored attack clip; new
  choreography, sound and overall commercial-level artistry are not done.

Actual WebGL controlled QA candidate de676df49120, 844x390 touch-enabled
desktop Chromium. Both skills visually render in windup before damage;
interruptions hide effect; gale wall/miss/armor behavior remains correct;
contact-only burst on real damage. Full continuous actual controller
route passed HP100, lowest92, cash21, ore8, elapsed65.95172s. Base tide
damage2, upgraded tide3, Gale damage3 with travel1.91724m. 176 stub
controller assertions passed; not a renderer test.
Normal guest direct skill touch 0b017ee813d5 (two deliveries, purchased
first sword, direct Tide, roll, Gale and saved location) passed without
debug gameplay commands. Actual normal touch frames capture windup and
release separately. The original blind three-tap suite was interrupted
by enemy damage before the third contact on repeated live attempts; this
is explicitly not a pass, and no attack/collision parameters were changed.

A second independent ordinary guest proved the defensive route: perfect dodge → counter launch (2) → jump → air pursuit (1) → land in 867ms, HP100, first attempt, no debug state changes. The tactical route succeeds where blind queued attacks can be interrupted. Gale and checkpoint passed.
