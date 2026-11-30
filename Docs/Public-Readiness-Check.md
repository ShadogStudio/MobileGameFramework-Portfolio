# Public-preparation checks — 2026-11-29

## External assets

- Kenney: included CC0 notices retained.
- Pretendard: complete official upstream LICENSE restored, including Adobe/Inter/M+ copyright notices missing from the earlier abbreviated copy. Download SHA256: 82E9C8A4B203261F10DDBA1296422D64914FF3D4B7BD8A12896D03F0F088D70A.
- Generated font assets: distribution copy uses LRPortfolio object/family/file names for SDF atlases and materials. Original Pretendard OTF files are unchanged. Existing GUIDs and source font references are preserved; generated assets remain under OFL 1.1. This is a conservative application of the modified-font naming guidance, not a claim of separate font authorship.
- Unity TMP shaders: 23 files compared with the installed uGUI 2.0.0 TMP Essential Resources package; contents match after normalizing line endings/outer whitespace. uGUI copyright notice and the referenced Unity Companion License text are included under Docs/Licenses.
- Project source code remains without an open-source license. External licenses do not grant a blanket license to the project code.

Sources:
- https://github.com/orioncactus/pretendard/blob/main/LICENSE
- https://openfontlicense.org/ofl-faq/ (section 3)
- https://unity.com/legal/licenses/unity-companion-license

## Reproduction method

The tracked source snapshot was exported into a separate temporary folder with no original Library, UserSettings, private Firebase/EOS configuration or gameplay saves. Exact installed Vendor SDKs and Google Sign-In/mediation source dependencies were restored there. The Google OAuth client ID was cleared. Unity 6000.3.20f1 batch mode was used; no Play Mode, real purchasing, game authentication, EOS saves or event publication was requested.

This checks a fresh project Library on the existing Windows PC. Existing machine package caches, installed SDKs and Unity license are available. It does not prove a new PC can download every dependency from scratch, and does not validate Android/iOS player builds or devices.

## Result

- Fresh project Library: script compilation completed successfully in Unity 6000.3.20f1.
- Batch verification exited with code 0. A mock purchase granted 100 coins, a repeated callback did not grant again, and reloading the temporary session retained the balance.
- Real purchases remained OFF; the verification used its own Temp/MockIap session, with no game service calls or existing gameplay-save modifications.
- Original OTF hashes match the development project. Generated atlas/material GUIDs are unchanged.
- Not tested: a different PC with empty download caches, Android/iOS player build/install, mobile native SDK behaviour, real authentication/purchasing/deletion/server integration.

This is a successful editor compilation and isolated functional smoke check, not a release/mobile player build certification. The repository remains PRIVATE, v2.0.0 is unchanged, and no open-source license has been granted to project code.

Final follow-up: renamed TMP font assets loaded with family name LRPortfolio and valid materials/shaders; repeated batch compilation/mock-purchase check exited 0 (RELEASE_CHECK_PASSED).
