# Skyport cloud patch candidate

This is a staging-only transport prototype, built on top of the complete game.
It does not modify live DNS, production credentials, player saves or the
existing server. The previous full WebGL download is the fallback.

## Build and publish gates

1. GitHub Actions on codex/cloud-patch-preview invokes the exact existing
   Unity editor image with a normal (non-QA) WebGL build. Legitimate Unity
   activation secrets must exist. The check logs presence only.
2. The build is split into content-defined, SHA-256-verified gzip chunks,
   each below 5 MiB compressed; manifest and every chunk are uploaded as
   a short-lived CI artifact. Verify all four reconstructed game files.
3. After actual gameplay acceptance, publish only manifest.json and
   b-HASH.gz files as immutable assets on a GitHub Release tagged
   skyport-webgl-COMMIT. Do not replace an already published version.
   The Cloudflare Worker prototype maps only strict versioned patch paths
   to this repository. It does not expose an arbitrary proxy.
4. Serve patch-sw.js from the staging origin root. Register it and wait
   until it controls the page. Configure the four Unity asset URLs to
   /patch/COMMIT/file/MioWeb.loader.js, framework.js, data and wasm.
   The worker requests extensionless `b-HASH` byte endpoints (the GitHub Release asset remains `b-HASH.gz`); these are content-addressed and SHA-256 checked. The worker reads that version's manifest and reconstructs the files
   using verified cached gzip chunks. Browser cache may be evicted; the
   player can recover by re-fetching the missing blocks. The game and
   auth APIs still require a separately hosted Node.js + persistent SQLite
   backend. Do not route the production domain until staging login and
   normal-account gameplay are independently confirmed.

## Tests

node --test tools/cloud-patch/pack.test.mjs server/tests/*.test.mjs

node tools/cloud-patch/pack.mjs pack BUILD_DIR OUTPUT_DIR VERSION
node tools/cloud-patch/pack.mjs compare OLD_MANIFEST NEW_MANIFEST

Local browser QA: python tools/cloud-patch/browser-proof.py
LocalPreviewQA/cloud-patch-proof (expects v1/v2 with room-v1/room-v2 versions).
This checks byte-exact reassembly and network downloads, not actual
Unity startup. Measure full mobile startup and memory before deployment.

## Real build comparison

Two existing consecutive Unity room QA builds: 182,608,241 and
182,608,856 raw bytes. Initial compressed payload: 153,241,399 bytes.
Next release: 153,245,082 bytes total; 143,201,750 already cached;
10,043,332 new bytes (93.45% reused), assuming all old chunks retained.
The rate depends on the change; large engine updates may invalidate many
chunks. Neither build is the latest sky revision.

## 2026-12-28 actual cloud browser verification

Actual cloud versions d961c0b5758e and 36e388c79062: archive digests verified. Chrome on Bubble loaded ordinary Unity guest into prologue from the worker under `/skyport/` in a fresh profile, then the next build, then same build again. Network chunk bytes 181,051,542 -> 16,280,761 -> 0; the second build would download 167,810,606 bytes without cache, 90.30% reused. 8.55 s / 7.28 s / 6.91 s on loopback including 3.5-second observation; not internet or iPhone performance. Zero page errors. Previous two QA versions independently reassembled four full file SHA-256 hashes; 153,241,399 -> 10,043,332 -> 0 network bytes.

Local diagnostic: direct browser requests to extensionless paths on the loopback fixture arrived in ~13ms; several arbitrary dot-suffixed paths took exactly 45s before reaching the local server. The endpoint now uses ordinary extensionless content-addressed byte URLs, maintaining gzip decode and hash verification; no system/browser security settings were changed.
