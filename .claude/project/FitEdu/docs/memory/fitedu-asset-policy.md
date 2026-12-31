---
name: fitedu-asset-policy
description: "FitEdu images must be CC0/public domain/own work, each covered by the asset manifest guard test"
metadata:
  node_type: memory
  type: project
  originSessionId: bd1df2f3-b74b-4424-8eb8-53a2c524f1c9
  modified: 2026-10-15T13:33:34.332Z
---

Owner rule: only CC0 / public-domain / own-work assets. Exercise photos come from Free Exercise DB
(github.com/yuhonas/free-exercise-db, Unlicense), the home hero from Wikimedia Commons (CC0), brand art is own work.
Every file under `src/FitEdu.Web/wwwroot/images` (+ favicons) needs a row in `docs/assets/asset-manifest.json`
(human table `docs/assets/ASSET-MANIFEST.md`); `AssetManifestTests` fails otherwise. Excluded: Pexels/Unsplash/
Pixabay, wger, Everkinetic (CC-BY-SA), exrx.net media (copyright; facts only).
The raw downloads (staging folder `C:\Users\GS\Desktop\Dev\_asset-staging`) were deleted on 2026-10-15 at the owner's request; the app only uses the converted copies committed under wwwroot/images. To regenerate, download again from the same sources into a fresh staging folder outside the repo.

**Why:** the owner wants no licence risk in a public repo.
**How to apply:** ask the owner before downloading anything new; one batched approval table; never sign in anywhere.
