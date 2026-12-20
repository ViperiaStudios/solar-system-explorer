# Solar Explorer

This is the separate phone and tablet project. The desktop project remains in its original folder. Changes in one copy do not automatically update the other.

## Try a flight

After the doors open, tap Earth. Drag a finger across it to turn the camera, then spread two fingers to move closer. Pinch them together to pull back. Tap with two fingers once to see the Solar System again. Two more two-finger taps take you through the Solar Neighborhood to Nearby Galaxies.

![The Solar System in landscape with the mobile controls](Documentation/mobile-landscape.png)

See the [portrait view](Documentation/mobile-portrait.png) and [open menu](Documentation/mobile-menu.png). On a short landscape screen the permanent labels give way to the destination row, so the planets stay visible.

## Touch controls

| Action | Gesture or button |
| --- | --- |
| Visit a planet, star, system or galaxy | Tap the object, a floating name or its destination in the bottom row. Swipe that row sideways for more choices. |
| Preview a planet | Rest one finger on a planet in our Solar System for a moment to highlight it. Lift without opening an article. |
| Rotate | Drag one finger on a selected world, a map or the Modern view. In the Traditional overview, use Top View or Angled to change perspective. |
| Zoom | Spread two fingers to move closer. Pinch them together to pull back up to 30% beyond a planet's starting distance. Start on the sky or the object, clear of buttons and articles. |
| Step out one level | Briefly touch the view with two fingers together, then lift both without sliding. Zoom Out and the article's X do the same thing where available. Android Back also steps out. |
| Go home | Open Menu at the top left, then tap Our Solar System. |
| Cycle through our planets and Sun | Open Menu and tap Previous World or Next World. The bottom row is a shortcut to any specific world. |
| Fly with the Sun | Tap Modern in the Solar System or on the Milky Way map. Tap a planet to track it, then Follow Sun to return. Traditional View takes you back to your starting view. |
| Read an article | Swipe up and down inside it. The source link at the bottom opens in the browser. |
| Restore the camera | Tap Reset View where available. In the Traditional overview, Our Solar System resets the zoom. |
| Control motion | Pause or Resume controls animation. Smooth or Instant changes how the camera moves between destinations. Orbits toggles paths and trails. |
| Leave | Android uses Menu > Quit > Quit to send the app to the background. To close it completely, dismiss it from Recents. On iPhone and iPad, Menu > How to Exit explains the Home gesture or Home button. |

Wait for the camera to arrive before starting a new gesture. If you rotate the device mid-gesture, lift your fingers and start again. Opening the menu blocks input to the scene. Tap X or the dark area to dismiss it.

## TestFlight builds

Use the [iOS build instructions](Tools/iOS/README.md) for Unity Build Automation and App Store Connect. The local Xcode export is unsigned.

## Local builds

Use Unity 6000.3.25f1 and open `Assets/SolarExplorer/Scenes/SolarSystem.unity`. The mobile copy also displays touch instructions when previewed in the editor. Its mouse and keyboard controls are available for development. Confirming Quit in the editor stops Play Mode.

1. In **File > Build Profiles**, switch to Android or iOS.
2. For a local Android test, turn off App Bundle and Export Project. Choose **Solar Explorer > Build > Android Test APK**. The output is `Builds/Android/SolarExplorer.apk` for ARM64 devices. The test build uses the local debug signing key.
3. For iPhone or iPad, choose **Solar Explorer > Build > Export iOS Xcode Project**. The output in `Builds/iOS` requires Xcode on macOS and Apple signing to install. The development identifier is `com.viperiastudios.solarexplorer`. Confirm availability before distribution.

Use **Solar Explorer > Run Scene Checks and Previews** and **Run Universe Checks and Previews** to exercise the simulated controls and layouts. The scene tests cover the Sun and eight planets, gestures, the menu, canceling Quit, travel, pause and reset. The atlas tests include the two-finger route through the Solar Neighborhood to Nearby Galaxies and the menu shortcut home.

Before distributing, check touch feel, performance, audio after switching apps, rotation and the exit flow on actual devices.
