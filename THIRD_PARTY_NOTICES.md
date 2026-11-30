# Third-party notices

The project does not grant a blanket license over third-party assets or SDKs. This notice identifies included materials and excluded dependencies; each provider's original terms remain applicable. The project's own source code has not been assigned an open-source license.

| Material | Location | Notice / status |
|---|---|---|
| Kenney UI Pack, Game Icons, Board Game Icons | Assets/MobileGameFramework/UI/Kenney; Assets/ThirdParty/kenney_*; UI copies under Assets/ThirdParty/UnusedUI | CC0, Kenney / Kenney Vleugels. Original notices are preserved in the Kenney UI directory and relevant source directories. |
| Pretendard font files and generated TMP font assets | Assets/MobileGameFramework/Fonts/Pretendard | SIL Open Font License 1.1. Copyright 2021 Kil Hyung-jin. Read the included LICENSE.txt, including Reserved Font Name terms. The complete upstream notice is preserved. Generated SDF atlases use the distinct name LRPortfolio and remain under OFL; original OTF files are unchanged. See GENERATED-FONTS.md in that folder. |
| Unity/TextMesh Pro resources, shaders, generated project settings | Assets/TextMesh Pro; Assets/Settings; ProjectSettings | Unity-provided/generated materials, not claimed as original framework code. Applicable Unity package/distribution terms remain separate. Installed uGUI copyright notice and the referenced Unity Companion License are included under Docs/Licenses. |
| Firebase, Google Mobile Ads, Google Sign-In, EOS, mediation packages | Not bundled; see Docs/V2-Setup.md | Obtain from the provider under its terms. SDK-Fingerprints.json identifies local source packages, not redistribution permission. |
| ConsolePro / RainbowFolders | Excluded | Optional external editor tools; not required for the framework and not licensed by this project. |

## Original notices included

- [Kenney UI Pack](Assets/MobileGameFramework/UI/Kenney/License.txt)
- [Kenney Game Icons](Assets/MobileGameFramework/UI/Kenney/License-GameIcons.txt)
- [Kenney Board Game Icons](Assets/MobileGameFramework/UI/Kenney/License-BoardGameIcons.txt)
- [Pretendard OFL notice](Assets/MobileGameFramework/Fonts/Pretendard/LICENSE.txt)

## Portfolio screenshots

Docs/Preview contains captures of this project's Unity UI using the assets above. Preview values are examples, not real account/transaction data. The screenshots do not imply endorsement by Unity, Google, Epic, Kenney, or the font author.

## Source usage

No MIT, Apache-2.0, or other open-source license is granted for the project's own code at this stage. Portfolio review does not add a general permission for commercial reuse or redistribution. Public GitHub viewing/forking rights, if the repository is later made public, are governed by GitHub's terms; this notice is not a technical download restriction. See [GitHub's licensing guidance](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository).

## License sources checked (2026-11-29)
- [uGUI notice](Docs/Licenses/Unity-uGUI.md), copied from installed uGUI 2.0.0.
- [Unity Companion License v1.4](Docs/Licenses/Unity-Companion-License.txt), official text retrieved from https://unity.com/legal/licenses/unity-companion-license (HTML markup removed).
- Pretendard's complete upstream LICENSE retrieved from https://raw.githubusercontent.com/orioncactus/pretendard/main/LICENSE; includes upstream Adobe/Inter/M+ notices.
- Generated font renaming is a conservative distribution measure following https://openfontlicense.org/ofl-faq/ section 3. It does not alter the original development project.

## Public snapshot asset provenance

The existing blue Currency UI border image is retained unchanged. On 2026-11-30, the project owner confirmed that it came from the Kenney pack. The pack is distributed under CC0; the individual image was not independently hash-matched to an official download. See [Public-Snapshot.md](Docs/Public-Snapshot.md) for the file path and SHA-256. All original third-party notices remain included.
