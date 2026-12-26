# Gridline GP | Unity 11.0

## Night Sprint

Choose Night Sprint for two laps of Marina Bay against seven AI cars in the selected weather. Regular Grand Prix races also use eight cars. Championship races keep their six-car field. Night circuits feature paired floodlights, illuminated towers, gantries and simulated light bands on the paint.

In Grand Prix, hold the throttle and tap DRS READY (F) on a dry straight above 115 km/h. Opening the wing reduces drag and grip. Braking, lifting, steering hard or approaching a bend closes it. Toggle traction control with TC (T). The sector map and pedal indicators help you time your inputs.

For an on-device check, run a dry sprint, brake with the wing open, then try rain. Compare frame pacing and moving highlights on the start straight in Lite and Sport.

## Live graphics preview

Teams opens in live 3D. Artwork switches to a static illustration. All twelve teams share the revised chassis. Sport and Ultra render a mirrored garage floor at 448 and 768 pixels wide respectively. Lite skips the extra camera. Only the garage uses this camera. The slab uses layer 2 (Ignore Raycast). Rain darkens the asphalt and adds fine highlights to close-up bodywork.

On device, compare Sport with Lite in the garage, rotate the car and check wheel contact, then switch to a wet session and back to dry. Check the reflection orientation, frame pacing and shader support on Metal before distribution. The driver and body are still procedural models.

## Teams

Select **Teams** on the main menu. Volt, Corsa, Solar, Jade, Nova, Frost, Titan, Pulse, Viper, Regal, Tidal and Orbit each have a one-driver launch photo generated for Gridline and a separate **Live 3D** preview with your driver and car. Tap **Full** to hide controls and tap again to return. The photos have fixed faces and numbers. Live 3D shows the procedural models used by the game.

A mint dot marks the fitted livery. **Back** restores your previous look. **Apply Team Kit** saves new paint, wrap, wheel finish, carbon coverage, helmet and suit colours. Your race number, driver identity, car, upgrades and career records stay intact. The team badge follows the matching paint, trim and pattern combination. Changing any of these can remove the badge. Season targets are personal goals with no extra payout. Test with Tools/TeamTest.cs and Design.cs.


A C# open-wheel racing prototype for mobile and desktop. Try a time trial on one of ten circuits, tune steering response and brake bias, or race friends on a private network. [First drive and test plan](START-HERE.md).

## Install once on a Mac

    git clone --single-branch --branch unity-v8 https://github.com/Jeet-Bharucha/gridline-gp.git "$HOME/GridlineGP"

In Unity Hub add the Unity subfolder of GridlineGP. Keep your previous project and Xcode export. After import, use the Gridline menu.

- **Update Game Files** fetches this branch and fast-forwards your checkout. Save your work first. It stops on staged edits, changed tracked source, or diverging commits. Unity may regenerate ProjectVersion.txt. Git checks for conflicting edits to that file during the merge. Only update from a trusted branch because Unity loads editor code on import.
- **Run on my iPhone** switches to iOS if needed. Choose it again after switching. On first use select the folder containing your working Unity-iPhone.xcodeproj to reuse your team ID locally. Connect your unlocked phone. Unity exports into Builds and requests a launch through Xcode. Check signing and destination in Xcode if prompted. The same bundle ID updates the app in place. Keep manual export as a fallback.
- Use the same tested revision on all devices for a race. This updater runs in the Editor only. It does not publish builds or push changes to friends.

## Editor setup

Open this folder as a project in Unity Hub with Unity 6000.7.1f1 or a later 6.7 LTS patch. Allow Unity Package Manager to finish on the first launch. The editor setup creates Gridline.unity and the Universal Render Pipeline assets. If necessary select **Gridline → Prepare time trial** and open Assets/Gridline.unity. Press Play.

## V9 checks

The main menu shows V9.1. Open Change Circuit and tap a venue to preview the layout. Red marks the timing line. Green, amber and blue show three equal-distance sectors. Use Circuit loads the selected track. Split deltas compare with earlier sectors in the session. Race results show your best and last lap.

From factory paint, tap Carbon once, check for SAVED / CARBON FULL and relaunch to check persistence. Paint swatches expose the selected paint channel again. Buying a chassis or an upgrade plays a two-note coin sound and shows credits spent. Cosmetic edits use a lighter chime. Mute suppresses both. Try an unaffordable upgrade to check that no purchase sound plays.

Tools/V9Test.cs exercises the guided lane and lap clock on all ten layouts with Drive.cs. The checks do not cover visuals, device storage or audio output.

## Inspection bay

Garage > Livery > Carbon cycles through full composite, body, trim and exposed parts. A two-over-two weave changes sheen with viewing angle. Try the front view and Detail view with FX Sport or Ultra. Photo hides the controls. Tap anywhere to return. Rotation is available before hiding the controls.

Garage > Driver changes face, complexion, hair, helmet, race suit and piping. Select Portrait to inspect the face. The player wears a helmet during racing. The podium uses your local driver selection. Choose Done to save. Clan rooms synchronize the car finish, helmet and suit colors. Face and hair are local. Update every device and the optional relay together. The models and surface maps are procedural.

## Garage controls

Choose **Garage > Livery**. Select Body or Trim and tap a swatch. Cycle Wrap, surface finish and Rim. Tap each digit to change your race number. View cycles through full car, overhead and nose. Choose Done to save locally. Reset Look restores cobalt and pearl with number 07. Paint and numbers are cosmetic.

Clan Race now sends your look, driver colors and chassis appearance to other players. Update all players together. Rebuild the optional relay if used. The older Friend Duel mode shows a stand-in opponent. Numbers can be shared by multiple drivers.

## Race day in V9

Choose Change Circuit on the main menu and click any of the ten tracks. Career follows its own calendar. Grand Prix and Career end with the trophy lift, crowd and fanfare. In network races leave the game open until each driver finishes or disconnects. A duel needs two finish times. Clan races exclude DNFs. Time Trial is endless solo practice with personal bests.

The top three awards are 1,500 credits and 5 blueprints, 1,000 and 3, then 650 and 2. Results shows the amounts by place. Each device saves its own driver payout. Remaining finishers receive participation rewards. Replaying the podium only restarts the presentation.

## Getting friends into the same race

This folder is source for Unity. The host and friends need the same game build version. Unity is only needed to make the builds. Gridline menu build commands show the finished output when successful. Share the whole Windows player folder, a properly signed Mac app, the Android test APK or a TestFlight invitation for iPhone. Xcode export by itself cannot be installed as an iPhone app. For iOS, select a signing team and an available bundle ID in Xcode. Archive the build and upload through App Store Connect, then use TestFlight to invite external testers after approval.

For an in-person test, start Clan Race on the same private Wi-Fi. Use Copy Invite to copy the host address, race settings and invite. Send it privately to players who already have V8. Verify the IP if the host has several network adapters. This invitation does not install the game or provide internet hosting. Match the settings before joining. The first connected driver starts the race.

Shared features include circuit selection, steering, braking, cameras, boost, lap times and results. Opponent contact, mechanical damage, pit stops, tyre strategy and weather changes apply to Grand Prix and Career. Friend and clan races use standardized performance and clear weather. Garage balances, career, personal records and clan totals are device-local. No live Supabase project, permanent online account, store listing or public server is included.

## Quick start

Desktop shows the keyboard guide when you launch. Press Enter or Save and Return to dismiss it. Choose Driver Setup to reopen it. Mobile builds show labelled steering and pedal pads. The desktop Unity Editor uses keyboard controls. ERS boosts acceleration while you hold the accelerator and Space, or the mobile Hold ERS Boost pad, above 54 km/h in races. Braking recharges it. Two fictional illuminated tunnels are added to each layout.

## Clan Race with 2 to 12 people

Everyone including the optional relay should use V9. Choose your circuit and lap count in Grand Prix before selecting Clan Race. On the same trusted Wi-Fi, one player selects Host Room and shares the displayed IPv4 address and invite. Other drivers enter those values and select Join Room. Allow local network access when prompted. If the displayed host IP belongs to another adapter, use the Wi-Fi IPv4 address. Keep the host game open through results.

Pick a driver name and one to four letters or digits as a clan tag. Matching tags form a team. The first connected driver starts the race. The room locks at launch. Race cars are non-contact. Finishers earn 12 points for first, 11 for second and so on. Clan totals sum the drivers' points. Disconnected drivers score zero. Stay through results to save completed clan races and points locally. Tags are self-selected and are not verified accounts. The room does not provide chat, invitations through an external service or public matchmaking.

For friends away from home, use a reachable private IPv4 network with UDP 41788, or run the included optional ClanServer on a trusted private .NET 10 host. Set GRIDLINE_ROOM to eight uppercase letters or digits and run `dotnet run --project Relay/ClanServer.csproj`. In this case everyone selects Join Room with the same invite and server IPv4. The first driver sets the circuit and lap count. One server handles one race room at a time. The protocol trusts driver timing and does not encrypt data. Restrict access to trusted players. No server is deployed with the ZIP. The two-player Friend Duel below is a separate option.

## Race modes

Grand Prix starts you sixth against five computer drivers. Choose 1, 3 or 5 laps and Rookie, Sport or Pro. Hold Space or ERS while accelerating above 54 km/h for extra power. Brake to replenish energy. Follow a rival closely on a straight for a tow. Grand Prix rivals make contact and can cause performance damage. Time Trial saves local personal bests separately for each assist configuration.

Friend Duel in Local Wi-Fi mode is an experimental two-player race. Both players need this same version running on a trusted private network. Select the same circuit and lap count. One driver selects Host Duel and shares the displayed local IPv4 address with the other. The second driver enters that address and selects Join IP. Allow local network access when prompted. If the host has multiple adapters, check its Wi-Fi IPv4 address. UDP port 41786 must be accessible locally. Keep both games in the foreground until both finish. Choose Leave to exit. No internet server, authentication, account or port forwarding is required. If a network isolates devices, use another private network. Each player reports their own timing, so this mode is for casual play.

FX Sport adds colour grading, glow, vignetting and speed-sensitive camera blur. FX Sport is the default. FX Ultra adds a live mirror. Lite disables post-processing. Line toggles coloured corner warnings. These are fixed hints based on bend severity. Tap the colour name to cycle six liveries in solo modes. Duel uses red and blue.

## Garage

Use Garage to view the car and standing driver. Hold either Rotate button to turn the preview. Select Skin to open Livery for six patterns and twelve paint swatches. Choose Driver to preview helmet and suit colours on the full driver. Select Done to save. Use Garage to spend earned credits and blueprint parts on three chassis variants and engine or aero levels. Selecting a priced button spends the displayed amount. Driver lets you change the name, helmet, suit and paint. Choose Done to save. Career runs a ten-round three-lap championship with Sport opponents. Completing races awards credits and blueprints. Points for unfinished rivals follow their running order at the player finish. Progress saves on this device only.

Strategy sets Grand Prix weather and starting compound. Career uses changing weather. Choose the tyre beside PIT for the next stop. Book with PIT or B before reaching the last 320 metres of a non-final lap. Guided control slows the car to 80 km/h, crosses the timing line and stops on the left apron about 84 metres into the new lap. Service takes three seconds plus repairs. Control returns after the merge. This lane follows the track edge and uses the same placement rule at every venue. Your other assists are optional. Time trials and friend races use standard performance, clear weather and no contact damage.

The fourth camera faces the car from the front. Press C or CAM three times from the initial view. Try Grand Prix with FX Sport. Press C again to return to chase view. These are original procedural models with synthetic sound and simplified driving physics.

## Online friend duel

The optional Node relay is included as source and has not been deployed. It runs one casual, non-contact room. For a local test on macOS with Node installed, from the extracted project folder run the following command. Replace the sample invite with a new eight-digit value, first digit 1 through 9.

    GRIDLINE_ROOM=48271639 node Relay/duel.cjs

By default the relay listens on loopback only. For remote friends the relay needs a reachable host. Set GRIDLINE_BIND to that host's network interface IPv4 address and allow UDP 41787 only from the two players, preferably on a private network. Use a fresh invite per session. This test protocol has no transport encryption or identity verification. Use a trusted network and never enter passwords. Stop with Control+C.

On both clients choose Friend Duel and toggle Local Wi-Fi to Online. Enter the relay's reachable IPv4 address in the lower field and the same eight-digit invite above. Choose matching tracks and lap counts. One driver picks Host Duel, the other Join Room. Wait 12 seconds between rejoining with new clients. Local Wi-Fi mode still works without a relay.

## Controls

Pick a circuit, choose assisted or manual steering, and start the session. Hold Gas to accelerate. All assists start off. Steering assistance follows the bend without targeting the middle. Braking assistance and traction control are separate options. The grey runoff has less grip. Scraping a wall costs speed. Steer away to rejoin. On a keyboard use WASD or arrows, C to change camera, P or Escape to pause and R to restart in solo races. Escape leaves a multiplayer race. Landscape touch controls support simultaneous steering and braking. Personal bests are stored per circuit and assist setting on this device.

## Building

On an M1 Pro Mac, install the Apple Silicon Editor with iOS Build Support and install Xcode from the Mac App Store. Launch Xcode once to finish setup. For a quick desktop test, open the project in Unity and press Play. For an iPhone build, switch to iOS in File → Build Profiles, then select Gridline → Export iPhone Xcode project. Choose a new empty folder outside the project. Open Unity-iPhone.xcodeproj in Xcode, select your signing team, set a unique bundle identifier, choose your connected iPhone and press Run. No Apple account credentials are included in this prototype.

On Mac choose **Gridline > Build Mac** for a standalone app. Select **Gridline → Build Windows** to create Builds/Windows/GridlineGP.exe with its supporting files. For Android install Android Build Support, Android SDK & NDK Tools and OpenJDK in Hub. Switch the active build target to Android in File → Build Profiles, then choose **Gridline → Build Android test APK**. The default package identifier is provisional. This is a local ARM64 test build, without store signing.

## Scope and data

Gridline GP V9 includes solo laps, six-car races and two-player local network racing. It does not connect to Supabase or modify the browser game. This build includes synthesized audio and a live circuit map. Car contact and damage are simplified. The garage and progress use local PlayerPrefs. There are no real-money purchases, cloud accounts or public matchmaking. Circuit outlines are based on Tomislav Bacinger's MIT-licensed dataset, with the notice in Assets/Resources/CircuitLicense.txt. Heights and scenery are approximate. The car is an original procedural design.

Run node Tools/tracks.cjs from this directory to regenerate the circuit resource from the circuit source. Tools/Smoke.cs tests the standalone driving model with Assets/Scripts/Drive.cs. No Unity engine libraries are needed for that test.

Tools/WeekendTest.cs tests six-car races and UDP loopback. Compile it separately with Drive.cs, Grid.cs and Duel.cs, then run from the project root.

Tools/SeasonTest.cs covers career, weather, collisions and service. Compile with Career.cs, Drive.cs, Grid.cs and Duel.cs. Pass a local test invite as an argument to check the running loopback relay instead.
