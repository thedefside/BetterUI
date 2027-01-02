using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BetterUI.GameClasses;

using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BetterUI
{
    [BepInPlugin(GUID, MODNAME, VERSION)]
    public class Main : BaseUnityPlugin
    {
        #region[Declarations]

        public const string
          MODNAME = "BetterUI",
          AUTHOR = "MK",
          GUID = AUTHOR + "_" + MODNAME,
          VERSION = "2.8.2";

        internal static ManualLogSource log;
        internal readonly Harmony harmony;
        internal readonly Assembly assembly;

        // Player HUD
        public static ConfigEntry<bool> enablePlayerHudEditing;

        public static ConfigEntry<KeyCode> togglePlayerHudEditModeKey;
        public static ConfigEntry<KeyCode> modKeyPrimary;
        public static ConfigEntry<KeyCode> modKeySecondary;
        public static ConfigEntry<CustomBarState> customHealthBar;
        public static ConfigEntry<CustomBarState> customStaminaBar;
        public static ConfigEntry<CustomBarState> customEitrBar;
        public static ConfigEntry<CustomBarState> customAdrenalineBar;
        public static ConfigEntry<CustomBarState> customFoodBar;
        public static ConfigEntry<int> customBarTextSize;
        public static ConfigEntry<int> customFoodBarTextSize;
        public static ConfigEntry<bool> showInventoryCapacityBar;
        public static ConfigEntry<InventoryBarIconSide> inventoryBarIconSide;
        public static ConfigEntry<float> crosshairScale;
        public static ConfigEntry<bool> showFollowerPanel;
        public static ConfigEntry<bool> showWorldDayTime;
        public static ConfigEntry<bool> dayTimeBelowMinimap;
        public static ConfigEntry<bool> dayTime24Hour;
        public static ConfigEntry<bool> showCompass;
        public static ConfigEntry<bool> compassUsePlayerDirection;
        public static ConfigEntry<bool> compassShowCenter;
        public static ConfigEntry<bool> compassShowMapMarkers;
        public static ConfigEntry<bool> compassShowPlayers;
        public static ConfigEntry<bool> enableCharacterEdit;
        public static ConfigEntry<bool> enableRgbHair;

        // Death recap
        public static ConfigEntry<bool> showDeathRecap;

        // Player Inventory
        public static ConfigEntry<DurabilityBarStyle> durabilityBarColorPalette;

        public static ConfigEntry<bool> showItemStars;
        public static ConfigEntry<bool> showCustomCharInfo;
        public static ConfigEntry<bool> showCustomTooltips;
        public static ConfigEntry<bool> showCombinedItemStats;
        public static ConfigEntry<float> iconScaleSize;

        // Skill UI
        public static ConfigEntry<bool> customSkillUI;

        public static ConfigEntry<int> skillUITextSize;

        // HoverTexts
        public static ConfigEntry<TimeLeftStyle> timeLeftHoverTextFermenter;

        public static ConfigEntry<TimeLeftStyle> timeLeftHoverTextPlant;
        public static ConfigEntry<TimeLeftStyle> timeLeftHoverTextCookingStation;
        public static ConfigEntry<TimeLeftStyle> timeLeftHoverTextBeeHive;
        public static ConfigEntry<bool> showContainerContents;

        // Character XP
        public static ConfigEntry<bool> showCharacterXP;

        public static ConfigEntry<bool> showCharacterXpBar;
        public static ConfigEntry<bool> showXPNotifications;
        public static ConfigEntry<bool> extendedXPNotification;
        public static ConfigEntry<bool> skipRunningSkillNotifications;
        public static ConfigEntry<int> notificationTextSizeXP;

        // Enemy HUD
        public static ConfigEntry<bool> customEnemyHud;

        public static ConfigEntry<bool> showEnemyHPText;
        public static ConfigEntry<EnemyLevelStyle> enemyLevelStyle;
        public static ConfigEntry<int> enemyNameTextSize;
        public static ConfigEntry<int> enemyHPTextSize;
        public static ConfigEntry<int> playerHPTextSize;
        public static ConfigEntry<bool> showPlayerHPText;
        public static ConfigEntry<bool> showLocalPlayerEnemyHud;
        public static ConfigEntry<int> bossHPTextSize;
        public static ConfigEntry<float> maxShowDistance;
        public static ConfigEntry<bool> useCustomAlertedStatus;

        // Map
        public static ConfigEntry<float> mapPinScaleSize;
        public static ConfigEntry<bool> showMapCoordinates;

        // xUIData
        public static ConfigEntry<string> uiData;

        // Debug
        public static ConfigEntry<bool> isDebug;

        #endregion

        public Main()
        {
            log = Logger;
            harmony = new Harmony(GUID);
            assembly = Assembly.GetExecutingAssembly();
        }

        public void Awake()
        {
            // Binding and migrating ~60 entries would otherwise rewrite the config file after each one.
            bool saveOnConfigSet = Config.SaveOnConfigSet;
            Config.SaveOnConfigSet = false;

            string sectionName;

            //
            // Player HUD
            sectionName = "1 - Player HUD";

            togglePlayerHudEditModeKey = Config.Bind(sectionName, nameof(togglePlayerHudEditModeKey), KeyCode.F7,
                "Key used to toggle Player HUD editing mode. Accepted values: https://docs.unity3d.com/ScriptReference/KeyCode.html");

            modKeyPrimary = Config.Bind(sectionName, nameof(modKeyPrimary), KeyCode.Mouse0,
                "Key needed to be held down to change an elements position by moving the mouse, as well as its rotation with the mouse wheel if supported. Accepted values: https://docs.unity3d.com/ScriptReference/KeyCode.html");

            modKeySecondary = Config.Bind(sectionName, nameof(modKeySecondary), KeyCode.LeftControl,
                "Key needed to be held down to change an elements scale with the mouse wheel, as well as its X and Y dimensions by moving the mouse. Accepted Values: https://docs.unity3d.com/ScriptReference/KeyCode.html");

            customBarTextSize = Config.Bind(sectionName, nameof(customBarTextSize), 15, "Font size of the text on the custom bars.");
            customFoodBarTextSize = Config.Bind(sectionName, nameof(customFoodBarTextSize), 15, "Font size of the duration text of food items in the custom food bar.");
            showInventoryCapacityBar = Config.Bind(sectionName, nameof(showInventoryCapacityBar), true, "Show movable weight and inventory slot bars.");
            inventoryBarIconSide = Config.Bind(sectionName, nameof(inventoryBarIconSide), InventoryBarIconSide.Left, "Place the inventory capacity icon to the left or right of the bars.");
            crosshairScale = Config.Bind(sectionName, nameof(crosshairScale), 1f, "Scale the normal and aiming crosshairs by this factor. 1 is the original size; the minimum is 0.1.");
            showFollowerPanel = Config.Bind(sectionName, nameof(showFollowerPanel), true, "Show a movable panel for locally loaded followers, with up to 20 tiles depending on available screen space.");

            enablePlayerHudEditing = BindMovedHudSetting(nameof(enablePlayerHudEditing), true, "Enable the ability to edit the player HUD by pressing a hotkey.");

            bool healthDefault = GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD", "useCustomHealthBar"), false);
            healthDefault |= GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD (Requires Logout)", "useCustomHealthBar"), false);
            customHealthBar = BindMovedHudSetting(nameof(customHealthBar), healthDefault ? CustomBarState.on0Degrees : CustomBarState.off, $"Resizable, rotatable HP bar. This bar will always be the same size and will not get longer when you eat. Will also disable the default food bar, so {nameof(customFoodBar)} will be enabled automatically.");
            customHealthBar.SettingChanged += (_, _) => CustomHealthBar_SettingChanged();
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD", "healthBarRotation"));
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD (Requires Logout)", "customHealthBarRotation"));

            bool staminaDefault = GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD", "useCustomStaminaBar"), false);
            staminaDefault |= GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD (Requires Logout)", "useCustomStaminaBar"), false);
            customStaminaBar = BindMovedHudSetting(nameof(customStaminaBar), staminaDefault ? CustomBarState.on0Degrees : CustomBarState.off, "Resizable, rotatable stamina bar. This bar will always be visible and will not get longer when you eat.");
            customStaminaBar.SettingChanged += (_, _) => CustomStaminaBar_SettingChanged();
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD", "staminaBarRotation"));
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD (Requires Logout)", "customStaminaBarRotation"));

            bool foodDefault = GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD", "useCustomFoodBar"), false);
            foodDefault |= GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD (Requires Logout)", "useCustomFoodBar"), false);
            customFoodBar = BindMovedHudSetting(nameof(customFoodBar), foodDefault ? CustomBarState.on0Degrees : CustomBarState.off, $"Resizable, rotatable food bar. Requires {nameof(customHealthBar)}.");
            // if the customHealthBar is enabled the vanilla food bar is removed. If the customeFoodBAr is disabled, enable it so the user doesn't end up with no food bar.
            if (customHealthBar.Value != CustomBarState.off && customFoodBar.Value == CustomBarState.off)
            {
                customFoodBar.Value = CustomBarState.on0Degrees;
            }
            customFoodBar.SettingChanged += (_, _) => CustomFoodBar_SettingChanged();
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD", "foodBarRotation"));
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD (Requires Logout)", "customFoodBarRotation"));

            bool eitrDefault = GetOldOrDefaultConfigValue(new ConfigDefinition("1 - Player HUD", "useCustomEitrBar"), false);
            customEitrBar = BindMovedHudSetting(nameof(customEitrBar), eitrDefault ? CustomBarState.on0Degrees : CustomBarState.off, "Resizable, rotatable eitr bar. If you don't know what this is yet, just keep it disabled. This bar will always be visible and will not get longer when you eat.");
            customEitrBar.SettingChanged += (_, _) => CustomEitrBar_SettingChanged();
            RemoveOldConfigValue<int>(new ConfigDefinition("1 - Player HUD (Requires Logout)", "customSpoilerBarRotation"));

            customAdrenalineBar = BindMovedHudSetting(nameof(customAdrenalineBar), CustomBarState.off, "Resizable, rotatable adrenaline bar. If you don't know what this is yet, just keep it disabled. This bar will always be visible and will not get longer when you eat.");
            customAdrenalineBar.SettingChanged += (_, _) => CustomAdrenalineBar_SettingChanged();

            //
            // Character Inventory
            sectionName = "2 - Character Inventory";

            bool wasColorOnDefault = GetOldOrDefaultConfigValue(new ConfigDefinition(sectionName, "showDurabilityColor"), true);
            int colorDefault = GetOldOrDefaultConfigValue(new ConfigDefinition(sectionName, "durabilityColorPalette"), 0);
            durabilityBarColorPalette = Config.Bind(sectionName, nameof(durabilityBarColorPalette), IntToDurabilityBarStyle(wasColorOnDefault, colorDefault), "Change durability bar colors. Options: 0 = Green, Yellow, Orange, Red, 1 = White, Light Yellow, Light Cyan, Blue.");

            showItemStars = Config.Bind(sectionName, nameof(showItemStars), true, "Show item quality as stars.");

            showCustomCharInfo = Config.Bind(sectionName, nameof(showCustomCharInfo), true, "Show Deaths, Builds, and Crafts stats on character selection screen. Also shows the Kills stat if something increases it (the base game doesn't).");

            showCustomTooltips = Config.Bind(sectionName, nameof(showCustomTooltips), true, "Show more info on inventory item tooltips. Automatically disabled this if using Epic Loot for compatibility.");

            showCombinedItemStats = Config.Bind(sectionName, nameof(showCombinedItemStats), true, "Show all item stats when mouse is hovered over armor amount.");

            iconScaleSize = Config.Bind(sectionName, nameof(iconScaleSize), 1f, "Scale item icon by this factor. Ex. 0.75 makes them 75% of their original size.");

            //
            // Skills UI
            sectionName = "3 - Character Skills";

            customSkillUI = Config.Bind(sectionName, nameof(customSkillUI), false, "Toggle the use of the custom skills UI.");

            skillUITextSize = Config.Bind(sectionName, nameof(skillUITextSize), 14, "Select text size of the skills UI.");

            //
            // Hover Text
            sectionName = "4 - Hover Text";
            int timeLeftDefault;

            timeLeftDefault = GetOldOrDefaultConfigValue(new ConfigDefinition(sectionName, "timeLeftStyleFermenter"), 2);
            timeLeftHoverTextFermenter = Config.Bind(sectionName, nameof(timeLeftHoverTextFermenter), IntToTimeLeftStyle(timeLeftDefault), "Select duration display. Disabled = Default, PercentageDone = % Done, MinutesSecondsLeft = min:sec left.");

            timeLeftDefault = GetOldOrDefaultConfigValue(new ConfigDefinition(sectionName, "timeLeftStylePlant"), 2);
            timeLeftHoverTextPlant = Config.Bind(sectionName, nameof(timeLeftHoverTextPlant), IntToTimeLeftStyle(timeLeftDefault), "Select duration display. Disabled = Default, PercentageDone = % Done, MinutesSecondsLeft = min:sec left.");

            timeLeftDefault = GetOldOrDefaultConfigValue(new ConfigDefinition(sectionName, "timeLeftStyleCookingStation"), 2);
            timeLeftHoverTextCookingStation = Config.Bind(sectionName, nameof(timeLeftHoverTextCookingStation), IntToTimeLeftStyle(timeLeftDefault), "Select duration display. Disabled = Default, PercentageDone = % Done, MinutesSecondsLeft = min:sec left.");

            timeLeftHoverTextBeeHive = Config.Bind(sectionName, nameof(timeLeftHoverTextBeeHive), TimeLeftStyle.MinutesSecondsLeft, "Select duration display. Disabled = Default, PercentageDone = % Done, MinutesSecondsLeft = min:sec left.");

            showContainerContents = BindContainerContents(sectionName);

            //
            // Character XP
            sectionName = "5 - Character XP";

            showCharacterXP = Config.Bind(sectionName, nameof(showCharacterXP), true, "Enable character XP. This combines all skill levels to show overall character progress.");
            showCharacterXP.SettingChanged += (_, _) => BetterHud.InvalidateCharacterXP();

            showXPNotifications = Config.Bind(sectionName, nameof(showXPNotifications), true, "Show whenever you gain xp from actions.");

            notificationTextSizeXP = Config.Bind(sectionName, nameof(notificationTextSizeXP), 14, "XP notification font size.");

            extendedXPNotification = Config.Bind(sectionName, nameof(extendedXPNotification), false, "Extend notification with: (xp gained) [current/overall xp].");

            skipRunningSkillNotifications = Config.Bind(sectionName, nameof(skipRunningSkillNotifications), true, "Whether to ignore xp gain notifications for the running skill.");

            bool expBarDefault = true;
            if (TryGetOldConfigValue(new ConfigDefinition("5 - Character XP (Requires Logout)", nameof(showCharacterXpBar)), ref expBarDefault))
            {
                // The logout-section value was the active setting in earlier versions.
                bool obsoleteValue = true;
                TryGetOldConfigValue(new ConfigDefinition(sectionName, nameof(showCharacterXpBar)), ref obsoleteValue);
            }
            showCharacterXpBar = Config.Bind(sectionName, nameof(showCharacterXpBar), expBarDefault, "Show Character XP bar on the bottom of the screen. Character XP must be enabled.");

            //
            // Enemy HUD
            sectionName = "6 - Enemy HUD";

            customEnemyHud = Config.Bind(sectionName, nameof(customEnemyHud), true, "Enable custom enemy HUD changes. If this is set to false, all options in this section will be disabled.");

            useCustomAlertedStatus = Config.Bind(sectionName, nameof(useCustomAlertedStatus), true, "Hide the vanilla alerted icons above the enemy health bar and instead change the color of the name based on the alerted status.");

            showEnemyHPText = Config.Bind(sectionName, nameof(showEnemyHPText), true, "Show the text with HP amount on enemy health bars.");

            int enemyLevelStyleDefault = GetOldOrDefaultConfigValue(new ConfigDefinition(sectionName, "enemyLvlStyle"), 0);
            enemyLevelStyle = Config.Bind(sectionName, nameof(enemyLevelStyle), IntToEnemyLevelStyle(enemyLevelStyleDefault), "Choose how enemy level is shown.");

            enemyNameTextSize = Config.Bind(sectionName, nameof(enemyNameTextSize), 14, "Font size of the name on the enemy.");

            enemyHPTextSize = Config.Bind(sectionName, nameof(enemyHPTextSize), 10, "Font size of the HP text on the enemy health bar.");

            showPlayerHPText = Config.Bind(sectionName, nameof(showPlayerHPText), true, "Show the health numbers on other player's health bar in multiplayer.");

            showLocalPlayerEnemyHud = Config.Bind(sectionName, nameof(showLocalPlayerEnemyHud), false, "Show the enemy HUD/ health Bar for your player.");
            showLocalPlayerEnemyHud.SettingChanged += (_, _) => BetterEnemyHud.ShowLocalPlayerEnemyHudConfigChanged();

            playerHPTextSize = Config.Bind(sectionName, nameof(playerHPTextSize), 10, "The size of the font to display on other player's health bar in multiplayer.");

            bossHPTextSize = Config.Bind(sectionName, nameof(bossHPTextSize), 14, "The size of the font to display on the boss's health bar.");

            maxShowDistance = Config.Bind(sectionName, nameof(maxShowDistance), 1f, "How far you will see enemy HP Bar. This is a multiplier, 1 is game default, 2 is twice as far (valid range: 0 to 3).");

            //
            // Map
            sectionName = "7 - Map";

            mapPinScaleSize = Config.Bind(sectionName, nameof(mapPinScaleSize), 1f, "Scale map pins by this factor. Ex. 1.5 makes them 150% of their original size.");
            showMapCoordinates = Config.Bind(sectionName, nameof(showMapCoordinates), true, "Show player and cursor coordinates while the large map is open.");

            //
            // Debug
            sectionName = "8 - Debug";

            isDebug = Config.Bind(sectionName, nameof(isDebug), false, "Enable debug logging.");

            //
            // xDataUI
            sectionName = "9 - xDataUI";
            uiData = Config.Bind(sectionName, nameof(uiData), "none", "This is your customized UI info. Edit to none, if having issues or wanting to reset positions.");

            //
            // Death recap
            sectionName = "10 - Death Recap";
            showDeathRecap = Config.Bind(sectionName, nameof(showDeathRecap), true,
                "Show a death recap and wait for confirmation before respawning.");

            sectionName = "11 - Day and Time";
            showWorldDayTime = Config.Bind(sectionName, nameof(showWorldDayTime), true, "Show the world day and time by the minimap.");
            dayTimeBelowMinimap = Config.Bind(sectionName, nameof(dayTimeBelowMinimap), true, "Place the day and time below the minimap instead of above it.");
            dayTime24Hour = Config.Bind(sectionName, nameof(dayTime24Hour), true, "Display world time using a 24-hour clock.");

            sectionName = "12 - Compass";
            showCompass = Config.Bind(sectionName, nameof(showCompass), true, "Show a compass with nearby map and player markers.");
            compassUsePlayerDirection = Config.Bind(sectionName, nameof(compassUsePlayerDirection), false, "Use the character's direction instead of the camera direction.");
            compassShowCenter = Config.Bind(sectionName, nameof(compassShowCenter), true, "Show the center direction indicator.");
            compassShowMapMarkers = Config.Bind(sectionName, nameof(compassShowMapMarkers), true, "Show nearby map markers on the compass.");
            compassShowPlayers = Config.Bind(sectionName, nameof(compassShowPlayers), true, "Show nearby players sharing their position on the compass.");

            sectionName = "13 - Character Edit";
            enableCharacterEdit = Config.Bind(sectionName, nameof(enableCharacterEdit), true, "Allow editing an existing character from character selection.");
            enableRgbHair = Config.Bind(sectionName, nameof(enableRgbHair), true, "Use RGB and brightness sliders for hair and beard color.");

            if (isDebug.Value)
            {
                PrintOrphanedEntries();
            }

            Config.SaveOnConfigSet = saveOnConfigSet;
            Config.Save();

            this.Logger.LogInfo("BetterUI - Reforged loaded");
        }

        private DurabilityBarStyle IntToDurabilityBarStyle(bool wasColorPaletteOn, int selectedColorPalette)
        {
            if (!wasColorPaletteOn)
            {
                return DurabilityBarStyle.Disabled;
            }

            else
            {
                return selectedColorPalette == 0 ? DurabilityBarStyle.GreenYellowOrangeRed : DurabilityBarStyle.WhiteLightYellowLightCyanBlue;
            }
        }

        private ConfigEntry<T> BindMovedHudSetting<T>(string key, T defaultValue, string description)
        {
            TryGetOldConfigValue(new ConfigDefinition("1 - Player HUD (Requires Logout)", key), ref defaultValue);
            return Config.Bind("1 - Player HUD", key, defaultValue, description);
        }

        private ConfigEntry<bool> BindContainerContents(string sectionName)
        {
            ChestHasRoomStyle oldChestStyle = ChestHasRoomStyle.ItemsSlashMaxRoom;
            bool hadChestStyle = TryGetOldConfigValue(new ConfigDefinition(sectionName, "chestHasRoomHoverText"), ref oldChestStyle);
            int olderChestStyle = 2;
            if (TryGetOldConfigValue(new ConfigDefinition(sectionName, "chestHasRoomStyle"), ref olderChestStyle) && !hadChestStyle)
                oldChestStyle = IntToChestHasRoomStyle(olderChestStyle);
            return Config.Bind(sectionName, nameof(showContainerContents), oldChestStyle != ChestHasRoomStyle.Disabled, "Show container capacity and contents in hover text.");
        }

        private ChestHasRoomStyle IntToChestHasRoomStyle(int value)
        {
            if (value > 0 && value <= 3)
            {
                return (ChestHasRoomStyle)value;
            }
            else
            {
                return 0;
            }
        }

        private TimeLeftStyle IntToTimeLeftStyle(int value)
        {
            switch (value)
            {
                case 1:
                    return TimeLeftStyle.PercentageDone;

                case 2:
                    return TimeLeftStyle.MinutesSecondsLeft;

                default:
                    return TimeLeftStyle.Disabled;
            }
        }

        private EnemyLevelStyle IntToEnemyLevelStyle(int value)
        {
            switch (value)
            {
                case 1:
                    return EnemyLevelStyle.PrefixLevelNumber;

                case 2:
                    return EnemyLevelStyle.Both;

                default:
                    return EnemyLevelStyle.DefaultStars;
            }
        }

        private void CustomFoodBar_SettingChanged()
        {
            Patches.CustomBars.FoodBar.UpdateRotation();
        }

        private void CustomStaminaBar_SettingChanged()
        {
            Patches.CustomBars.StaminaBar.UpdateRotation();
        }

        private void CustomHealthBar_SettingChanged()
        {
            Patches.CustomBars.HealthBar.UpdateRotation();
        }

        private void CustomEitrBar_SettingChanged()
        {
            Patches.CustomBars.EitrBar.UpdateRotation();
        }

        private void CustomAdrenalineBar_SettingChanged()
        {
            Patches.CustomBars.AdrenalineBar.UpdateRotation();
        }

        public void Start()
        {
            harmony.PatchAll(assembly);
        }

        public void RemoveOldConfigValue<T>(ConfigDefinition configDefinition)
        {
            GetOldOrDefaultConfigValue(configDefinition, default(T));
        }

        /// <summary>
        /// Rebinds the old orphan config definition and then immediately removes it again, and returns its last value
        /// This properly deletes an old config value
        /// </summary>
        public T GetOldOrDefaultConfigValue<T>(ConfigDefinition configDefinition, T defaultValue)
        {
            T oldOrDefaultValue = Config.Bind(configDefinition, defaultValue).Value;
            Config.Remove(configDefinition);

            if (Config.SaveOnConfigSet)
            {
                Config.Save();
            }

            return oldOrDefaultValue;
        }

        public bool TryGetOldConfigValue<T>(ConfigDefinition configDefinition, ref T oldValue, bool removeIfFound = true)
        {
            if (!TomlTypeConverter.CanConvert(typeof(T)))
            {
                throw new ArgumentException($"Type {typeof(T)} is not supported by the config system. Supported types: {string.Join(", ", (from x in TomlTypeConverter.GetSupportedTypes() select x.Name).ToArray())}");
            }

            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                object iolock = typeof(ConfigFile).GetField("_ioLock", flags).GetValue(Config);
                Dictionary<ConfigDefinition, string> orphanedEntries =
                    (Dictionary<ConfigDefinition, string>)typeof(ConfigFile).GetProperty("OrphanedEntries", flags).GetValue(Config);

                lock (iolock)
                {
                    if (orphanedEntries.TryGetValue(configDefinition, out string oldValueString))
                    {
                        oldValue = (T)TomlTypeConverter.ConvertToValue(oldValueString, typeof(T));

                        if (removeIfFound)
                        {
                            orphanedEntries.Remove(configDefinition);
                        }

                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogWarning($"Error getting orphaned entry: {e}");
            }

            return false;
        }

        public void PrintOrphanedEntries()
        {
            try
            {
                object iolock = AccessTools.FieldRefAccess<ConfigFile, object>("_ioLock").Invoke(Config);
                Dictionary<ConfigDefinition, string> orphanedEntries = (Dictionary<ConfigDefinition, string>)AccessTools.PropertyGetter(typeof(ConfigFile), "OrphanedEntries").Invoke(Config, new object[0]);

                if (orphanedEntries.Count == 0)
                {
                    return;
                }

                lock (iolock)
                {
                    BetterUI.Main.log.LogInfo("printing orphaned config values");

                    foreach (KeyValuePair<ConfigDefinition, string> item in orphanedEntries)
                    {
                        BetterUI.Main.log.LogInfo($"{item.Key.Section},{item.Key.Key}: {item.Value}");
                    }
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogWarning($"Error logging orphaned entries: {e.StackTrace}");
            }
        }

        public enum InventoryBarIconSide
        {
            Left,
            Right
        }

        public enum CustomBarState
        {
            off = -1,
            on0Degrees = 0,
            on90Degrees = 90,
            on180Degrees = 180,
            on270Degrees = 270
        }

        public enum DurabilityBarStyle
        {
            Disabled = -1,
            GreenYellowOrangeRed = 0,
            WhiteLightYellowLightCyanBlue = 1
        }

        public enum TimeLeftStyle
        {
            Disabled = 0,
            PercentageDone = 1,
            MinutesSecondsLeft = 2
        }

        public enum ChestHasRoomStyle
        {
            Disabled = 0,
            Percentage = 1,
            ItemsSlashMaxRoom = 2,
            AmountOfFreeSlots = 3
        }

        public enum EnemyLevelStyle
        {
            DefaultStars = 0,
            PrefixLevelNumber = 1,
            Both = 2
        }
    }
}
