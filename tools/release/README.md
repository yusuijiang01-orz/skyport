# Static release patches

This is the first stage of Skyport patch publishing: a versioned archive contains only changed files and a strict base/target SHA-256 manifest. Version 2 optionally stores content-defined binary deltas for large modified files; unchanged byte ranges are referenced by verified offsets into the exact base. It falls back to full-file payloads if compressed savings are marginal. The reader remains compatible with v1 full-file archives and mixed-format merges. Apply reconstructs a **new static staging tree**, never edits the running site or player database. Before an approved switch, re-check the entire tree matches the exact tested release. The existing production supervisor and public asset-version verification/rollback remain required.

From the checked-out repo:
- python tools/release/webgl_patch.py create OLD_MIOWEB NEW_MIOWEB OLD_REV NEW_REV patch.zip
- python tools/release/webgl_patch.py apply OLD_MIOWEB patch.zip NEW_STAGING
- python tools/release/webgl_patch.py merge OLDER_MIOWEB merged.zip patch1.zip patch2.zip
- python tools/release/test_webgl_patch.py

Once a patch chain has accumulated, merge it against a verified complete base, test applying the merged patch, and keep retained full snapshots for rollback. This is verified server-side binary delta packaging, not a browser byte-diff updater. Unity still produces monolithic data and WASM containers; the deployment reconstructs them byte-for-byte in staging, and browsers may still download complete changed containers. On the real f56dedcc4abc → 5edbff96d374 build pair, the v2 archive was 9,904,161 bytes versus 66,230,023 bytes for v1 (85.0% smaller); data used delta, loader and wasm used full payloads. Both archives reconstructed the identical full tested tree. This is an observed result for one build pair, not a guaranteed savings rate. Per-content-hash client caching and later independently versioned asset bundles are the next stages; do not describe unchanged browser downloads as eliminated until tested with actual client requests.

## Authorized deployment checkpoint

After the existing local non-QA Unity BuildRelease has completed from a verified source candidate, run:

python tools/release/verify_production_release.py --tag <unique-release-tag> --source-commit <exact-compiled-commit>

Then, only for an authorized release and after successful isolated guest smoke and regression:

powershell -NoProfile -File tools/release/publish_verified_patch.ps1 -Tag <same-tag> -ExpectedPrior <verified-current-public-revision>

The deployment script validates the current revision, packages and reconstructs a new tree from the exact existing live static base, compares candidate SHA-256, keeps a full rollback copy and patch, swaps directories, invokes the established supervisor, verifies both local and public page/assets, and rolls back on failure. No database or server-source change is intended. Keep the full snapshots and validated patch manifests; merging two or more patches is tested with synthetic isolated files and can be applied against the original full base before any release.

## Content-addressed browser cache
The static wrapper serves exactly hashed, immutable Unity resources. The actual Chrome guest acceptance uses UnityCache IndexedDB for the 66 MB data container (the raw HTTP cache alone may skip large files). A warm actual guest reload showed zero transfer of all four core files; unchanged framework URL remained identical across two real builds. Safari/iPhone storage policies may differ; first access after migration or a changed container still transfers the complete changed resource. Neither server-side differential archives nor global release IDs claim browser byte-level patches.

For a wrapper-only release where static game trees are identical, also create an empty patch bridge from prior to new public revision so later merges retain a continuous version chain; verify the merged patch byte-for-byte. The actual cache release bridge 5edbff96d374→f22db8297b7e was 1,278 bytes, merged with the previous real content delta to 9,904,162 bytes, and restored exactly the current static tree. Do not use the bridge as an app-level browser patch.
