# Gridline GP 8.0 | One complete Unity project

Keep your V7 Unity folder and Xcode export as backups. You can skip the separate steering file. Everything needed from V7 is here.

## Manual export on your Mac (fallback)

1. Follow the clone instructions in README.md. For a ZIP install, extract to a fresh folder and skip the Git updater. In Unity Hub choose Add > Add project from disk. Select Unity, the folder containing Assets, Packages and ProjectSettings.
2. Open with Unity 6000.7.1f1 and allow package import. If an empty scene stays visible, select Gridline > Prepare time trial, then double-click Gridline in Assets. Press Play for a keyboard test.
3. Use File > Build Profiles and switch to iOS. Select Gridline > Export iPhone Xcode project and choose a new empty folder outside Unity. Keep the V7 export.
4. Open Unity-iPhone.xcodeproj. Select the Unity-iPhone target, Signing & Capabilities, automatic signing and your existing Personal Team. The bundle ID com.jeetbharucha.gridlinegp matches your previous build. Running it updates that app in place. Keep the old app installed to give local progress the best chance of carrying over. To install separately, change the final segment to gridlinegpv8 and expect a fresh save.
5. Select your unlocked phone in Xcode and press Command + R. The export includes the plist repair and attempts the two prior Xcode workarounds. Check GameAssembly > User Script Sandboxing and UnityFramework > Enable Module Verifier only if the old errors recur. Both target overrides are set to No for this trusted local prototype. This allows the game assembly build script to access files outside its declared inputs and skips framework header verification. Review before using third-party plugins or distributing the game.

## First drive

Start in Time Trial at Monza with Steer Off, Sport, Quick response, Buttons and Auto. Brake before the first chicane and compare the response on a short tap and a held press. The mobile change is strongest below 90 km/h and fades out by 198 km/h. If it still feels slow, choose Driver Setup > Response > Sharp. The car will still run wide when it exceeds tyre grip. Steer On follows the road tangent.

- Driver Setup remembers settings locally. Arcade removes the extra lockup, spin and thermal penalties. Sport softens them. Sim uses the full simplified model. Assists are independent. Wing trades speed for fast-corner grip. Brake bias affects stability and locking.
- In Slide mode drag across the left pad. For Tilt, hold the phone in landscape at your preferred angle as you start the race. Analog pedals give more pressure toward the top. Vibration is optional and uses the phone's standard feedback.
- Tyre data shows front left, front right, rear left, rear right in Celsius. Pressures are initial values in PSI. Try different compounds in Grand Prix. Time Trial uses separate best times for the new physics and setups.
- For manual gears, use G - and G + or Q and E. Shift near the end of the light bar. Downshifts that would over-rev are blocked. The gearbox is an eight-speed approximation.
- Tap CAM once from chase view for the cockpit. Ultra adds a rear camera during racing. Sport keeps post-processing with one camera. Use Lite if performance drops. Engine, boost and transmission sounds are synthesized.
- Test one race offline before using Clan Race. All players should use V8. LAN rooms support up to 12 total clients. Internet play needs a reachable relay. See README.md. No hosted backend, store payment or distribution changes are included.

## Verification

The included Tools/V8Test.cs exercises assisted laps with changing weather on ten tracks at three handling levels, gear changes, lockup protection and asymmetric tyre heating. Compile it with Drive.cs and Grid.cs and UNITY_IOS defined, then run from this folder. The gearbox-only test flattens the sample track curvature in memory to isolate acceleration. Other tests are described in README.md.

This source package uses original procedural graphics and simplified handling. Actual device performance, iOS export, haptics, tilt direction, mirror framing, audio mix and network races between phones need on-device checks.
