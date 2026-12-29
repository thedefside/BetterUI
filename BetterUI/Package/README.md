[<p align="center"><img width="600" src="https://i.imgur.com/TvcCtRJ.png"></p>](https://valheim.thunderstore.io/package/thedefside/BetterUI_Reforged)

# BetterUI: Reforged for Valheim
This mod updates the game UI with few subtle edits.
You are able to edit and select what updates you want to use.

Community contributions are welcome! Submit issues and pull requests on [GitHub](https://github.com/thedefside/BetterUI).

## Table of Contents
1. [Features](#Features)
2. [Changelog](#Changelog)
3. [Installation](#Installation)
4. [FAQ](#FAQ)
5. [Thanks](#Thanks)  

## Features

#### Death recap
 - Shows the cause above two columns: killing-blow damage and total deaths on the left, and maximum health and stamina, armor, days survived, and active foods on the right. The cause and damage values are emphasized.
 - Waits for the Respawn button (or controller A) before respawning. Disable with `showDeathRecap`.

<img width="600" src="https://i.imgur.com/NnvpNtV.jpeg">

#### Add stats to the character select screen
 - Kills
 - Deaths
 - Crafts
 - Builds

<img width="600" src="https://i.imgur.com/N999gDx.jpeg">

#### Customizable Player HUD
 - Makes player HUD elements movemable
 - Shows a center-aligned grid while editing
 - Custom Health, Food, Stamina, Eitr, and Adrenaline bars that can be rotated and resized
 - Movable weight and thinner, equal-width inventory-slot bars, with rounded weight values and independent fullness colors; toggle `showInventoryCapacityBar` live and choose the icon side with `inventoryBarIconSide`
 - Show the world day and time below the minimap by default, or above it, with 12-hour or 24-hour time
 - Show a compass with nearby map markers and players sharing their position
 - Scale the normal and aiming crosshairs with `crosshairScale` (default `1.0`); the normal crosshair is sharper when enlarged
 - Adjust text sizes

<img width="600" src="https://i.imgur.com/PSIWiLy.jpeg">

#### Follower panel
 - Show a movable follower panel (`showFollowerPanel`, enabled by default): counts locally loaded followers and displays up to 20 tiles with icons, names, and health bars, depending on available screen space; the top edge stays where you place it and the list grows downward; hides when empty but remains editable
 - Pink icons identify Spirit Caller animals; red **P** and blue **N** shields mark Protection and Northern Vengeance barriers

<img width="220" src="https://i.imgur.com/vKFur2R.jpeg">

#### Customized Iventory Icons
 - Show item durability colors (green/yellow/orange/red) instead of white
 - Show item level in stars instead of numbers
 - Custom tooltips with more info
 - Preview stat changes when upgrading items, including at the Forge of Potential
 - Adjustable Icon scale
 - Show all character stats when hovering the Shield icon

<img width="600" src="https://i.imgur.com/5qojCbH.jpeg">

#### Customizable Skills
 - Adds XP level for your character
 - Custom Character level increase notification
 - Custom Skill dialog with more info
 - Notifications for all XP gains

<img width="600" src="https://i.imgur.com/QduyGDU.png">

#### Custom Hover Text
 - Fermentor, Cooking Stations, Bee hive, and plants shows either time remaining or % complete
 - Containers show their contents and occupied slots; disable with `showContainerContents`

<img width="600" src="https://i.imgur.com/5Zmbq5V.jpeg">

#### Custom Enemy HUD
 - Show Enemy level, stars, or both
 - Show enemy current/max health
 - Use the game's health bar colors for friendly and tamed creatures (the old `makeTamedHPGreen` setting is no longer used)
 - Show alerted status by changing the name color
 - Show other players current/max health
 - Customize text size
 - Show your own character's health bar above your head
 - Boss current/max health
 - Change distance enemy HUD appears

<img width="600" src="https://i.imgur.com/0ejZjYk.jpeg">

#### Custom Map
 - Change map pin size
 - Show player and cursor coordinates on the large map in X, Z, Y order. X is east/west, Z is north/south, and Y is player height or cursor terrain elevation.

#### Character appearance
 - Edit an existing character from the character selection screen
 - Use RGB and brightness sliders for hair and beard color during creation, editing, and barber customization
 - Disable character editing or RGB controls independently in the `13 - Character Edit` section

Existing player HUD settings move to `1 - Player HUD`. If chest hover text was disabled, container contents remain disabled after updating.

## Installation

#### Gale (recommended)
  1. Install [Gale](https://hexium.gg/mod-manager)
  2. Create a new profile or use the Default
  3. Select 'Online' from the left nav (house with magnifying glass)
  4. Search for 'BetterUI' and download
  5. Click 'Start Modded'

#### Manual
If you are installing this manually, do the following _(You will need Bepinex installed)_

1. Extract the archive into a folder. **Do not extract into the game folder.**
2. Move the contents of `plugins` folder into `<GameDirectory>\Bepinex\plugins`.
3. Run the game, it will generate automatically an configuration file into `<GameDirectory>\Bepinex\config`

## FAQ
__How can I see the Epic Loot info when I hover over an item in my iventory?__
 - In the config file, set `showCustomTooltips = false`

__When I use the config manager to change the config values, nothing happens. Why not?__
 - Most settings update immediately. If a setting does not take effect, log out and log back in to reload it.

__Can I hide the Yellow XP Bar at the bottom of the screen?__
 - Yes you can. Check config for `showCharacterXPBar` and set it to `false`

__Why are the star icons not showing on enemies anymore?__
 - If you want the stars back, edit _enemyLvlStyle_ in the config.
    - DefaultStars = vanilla stars only
    - PrefixLevelNumber = level number before name (Lvl 1 Greydwarf) with no stars
    - Both = stars & prefix

__How to turn off a specific hover text edit?__
 - You want to set the specific hover text option to Disabled.
 - Example: _timeLeftStyleFermenter = Disabled_

__How do I edit the player HUD?__
 - Press `ESC` to unlock cursor
 - `F7` | Toggle editing mode
 - `Mouse Left` | Hold to Drag elements
 - `Mouse Right` | Toggle editing layer
 - `Mouse Left` + `Mouse Wheel` | Hold and scroll to Rotate Custom Bar
 - `Left Ctrl` + `Mouse Left` + `Mouse Wheel` | Hold to scale width and height equally
 - `Left Ctrl` + `Mouse Left` + Drag pointer left/right | Scale width
 - `Left Ctrl` + `Mouse Left` + Drag pointer up/down | Scale height

 __How do I reset the Custom HUD positions?__
  - Clear out the value in the uiData field in the config

 # Thanks

 Thank you to all who have contributed to keeping this mod alive!
  - MKMasa
  - Goldenrevolver
  - Dayaleth
  - redseiko
  - nandryshak
  - MetricMike
  - BruceOfTheBow
  - phtnk
  - FelixReuthlinger
  - JuniorAndria
  - thedefside
  - Azumatt
  - jps60
