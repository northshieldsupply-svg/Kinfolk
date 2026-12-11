# Kinfolk: milestone 3, "the long reign"

A small village you can actually run: build, assign workers, gather, store food, and survive the winter.

> **Not fully tested in Unity yet.** These scripts were written without a Unity install, so the first time you open them there may be a small compile error or two. If the Console shows red errors, copy the first one into the chat and it will get fixed.

## What's in it

- **Map:** 80 x 80 tiles with forests and rocky areas. The ground changes colour with the seasons (green, golden autumn, snowy winter) and the light gets colder in winter.
- **Time:** 2.5 real minutes per season, 10 minutes per year. Speed buttons top right: pause, 1x, 2x, 4x.
- **Start:** a Chieftain's Hut (royal seat and storehouse), the King and Queen (gold crowns), and 15 villagers in a few families.
- **Resources:** wood, stone, food, shown in the top bar. Food has a green (+) or red (-) showing whether farms are keeping up with what people will eat this season.
- **Buildings:** House (5 beds), Farm, Woodcutter, Quarry. Tap **BUILD** at the bottom.
- **Jobs:** tap a building and look at its Workers list. Villagers are sorted by how well they fit the job. Tap **Assign**. They walk to work, work, carry the result to the Chieftain's Hut (you'll see a coloured box over their head), and repeat.
- **Skills:** every villager has 12 skills shown as level / potential, plus Charisma, Intelligence, Strength and Composure. Working trains the job's skill up to the villager's potential, and higher skill means faster work. Stronger villagers have bigger bodies.
- **Food and winter:** everyone eats at the end of each season, and 1.5x more in winter. Farms stop in winter. Not enough food means people lose health. Homeless villagers lose health at the end of winter. At 0 health they die.
- **Nature matters:** a Woodcutter needs trees nearby and a Quarry needs rocks. The building's panel tells you if it's slowed down.
- **Alerts:** messages on the left. Red is urgent, yellow needs attention, blue is news. Tap one to dismiss it.

## New in milestone 2: the bottom bar tabs

- **Kingdom:** the royal family and the king's six ruler stats, gold income, army strength, how many kingdoms you rule, and the asteroid countdown (year 600).
- **People:** everyone in one list. Sort by name, age, job, health or best skill; filter to idle people, soldiers, spies or royals; tap a name to jump to them. **Optimize Workforce** gives every job to the best person for it (farms first).
- **Diplomacy:** 10 rival kingdoms, each with a clan colour, a king with hidden traits, and an opinion of you. Send envoys (they also learn the king's traits), give gold or food, sign a trade pact (+gold every season), form an alliance, arrange a royal marriage (a noble joins your court), then **unite your kingdoms** so their people join yours. War is the last resort: it angers everyone and feeds the hidden collusion meter.
- **Military:** draft villagers as soldiers (they carry spears and stop working), see your commander and army strength, attack kingdoms you're at war with. Battles pause the game and play out with a tug-of-war **momentum bar**. Destroy an enemy's army to conquer them (their people join you) or make them a vassal (they pay gold). Send **spies** to read enemy strength, learn ruler traits, and estimate the **collusion meter**. Spies can get caught.
- **Records:** the Hall of Records. A chronicle of big moments, each king's reign record and the epithet it earned ("the Peacemaker", "the Conqueror", rare combos like "the Unifier"), family names alive and gone, and a short life story for everyone who ever lived.
- **Gold** is now in the top bar. The Chieftain's Hut makes some every season; trade pacts and vassals add more. Gold is for diplomacy and spies, never construction.

## New in milestone 3: the long reign

- **Families and succession:** couples marry, babies are born (not in winter), children grow up at 14 and inherit stats from both parents. Everyone has a hidden death age (royals 55-80). When the ruler dies the castle bell tolls and you pick the heir. Skipping the eldest angers people and the passed-over sibling may plot. No heir means the bloodline ends: game over.
- **Council and coups:** upgrade the Chieftain's Hut to a Longhouse for 3 council seats (more at higher levels). Elections every 5 years with win chances; feasts and bribes help, bribes can cause a scandal. Councillors and royals can plot coups; a Spy House and high Intrigue uncover them (Kingdom tab > Plots: arrest or appease).
- **Champion duels:** Military > Wars > Duel. Pick a champion (top soldiers or the king). Spies give a rough guess of their champion; they may swap. Win and the kingdom and its army are yours. Lose and the game is over.
- **Happiness:** 0-100 per person with reasons (food variety, housing, warmth, temple, tavern ale, luxuries, wars, grief, scandals). Unhappy people work slower; very unhappy towns riot. Royal feasts help.
- **Disasters:** plague, earthquake, fire, blizzard, flood, drought (from year 3).
- **30 buildings with levels 1-5:** food chains (wheat > flour > bread, meat + salt > salted meat, barley > ale), mine, smithy, armory, weaver, salt works, herbalist, healer, temple, tavern, market, stable, barracks, spy house, school, watchtower, well, roads. Upgrade from a building's panel. The royal seat grows Chieftain's Hut > Longhouse > Great Hall > Keep > Castle.
- **Resources:** 21 kinds; the top bar shows the main ones and **More** opens the rest. Food spoils (granaries and salt slow it). Winter burns firewood and needs clothing.
- **Techs and live bonuses:** 16 permanent techs found by doing things or learned from partners, plus live bonuses that only last while their condition holds (Kingdom > Knowledge).
- **The world map:** rival villages with borders and clan colours, fog of war, scouts (Military > Scouts), walking envoys and merchant carts. Only kingdoms you've found show in Diplomacy.
- **Trade:** buy and sell at the Market; how much per season depends on market level, horses and pacts.
- **Weather and sound:** rain, snow, storms and mood lighting; a generated bell, drums, wind and birds.
- **Screens:** tap alerts to jump the camera, alert log, minimap (tap to jump), big-event popups that auto-pause, settings menu (mute alert types, auto-pause, volume), a guided tutorial.
- **Save/load:** Menu > Save, autosave every spring, load from the menu or after a game over.
- **Win and lose:** unite the world before the asteroid in year 600. Lose if everyone dies, the bloodline ends, the king falls in battle or loses a duel. Achievements (kept across games) and an epithet board in Records.

Not yet: revolts in merged lands, pathfinding, builders, real 3D art and phone UI.

## Controls

| Action | PC / Editor | Phone |
|---|---|---|
| Zoom | Mouse wheel | Pinch |
| Pan | Left-click and drag | One-finger drag |
| Select villager or building | Click it | Tap it |
| Close panel | Click empty ground or X | Tap empty ground or X |
| Place a building | Outline follows the mouse, click to place | Tap a spot, then tap it again or press Place |
| Cancel placing | Esc or Cancel | Cancel |

## Setup (open this repo in Unity)

1. Install **Unity Hub** from unity.com/download, then install a **Unity 6** editor (the one marked LTS). Tick **Android Build Support** if you want phone builds later.
2. Get this project onto your computer: on the GitHub page press the green **Code** button > **Download ZIP**, then unzip it (or clone it with GitHub Desktop, which makes pulling fixes easier).
3. In Unity Hub: **Projects > Add > Add project from disk**, pick the unzipped `Kinfolk` folder (the one that has `Assets` and `Packages` inside). Pick your Unity 6 version if it asks.
4. Open it. The first open takes a few minutes. If a box asks to enable the new Input System backends and restart, press **Yes**.
5. Press **Play**. You don't need to make a scene or add anything: the game starts itself.

### Optional: your own settings file

All the numbers (season length, starting resources, food eaten, building costs, workers per building, work speed) live in one settings file.

1. In the Project window, right-click > **Create > Kinfolk > Game Settings**.
2. Click the `Game` object and drag the new GameSettings file onto its **Settings** slot.
3. Click the GameSettings file to change numbers. Change them while the game is stopped.

Without a settings file the game uses the defaults, so this step isn't required.

## What to try (about 15 minutes)

1. Press **4x** to speed things up. Tap the **Chieftain's Hut** to see the King and Queen live there.
2. Tap **BUILD > Farm** and place it near the village. Watch it rise. When it's done, tap it and assign the 4 villagers at the top of the list (best farmers first).
3. Build a **Woodcutter** next to a forest. Tap it and check it says "Working" and not "not enough trees". Assign 3 workers. Wood should start climbing as they carry logs home.
4. Build **Houses** before the first winter. The top bar shows how many people are homeless.
5. Tap a working villager to see their skills. Come back later and their job skill will have gone up, until it reaches their potential.
6. Check the food indicator in autumn. If it's red (-), build another farm or you'll go hungry in winter.
7. Survive the first winter. Then try failing on purpose: no farms and no houses, and watch the alerts.
8. Build a **Quarry** by the grey rocks to get stone (farms need some).

## How the code is organised

Each folder is a system, and each file does one thing. Everything is created by `KinfolkBootstrap`, so there's nothing to drag around in the scene.

| Folder | What's inside |
|---|---|
| `Core/` | `KinfolkBootstrap` (starts everything), `GameSettings` (all numbers), `BuildingDef` (building recipe cards), `GameEnums` (lists of resources, skills, buildings), `GameEvents` (the notice board systems use to talk), `Shapes` (placeholder art helper) |
| `Time/` | `GameClock` (seasons, years, speed), `SeasonVisuals` (season colours) |
| `Economy/` | `ResourceBank` (stored wood/stone/food), `FoodSystem` (eating, hunger, cold) |
| `Map/` | `GridMap` (tiles, ground, trees, rocks), `NatureNode` (marks a tree or rock) |
| `Buildings/` | `Building`, `BuildingManager`, `BuildingPlacer`, `BuildingVisuals` |
| `Villagers/` | `Villager`, `VillagerData` (stats), `VillagerGenerator` (random people), `VillagerBrain` (what to do), `VillagerMover` (walking), `VillagerVisuals`, `VillagerManager` (everyone, homes, deaths) |
| `Input/` | `PointerInput` (mouse + touch), `TapTracker`, `SelectionManager`, `UIBlocker` |
| `CameraControl/` | `BirdsEyeCamera` |
| `UI/` | `TopBarUI`, `BottomBarUI` (with build menu), `InfoPanelUI`, `AlertsUI`, `UIStyle` |

**Where future systems plug in:** `GameEvents` already announces villager deaths, new villagers, finished buildings, and season and year changes. The Hall of Records, dynasty, happiness and the alert log can listen to those without changing existing code. The King already has the six ruler stats. Loyalty is shown as a range that narrows each year. The bottom bar has Kingdom, People, Diplomacy, Military and Records tabs waiting.

## Simplified on purpose (for now)

- The UI uses Unity's quick built-in "OnGUI" system so it needs no setup. It's for testing, and the real phone UI comes later.
- Buildings finish on their own after a few seconds. There are no builders yet.
- Villagers walk in straight lines, even through buildings. Pathfinding (NavMesh) comes later.

## If something goes wrong

- **Red error about `UnityEngine.InputSystem`:** open **Window > Package Manager > Unity Registry**, install **Input System**, and say Yes to the restart.
- **Nothing responds to clicks or taps:** go to **Edit > Project Settings > Player > Other Settings > Active Input Handling** and set it to **Both**.
- **Everything is pink:** the project isn't URP. Make a new project with the **Universal 3D** template.
- **Any other red error:** copy the first one (double-click it to see the file and line) and send it over.

These files can be pushed to the GitHub repo once it's set up.
