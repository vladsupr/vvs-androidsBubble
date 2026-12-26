# Third-party notices

Everything in this project is original work except the files and SDKs listed here.

## Accolade sound effects

Folder: `Assets/_Game/Resources/Audio/Accolades/`

All clips are by **Kenney** ([kenney.nl](https://www.kenney.nl)) and released into the public domain under
**Creative Commons Zero (CC0 1.0)**: <https://creativecommons.org/publicdomain/zero/1.0/>. Credit isn't required,
but we credit Kenney anyway. The files are unmodified copies, renamed by tier.

| File | Accolade | Original file | Pack |
|---|---|---|---|
| accolade-01.mp3 | Good! | pepSound1.mp3 | Digital SFX Set |
| accolade-02.mp3 | Great! | powerUp2.mp3 | Digital SFX Set |
| accolade-03.mp3 | Excellent! | phaserUp3.mp3 | Digital SFX Set |
| accolade-04.mp3 | Awesome! | powerUp12.mp3 | Digital SFX Set |
| accolade-05.mp3 | Super Combo! | zapThreeToneUp.mp3 | Digital SFX Set |
| accolade-06.mp3 | Fantastic! | threeTone2.mp3 | Digital SFX Set |
| accolade-07.mp3 | Incredible! | powerUp3.mp3 | Digital SFX Set |
| accolade-08.ogg | Unstoppable! | Audio/laserLarge_000.ogg | Sci-Fi Sounds 1.0 |
| accolade-09.ogg | Legendary! | Audio/forceField_000.ogg | Sci-Fi Sounds 1.0 |
| accolade-10.ogg | GODLIKE! | Audio/explosionCrunch_000.ogg | Sci-Fi Sounds 1.0 |
| accolade-11.ogg | Mind-Blowing! | Audio/explosionCrunch_002.ogg | Sci-Fi Sounds 1.0 |
| accolade-12.ogg | Mega Smash! | Audio/impactMetal_000.ogg | Sci-Fi Sounds 1.0 |
| accolade-13.ogg | Ultra Streak! | Audio/explosionCrunch_001.ogg | Sci-Fi Sounds 1.0 |
| accolade-14.ogg | Out of This World! | Audio/laserLarge_004.ogg | Sci-Fi Sounds 1.0 |
| accolade-15.ogg | Beyond Epic! | Audio/explosionCrunch_003.ogg | Sci-Fi Sounds 1.0 |
| accolade-16.ogg | LEGENDARY!!! | Audio/explosionCrunch_004.ogg | Sci-Fi Sounds 1.0 |

Sources:

- **Sci-Fi Sounds 1.0:** <https://kenney.nl/assets/sci-fi-sounds>, downloaded from the OpenGameArt mirror
  <https://opengameart.org/content/sci-fi-sounds> (`sci-fi_sounds.zip`). The pack's `License.txt` states
  "License: (Creative Commons Zero, CC0)".
- **Digital SFX Set** (63 digital sound effects): <https://opengameart.org/content/63-digital-sound-effects-lasers-phasers-space-etc>
  (`Digital_SFX_Set.zip`). It is licensed CC0 on that page. The pack's readme says "You may use these sounds in
  personal and commercial projects. Credit (www.kenney.nl) would be nice but is not mandatory."

## Ads and in-app purchase SDKs

These SDKs ship in every build of the game, but they are not stored in this repository. Unity's Package Manager
downloads the packages listed in `Packages/manifest.json` (exact versions in `Packages/packages-lock.json`). The
native SDKs are downloaded when a build is made. Each license below was read in the package's own license file.

| Package | Version | Source | License |
|---|---|---|---|
| Google Mobile Ads Unity plugin (`com.google.ads.mobile`) | 11.8.0 | [OpenUPM](https://openupm.com/packages/com.google.ads.mobile/) | Apache License 2.0 (`LICENSE.md`) |
| External Dependency Manager (`com.unity.external-dependency-manager`), required by the ads plugin | 2.2.0 | Unity registry | Unity Companion License. It includes Google's unity-jar-resolver under the Apache License 2.0 (`ThirdPartyNotices.md`) |
| Unity In-App Purchasing (`com.unity.purchasing`) | 5.6.2 | Unity registry | Unity Companion Package License v1.0 (`package.json`). `LICENSE.md` makes it subject to the terms of service for Unity's IAP service |
| Unity Services Core (`com.unity.services.core`), required by IAP | 1.19.1 | Unity registry | Unity Terms of Service (`LICENSE.md`) |
| Unity Deployment (`com.unity.services.deployment`, `com.unity.services.deployment.api`), required by IAP | 1.8.0, 1.1.3 | Unity registry | Unity Terms of Service (`LICENSE.md`) |
| Newtonsoft Json for Unity (`com.unity.nuget.newtonsoft-json`), required by Services Core | 3.2.2 | Unity registry | Unity Companion License (`LICENSE.md`) |

The ads plugin's dependency files (`GoogleMobileAdsDependencies.xml` and `GoogleUmpDependencies.xml`) name the
native SDKs that builds download:

- **Android**, from Google's Maven repository: `com.google.android.gms:play-services-ads` 25.6.0 and
  `com.google.android.ump:user-messaging-platform` 4.0.0, both under the
  [Android Software Development Kit License](https://developer.android.com/studio/terms.html), as their POM files
  state.
- **iOS**, through Swift Package Manager in the exported Xcode project: Google Mobile Ads 13.13 (up to the next major
  version) and Google User Messaging Platform 3.1.0, from
  [googleads/swift-package-manager-google-mobile-ads](https://github.com/googleads/swift-package-manager-google-mobile-ads)
  and
  [googleads/swift-package-manager-google-user-messaging-platform](https://github.com/googleads/swift-package-manager-google-user-messaging-platform).
  Each repository's `LICENSE` is the Apache License 2.0.

Showing ads also requires an AdMob account, which comes with Google's AdMob terms and policies.
