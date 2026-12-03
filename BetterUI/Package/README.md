[<p align="center"><img width="600" src="https://i.imgur.com/uo5x73K.png"></p>](https://valheim.thunderstore.io/package/BetterUI_ForeverMaintained/BetterUI_ForeverMaintained/)

# BetterUI: Forever Maintained for Valheim
This mod updates the game UI with few subtle edits.
You are able to edit and select what updates you want to use.


# Support

### Azumatt

`DISCORD:` azumatt

`STEAM:` https://steamcommunity.com/id/azumatt/

For questions or comments, find me in the Hexium, Odin Plus Team Discord or in my own:

<table width="100%">
  <tr>
    <td align="center">
      <a href="https://hexium.gg">
        <img
          src="https://hexium.gg/assets/Logo.png"
          alt="Hexium"
          width="64"/>
      </a>
    </td>

<td align="center">
      <a href="https://discord.gg/Pb6bVMnFb2">
        <img
          src="https://i.imgur.com/XXP6HCU.png"
          alt="Odin Plus Discord"
          width="64"/>
      </a>
    </td>
<td align="center">
      <a href="https://discord.gg/pdHgy6Bsng">
        <img
          src="https://i.imgur.com/Xlcbmm9.png"
          alt="Azumatt's Discord"
          width="64"/>
      </a>
    </td>
  </tr>
</table>

## Features


#### Customizable Player HUD
 - Makes player HUD elements movemable
 - Custom Health, Food, Stamina, Eitr, and Adrenaline bars that can be rotated and resized
 - Adjust text sizes

#### Customized Iventory Icons
 - Show item durability colors (green/yellow/orange/red) instead of white
 - Show item level in stars instead of numbers
 - Custom tooltips with more info
 - Preview stat changes when upgrading items, including at the Forge of Potential
 - Adjustable Icon scale
 - Show all character stats when hovering the Shield icon

#### Customizable Skills
 - Adds XP level for your character
 - Custom Character level increase notification
 - Custom Skill dialog with more info
 - Notifications for all XP gains

#### Custom Hover Text
 - Fermentor, Cooking Stations, Bee hive, and plants shows either time remaining or % complete
 - Chests can show % filled, filled/total, or just filled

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

#### Custom Map
 - Change map pin size

## Changelog

- Fixed some tooltip stuff, boss hud PR accepted, skills dialog fixes

Full Changelog can be found on the wiki tab for this mod here: [https://valheim.thunderstore.io/package/BetterUI_ForeverMaintained/BetterUI_ForeverMaintained/wiki/](https://valheim.thunderstore.io/package/BetterUI_ForeverMaintained/BetterUI_ForeverMaintained/wiki/)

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
 - Some config values are not loaded in real time. You must log out and log back in to see the changes.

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
