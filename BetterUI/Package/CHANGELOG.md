# Changelog
#### 2.8.2
- Reduce repeated HUD and minimap update work by refreshing values only when needed, throttling map and compass scans, and skipping hidden bar work. (jps60)
- Reuse skills rows and cache chest hover text with inventory and language invalidation while preserving permission checks. (jps60)
- Defer tooltip and HUD-editor work until needed, reduce repeated tooltip queries, and create follower rows on demand while narrowing barrier scans. (jps60)

#### 2.8.1
- Player HUD: the follower panel now keeps its top edge in place and grows only downward. The number of tiles shown depends on the screen space below the panel, and the health area on the left no longer limits it.

#### 2.8.0
- Player HUD: add `crosshairScale` to resize the normal and aiming crosshairs, with sharper normal crosshair lines when enlarged.
- Death recap: make the killer and damage values larger and bold.
- Player HUD: add a movable follower panel with up to 20 tiles, health bars, and Protection/Northern Vengeance barrier indicators. Unnamed Spirit Caller animals receive a display name, and BetterStaves Dead Raiser summons use the skeleton icon.

#### 2.7.0
- Player HUD: add compass that shows direction as well as nearby players and map markers. Based on Aedenthorn's Compass mod.
- Player HUD: Add World day and time to the minimap
- Player HUD: and inventory weight and slot capacity bars with independent fullness colors
- Hover: display container contents instead of just slots. Based on Aedenthorn's Show Container Contents mod.
- Character Edit: Add edit button to the player selection screen. Based on Aedenthorn's CharacterEditButton mod.
- Character Edit: replace Hair Tone and blondness sliders with Red, Blue, Green, and Brightness sliders to allow a greater color range.
- HUD Edit: Fix the size of the Build Hints and Combat hints windows so that they do not take up the whole screen
- HUD edit: Add a center-aligned grid for better alignment.
- Map: show player and cursor map coordinates on the large map. Based on Aedenthorn's Map Coordinates Display mod.
- Settings: fix settings that did not apply until after a restart to apply immediately

#### 2.6.1
- Arrange the death recap in two columns and show maximum stamina, armor, and total deaths.
- Display enemy stars as yellow symbols and remove the world day from the recap.

#### 2.6.0
- Add an optional death recap showing the cause of death, killing-blow damage, world day, days survived, maximum health, and active foods.
- Wait for confirmation before respawning, with mouse and controller support. The recap is enabled by default and can be disabled with `showDeathRecap`.

#### 2.5.17
- Coalesce matching top-left notifications, including XP updates, pickups, status toggles, and repeated notices. (jps60)

#### 2.5.16
- Improve enemy HUD, hotbar, inventory, and custom bar performance by reducing repeated UI updates. (jps60)
- Reduce startup configuration writes. (jps60)
- Prevent repeated enemy level prefixes from accumulating on hidden HUDs. (jps60)
#### 2.5.15
- fix the friendly creature health bars
- remove unneeded config option to turn the tamed creature health bar green (they are green in vanilla now)
- add upgrade preview stats to the forge of potential
- Fix character select stats throwing errors on Valheim 1.0.21
#### 2.5.13
- Remove the patch that has issues and wasn't even doing anything anyways.
#### 2.5.12
- Update README because Thunderstore still doesn't let me do this live.
#### 2.5.11
- Update for 1.0
#### 2.5.10
- Added a custom adrenaline bar, with the same rotation, scaling and HUD editing support as the health, stamina and eitr bars (`customAdrenalineBar`, disabled by default)
- Restored item tooltip information that the custom tooltip had fallen behind on:
    - Attack costs: stamina, eitr, health, health return on hit, and bow draw stamina drain
    - Damage multipliers for missing health
    - Status effects on utility items, trinkets, tools and other item types that previously showed none
    - Two handed left and non-equipable ammo item types, which previously showed no stats at all
    - Chain / spawn on hit effects, eitr regen modifier, full adrenaline effect, parry adrenaline and tamed only
    - New Game Plus level, item subtitle, quality level, and the name of a set effect
    - Appended item tooltips, such as the ones used by bait boxes
    - Food values now include your current maximums, and foods that only give stamina or eitr are no longer skipped
- Stacked items show both the single and total weight again
- Items are no longer marked as unteleportable when the server has the teleport all global key set
- Crafter names are run through the game's UGC filter again

#### 2.5.9
- Tooltip and skills fixes
- Boss health bar can be moved and scaled in HUD edit mode (wylker)

#### 2.5.8
- Update for Valheim 0.220.3

#### 2.5.7
- Maintenance release

#### 2.5.6
- Ashlands update

#### 2.5.5
- Fixed the build count on the character selection screen

#### 2.5.4
- Update for Valheim 0.217.28

#### 2.5.3
- Fixed item quality stars

#### 2.5.2
- Bug fixes

#### 2.5.1
- Bug fixes

#### 2.5.0
- Maintenance release

#### 2.4.4
- Fix for game version 0.217.14 (JuniorAndria)

#### 2.4.3
- Required updates for Valheim version 0.216.9

#### 2.4.2
- Fix enemy HUD

#### 2.4.1
- Resolve inventory related issues (thedefside)
- Resolve an issue where you could end up with no Food Bar due to conflicting config settings
- Inventory Tooltip improvements (MetricMike)
    - Show Eitr increase
    - Color code food values (red for health, yellow for stamina, blue for eitr)
    - Include food duration value in minutes

#### 2.4.0
- Overhauled general scaling and dimension as well as custom bar rotation system (Goldenrevolver):
    - in addition to being able to rotate the custom bars ingame using the new enum config, you can now also rotate them with the mouse wheel in edit mode while not holding down the modifier key. holding down the modifier key and scrolling still changes the scale for any UI element, but additionally while holding down the modifier key moving the mouse horizontally and vertically now changes the X and Y dimension respectively (X dimension support is completely new)
    - custom bar text now scales based on Y axis only (that means that the text is no longer distorted when changing only one dimension)
    - hotbar and inventory icons now scale ingame through new component
    - improved bar update performance by saving in local variables
- New features (Goldenrevolver)
    - added font option for custom bar text and custom food bar duration text
    - added option for bee hive hover text like fermenter hover text
    - added option to not show running exp notifications
- Fix compatibility with ComfyQuickSlots and Odin's QOL (BruceOfTheBow & Goldenrevolver)

#### 2.3.2
- Added backwards compatibility to older config versions (Goldenrevolver)
- Fixed having durability color disabled also disabling icon size rescaling (Goldenrevolver)

#### 2.3.0
- Color of the item movement speed tooltip is now set correctly (Goldenrevolver)
- The main menu player stats no longer display the kill count if it's zero (Goldenrevolver)
- The mod no longer always displays 'Lv.0' when the user has character XP disabled (Goldenrevolver)
- Removed floating food icon next to armor icon (Goldenrevolver)
- Add Custom Eitr Bar (Goldenrevolver)
- Enable user to enable or disable the custom health/food/stamina/xp bars without errors (still requires logout/restart) (Goldenrevolver)
- Change the default position and rotation of custom UI bars so they don't overlap (Goldenrevolver)
- Fix duplicate food bar when custom health bar disabled (Goldenrevolver)

#### 2.2.3
- Mistlands Compatibility (thedefside)

#### 2.2.2
- Fixed ability to move QuickSlotsHotkeyBar from Equipment and Quickslots (Dalayeth)
- Fixed character stats overlapping with "Cloud Save" (Dalayeth)

#### 2.2.1
- Added config option to enble showing your own player name/health bar/hp text above your player (redseiko)
- Performance improvements to the EnemyHud (redseiko)
- Fixed Custom HUD editing (thedefside)
- Fixed Custom Skills dialog (thedefside)
- Don't resize enemy hud heatlh bar if hp text is disabled (thedefside)

#### 2.1.0
- Re-organized the config file. Renamed some options and updated the descriptions. It is recommended that you back up your existing file, then remove it so a new one is generated
- Add config setting to enable writing debug messages to the bepinex log
- Enemy HUD changes:
    - Add config option to show other player's current and max health numbers in multiplayer
    - Add config options to adjust the font size of Enemy, Boss, and Player health
    - Add config option to change the health bar color for tamed creatures from red to green
    - Add config option to change enemy name color based on alerted status. If disabled vanilla alerted icons show
    - Fixed enemy level number not showing when enemyLvlStyle set to 1 or 2

#### 2.0.5
- Fixed an issue where Player couldn't jump after turning Character XP off and XP bar on (thanks to Varek!)

#### 2.0.4
- Fix Hover text on oven (you must point to the outer shell of the oven to see it)
- Update most custom HUD settings to default to disabled

#### 2.0.3
- Fix cooking stations not working (nandryshak)
- Fix enemy health bars (nandryshak)
- Fix food bar timer being stuck at default value (phtnk)
- Add config option to hide _just_ the XP bar on the bottom of the screen
- Add XP level progress % to Skills dialog window

#### 2.0.2
- Fixed issues with QuickSlots disappearing
- Custom elements now use game default rotations.

#### 2.0.1
- Fixed issues with custom elements
- Rotate custom elements via config
- Custom UI support for QuickSlots

#### 2.0.0
- Revamped config, old config causes issues (suggest deleting old and relaunch game)
- Ability to edit UI elements positions
- Added Custom elements (HP Bar, Stamina Bar, Food Bar)

#### 1.6.4
- Fixed fermenter hover text after game update 0.148.6
- Skill notifications are ingnored on lvl 100 skills
- Chest hovertext now has option to show avaible free slots.

#### 1.6.3
- Container hover text follows original format
- XP Notification customization (text size, extended information)

#### 1.6.2
- Fixed issues with enemyHud draw distance defaulting to smaller than game default
- Skill percentage text is now scaled with skillUITextSize

#### 1.6.1
- Fixed fishing rod causing skills to crash / losing session progress.
- Removed decimals from chest percentage.

#### 1.6.0
- Added custom map pin size (for the 4k gang)
- More hovertext information (Cooking station, chest)
- Fixed issue with XP notification caused crashing
- More modification options on cofig.

#### 1.5.1
- Fixed Player XP Bar scaling issues on > 16:9 resolutions. Please notify if you still have issues.
- Added custom hover text on plant & fermenter.
- Durability now supports Protanopia color palette.
- Other config edits.

#### 1.5.0
- Added custom tooltips
- Updated recipe information. Show clearly what stats are improving when upgrading.
- Show all active item stats by hovering over your armour amount.

#### 1.4.2
- Added skillUITextSize to config (Game still scales them)
- Padding fix on modded items quality stars
- Ability to toggle if chracter stats are visible

#### 1.4.1
- Hotfix on config values

#### 1.4.0
- Added Character Lvls + XP Bar to track progress
- More options to config
- Bug fixes on spawned items breaking items UI

#### 1.3.1
- Fixed durability bars sometime showing as empty
- Small code optimization
- Updated Icon & README

#### 1.3.0
- Added custom enemy hud
- Editable enemy hud visibility range.
- Ability to scale item image sizes. _Defaulted to 75% of original size._
- **Removed First Person Camera** _(There is an seperate mod for that, few updates coming soon.)_

#### 1.2.0
- Changed item levels to display as stars
- Added Character stats to character selection screen
- Minor tweaks on skill UI.

#### 1.1.0
- Added Colored Durability Bars
- Added options to disable UI modifications
- Added config options to edit FPS Toggle and FOV

#### 1.0.1
- Initial Release under Valheim Mods

#### 1.0.0
- Initial Release, but went under the wrong section
