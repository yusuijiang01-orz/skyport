# Studio integration candidate / 2026-12-27

This is a development candidate, not a production release.

- Base: verified UI release record c0f3259, with ba52199 UI task guidance.
- Art round 1: 725febc (integrated as 3e7c049): CC0 surfaces, relief and ore wagon. The separate unfinished round 2 remains outside this snapshot.
- Combat: 219f157 (48ad7ca): air downstroke, swept Tide return; input and timing fixtures.
- Gameplay: a80d715 (e3521d3), font fixes 4c51ee9 (a64d345); opening double kill, amber rockfall, wedges and a health-versus-armor choice.
- QA: fe1f483: ordinary-account mobile-size browser baseline. Round-one candidate 3a14b642 compiled and ran but the real mine run did not settle. Do not equate old QA with this integrated candidate.
- 20-minute quarry: 799c314: six relay phases, thirty packs, ninety relay activations, checkpoint retry and rockfall counterplay. This is intentionally included at the user's request; prior simulated timings do not establish fun or current human clear time.
- Performance group: audit only. Capital startup synchronously creates 97 base chunks (about 20.9 MB compressed source, 1.03 million triangles); 51 optional chunks still reside in startup Resources. No performance patch yet. Measure before staged loading; defer nonessential city assembly with bridge/causeway prewarm and saved-city fallback preserved. Only one Unity build owner.

Merge decisions: keep opening pair opportunity distinct from relay waves; keep the amber outcrop during stage-two relay replacements without duplicating reward; consumed first-aid no longer refunds armor preparation on retry; preserve both route and relay/portrait HUD checks. Original worktrees and unpublished art/QA edits are untouched.

Validation (local isolated headless, installed .NET 11 target override; project files remain net8.0):
- QuarryDuel: 2775 assertions, pass.
- TideSkill: 549 assertions, pass.
- MineHUD: drawing contract, pass.
- Font coverage: 1036 required / 1065 mapped, pass.
- Unity WebGL C# assembly compilation using the existing Unity 6000.7.1f1 QA response file and current source: pass, not an actual Unity player build.
- Full integrated Unity WebGL playthrough, human clear time, mobile performance and actual rendering: not yet verified.

No server/schema change or deployment has been requested for this candidate.