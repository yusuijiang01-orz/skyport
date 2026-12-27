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
   The worker reads that version's manifest and reconstructs the files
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
