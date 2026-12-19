# Solar Explorer internal TestFlight builds

Use a dedicated Unity Build Automation target for this project. Choose the repository root on `codex/mobile-testflight`. Keep automatic builds and pull request builds off. Only run a reviewed commit from this project, since the build uses protected credentials.

| Setting | Value |
| --- | --- |
| Platform | iOS device, iPhone and iPad |
| Editor | Unity 6000.3.25f1 |
| Builder | macOS, Xcode 26.5 or a compatible supported release |
| Scene | `Assets/SolarExplorer/Scenes/SolarSystem.unity` |
| Identifier | `com.viperiastudios.solarexplorer` |
| Development build | Off |
| Pre-build script | `Tools/iOS/prebuild.sh` |
| Pre-export method | `SolarExplorer.Editor.SolarTestFlight.PreExport` |
| Custom Fastlane configuration | `Tools/iOS/ucb_xcode_fastlane.json` |
| Signing | App Store Connect distribution profile for this identifier and its matching Apple Distribution certificate |

## Private configuration

Use the numeric Apple ID shown in the Solar Explorer app record for `SOLAR_ASC_APP_ID`. Store the App Store Connect API key ID, issuer ID and Base64-encoded private key in the target's protected environment as `SOLAR_ASC_KEY_ID`, `SOLAR_ASC_ISSUER_ID` and `SOLAR_ASC_PRIVATE_KEY_BASE64`. Keep signing files, passwords and private values out of the repository and build logs.

## Verification

1. Check the target branch and commit before starting the build. The pre-export method uses Unity's `UCB_BUILD_NUMBER` for the iOS build number. Each upload of the same version needs a new number.
2. Check for `SOLAR_IOS_READY` and a successful Xcode archive. Fastlane checks the signed app identifier and uploads the package to App Store Connect. The upload step does not assign testers or submit the app for public release.
3. Wait for Apple to finish processing. Review any export compliance questions for Solar Explorer itself. In TestFlight, add the valid build to the app's internal group and confirm the intended tester can install it.
