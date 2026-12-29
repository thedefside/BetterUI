[<p align="center"><img width="600" src="https://i.imgur.com/TvcCtRJ.png"></p>](https://valheim.thunderstore.io/package/thedefside/BetterUI_Reforged)


[![](https://img.shields.io/endpoint?label=TS%20Downloads&style=flat-square&url=https%3A%2F%2Fvalheim-modtracker.vercel.app%2Fthunderstore%2Fthedefside%2FBetterUI_Reforged%2Fdownloads)](https://valheim.thunderstore.io/package/thedefside/BetterUI_Reforged/)

# BetterUI 
The main idea behind *BetterUI* is to make the interface of [Valheim](https://www.valheimgame.com/) more pleasant and easier to understand.  
I'll add slowly new additions to the mod - and fix bugs that users report.

Community contributions are welcome! Submit issues and pull requests on [GitHub](https://github.com/thedefside/BetterUI).

The death recap shows the cause above two columns: killing-blow damage and total deaths on the left, and maximum health and stamina, armor, days survived, and active foods on the right. The cause and damage values are emphasized. It waits for the Respawn button or controller A; set `showDeathRecap` to `false` to use the normal death screen.

Version 2.7 adds map coordinates, container contents, a minimap clock and compass, character editing and RGB hair controls, and movable inventory-capacity bars. Each feature can be configured independently. The weight and slot bars are enabled by default and can be toggled without logging out.

Existing player HUD settings move into the `1 - Player HUD` section. A previously disabled chest hover setting remains disabled; otherwise container contents are enabled by default.

Set `crosshairScale` in `1 - Player HUD` to resize the normal and aiming crosshairs. The default is `1.0`; larger values use a sharper normal crosshair.

The movable follower panel is enabled by default (`showFollowerPanel`). It counts locally loaded followers, shows up to 20 tiles with health bars depending on available screen space, and hides when empty. Its top edge stays put while the list grows downward. Pink icons mark Spirit Caller animals; red **P** and blue **N** shields indicate Protection and Northern Vengeance barriers. The panel remains movable in HUD editing mode when empty.

## Where to download 
[Thunderstore](https://valheim.thunderstore.io/package/thedefside/BetterUI_Reforged/)  _*suggesting to use their mod manager for an quick & easy install_ ([r2modman](https://valheim.thunderstore.io/package/ebkr/r2modman/))

## Project Structure
[/](/BetterUI/) - Project root  
[/GameClasses](/BetterUI/GameClasses) - HarmonyPatches under the original game classes.  
[/Patches](/BetterUI/Patches) - Supporting functions for specific patches.  
[/Package](/BetterUI/Package) - Package for Thunderstore upload.  

## Developing environment
#### Game Directory
- If your valheim game directory is not the standard windows location `C:\Program Files (x86)\Steam\steamapps\common\Valheim`, edit [GameDir.targets](/BetterUI/GameDir.targets) accordingly
- Remember to not stage and commit any changes to `GameDir.targets`
#### BepInEx
 - Download and install [BepInEx](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/) *(this is an Valheim specific pack)*
 - Follow the information under manual install
#### BepInEx Publicizer
 - To get access on games private functions, you need the publicized assembly files
 - Install an assembly publicizer for BepInEx from:  https://github.com/MrPurple6411/Bepinex-Tools/releases/tag/1.0.0-Publicizer
 - The `Bepinex-Publicizer` folder from the `.zip` should be placed under `<ValheimGameDirectory>\BepInEx\plugins`
 - Run the game once, BepInEx console should pop-up. At the background, BepInEx Publicizer will create assemblies  
 under `<ValheimGameDirectory>\valheim_Data\Managed\publicized_assemblies`
 - Regenerate the publicized assemblies after game updates so the mod compiles against the current game API.
 
 You should now successfully build this project 🎉
 
 ## Additional info
 To view the actual game code, download [dnSpy](https://github.com/dnSpy/dnSpy/releases/tag/v6.1.8) and open `assembly_valheim.dll` with it.  
 The file is located under `<ValheimGameDirectory>\valheim_Data\Managed\`
 
 This mod is created using [HarmonyX](https://github.com/BepInEx/HarmonyX), info about their syntax is found [here](https://harmony.pardeike.net/articles/patching.html).
