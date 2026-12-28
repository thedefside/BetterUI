using BepInEx.Configuration;
using BetterUI.Patches;
using HarmonyLib;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUI.GameClasses
{
    [HarmonyPatch]
    public static class BetterHud
    {
        private static Player _player = null;
        private static Vector3 lastMousePos = Vector3.zero;
        private static float lastScrollPos = 0f;

        private static string currentlyDragging = "";
        private static bool isEditing = false;
        private static int activeLayer = 0;

        private static bool enablePlayerHudEditing;
        private static bool hudLayoutLoaded;
        private static Vector3 originalCrosshairScale;
        private static float appliedCrosshairScale;
        private static bool bowInheritsCrosshairScale;
        private static Sprite? originalCrosshairSprite;
        private static Sprite? sharpCrosshairSprite;
        private static Texture2D? sharpCrosshairTexture;
        private static bool crosshairSpriteAttempted;
        private static float nextHintTemplateUpdate;
        private static TMP_Text? dayTimeText;
        private static TMP_Text? dayTimeClock;
        private static RectTransform? dayTimePanel;
        private static (int Day, int Minute, bool Use24Hour, int Language)? clockValue;
        private static (Matrix4x4 Map, Matrix4x4 Parent, Rect MapRect, Rect ParentRect, bool Below)? clockLayout;
        private static readonly Vector3[] minimapCorners = new Vector3[4];
        private static RectTransform? compassRoot;
        private static GameObject? compassCenter;
        private static readonly List<TMP_Text> compassHeadings = new List<TMP_Text>();
        private static readonly List<RectTransform> compassTicks = new List<RectTransform>();
        private static readonly Dictionary<Minimap.PinData, Image> compassMarkers = new Dictionary<Minimap.PinData, Image>();
        private static readonly List<Minimap.PinData> nearbyCompassPins = new List<Minimap.PinData>();
        private static readonly HashSet<Minimap.PinData> nearbyCompassPinSet = new HashSet<Minimap.PinData>();
        private static readonly List<Minimap.PinData> removedCompassMarkers = new List<Minimap.PinData>();
        private static Minimap? compassMinimap;
        private static float nextCompassScan;
        private static float lastCompassDirection = float.NaN;
        private static int lastCompassPinCount;
        private static bool lastCompassMapMarkers;
        private static bool lastCompassPlayers;
        private static bool lastCompassSharedPins;

        public static void InvalidateCharacterXP()
        {
            _player = null;
            XP.Invalidate();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "Awake")]
        private static void Awake(ref Hud __instance)
        {
            enablePlayerHudEditing = Main.enablePlayerHudEditing.Value;
            hudLayoutLoaded = false;
            isEditing = false;
            currentlyDragging = "";
            _player = null;
            originalCrosshairScale = __instance.m_crosshair.transform.localScale;
            bowInheritsCrosshairScale = __instance.m_crosshairBow.transform.IsChildOf(__instance.m_crosshair.transform);
            originalCrosshairSprite = __instance.m_crosshair.sprite;
            crosshairSpriteAttempted = false;
            appliedCrosshairScale = 0f;
            UpdateCrosshairScale(__instance);

            // Load custom elements, before getting positions
            if (Main.showCharacterXP.Value && Main.showCharacterXpBar.Value)
            {
                XPBar.Create(__instance);
            }

            CustomBars.BeginHud(__instance);
            CustomBars.Sync(__instance, false, false, activeLayer);
            FollowerHud.BeginHud(__instance);

            if (enablePlayerHudEditing)
            {
                // Try to support QuickSlots
                Compatibility.QuickSlotsHotkeyBar.Unanchor(__instance);

                CustomHud.Load(__instance);
                CustomHud.PositionTemplates();
                hudLayoutLoaded = true;
            }

        }

        private static void UpdateCrosshairScale(Hud hud)
        {
            float scale = Mathf.Max(Main.crosshairScale.Value, 0.1f);
            if (scale != appliedCrosshairScale)
            {
                hud.m_crosshair.transform.localScale = originalCrosshairScale * scale;
                UpdateCrosshairSprite(hud.m_crosshair, scale);
                appliedCrosshairScale = scale;
            }
        }

        private static void UpdateCrosshairSprite(Image image, float scale)
        {
            if (scale <= 1f)
            {
                if (sharpCrosshairSprite != null && image.sprite == sharpCrosshairSprite)
                    image.sprite = originalCrosshairSprite;
                return;
            }

            if (!crosshairSpriteAttempted)
            {
                crosshairSpriteAttempted = true;
                if (originalCrosshairSprite == null || originalCrosshairSprite.name != "crosshair"
                    || originalCrosshairSprite.rect.width != 30f || originalCrosshairSprite.rect.height != 30f)
                {
                    Main.log.LogWarning("Cannot sharpen the crosshair: the original sprite is not the expected vanilla crosshair.");
                    return;
                }

                const int size = 120;
                sharpCrosshairTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                sharpCrosshairTexture.filterMode = FilterMode.Bilinear;
                sharpCrosshairTexture.wrapMode = TextureWrapMode.Clamp;
                sharpCrosshairTexture.SetPixels32(CreateCrosshairPixels());
                sharpCrosshairTexture.Apply(false, true);
                Vector2 pivot = originalCrosshairSprite.pivot / originalCrosshairSprite.rect.size;
                sharpCrosshairSprite = Sprite.Create(sharpCrosshairTexture, new Rect(0f, 0f, size, size),
                    pivot, originalCrosshairSprite.pixelsPerUnit * 4f);
            }

            if (sharpCrosshairSprite != null && image.sprite == originalCrosshairSprite)
                image.sprite = sharpCrosshairSprite;
        }

        private static Color32[] CreateCrosshairPixels()
        {
            const int size = 120;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool centerX = x >= 56 && x < 64;
                    bool centerY = y >= 56 && y < 64;
                    bool armX = (x >= 24 && x < 48) || (x >= 72 && x < 96);
                    bool armY = (y >= 24 && y < 48) || (y >= 72 && y < 96);
                    pixels[y * size + x] = new Color32(255, 255, 255,
                        (byte)((centerX && armY) || (centerY && armX) ? 255 : 0));
                }
            }
            return pixels;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "OnDestroy")]
        private static void OnDestroy(Hud __instance)
        {
            FollowerHud.EndHud(__instance);
            if (sharpCrosshairSprite != null) Object.Destroy(sharpCrosshairSprite);
            if (sharpCrosshairTexture != null) Object.Destroy(sharpCrosshairTexture);
            sharpCrosshairSprite = null;
            sharpCrosshairTexture = null;
            originalCrosshairSprite = null;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
        private static void UpdateCrosshair(Hud __instance, float bowDrawPercentage)
        {
            if (bowDrawPercentage > 0f && !bowInheritsCrosshairScale)
            {
                __instance.m_crosshairBow.transform.localScale *= Mathf.Max(Main.crosshairScale.Value, 0.1f);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "Update")]
        private static void Update(Hud __instance)
        {
            Player localPlayer = Player.m_localPlayer;
            UpdateCrosshairScale(__instance);
            if (enablePlayerHudEditing != Main.enablePlayerHudEditing.Value)
            {
                if (!Main.enablePlayerHudEditing.Value && isEditing)
                {
                    CustomHud.ShowTemplates(false, activeLayer);
                    isEditing = false;
                    currentlyDragging = "";
                }
                enablePlayerHudEditing = Main.enablePlayerHudEditing.Value;
                if (enablePlayerHudEditing && !hudLayoutLoaded)
                {
                    Compatibility.QuickSlotsHotkeyBar.Unanchor(__instance);
                    CustomHud.Load(__instance);
                    CustomHud.PositionTemplates();
                    hudLayoutLoaded = true;
                }
                else if (enablePlayerHudEditing)
                {
                    CustomBars.RefreshTemplates(isEditing, activeLayer);
                }
            }
            CustomBars.Sync(__instance, enablePlayerHudEditing, isEditing, activeLayer);
            FollowerHud.Update(__instance, localPlayer, enablePlayerHudEditing && hudLayoutLoaded, isEditing, activeLayer);
            UpdateDayTime(__instance, localPlayer);
            UpdateCompass(__instance, localPlayer);
            if (localPlayer != null)
            {
                CustomBars.InventoryCapacityBar.PositionDefault(__instance, enablePlayerHudEditing);
                CustomBars.InventoryCapacityBar.Update(localPlayer);
            }

            if (!Main.showCharacterXP.Value || localPlayer == null)
            {
                _player = null;
            }
            else if (_player != localPlayer)
            {
                _player = localPlayer;
                XP.Awake(localPlayer);
                XPBar.UpdateLevelProgressPercentage();
            }

            XPBar.SetVisible(__instance, Main.showCharacterXP.Value && Main.showCharacterXpBar.Value);

            if (!enablePlayerHudEditing || localPlayer == null)
            {
                return;
            }

            if (Input.GetKeyDown(Main.togglePlayerHudEditModeKey.Value))
            {
                isEditing = !isEditing;
                CustomHud.ShowTemplates(isEditing, activeLayer);
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"HUD editing is turned {(isEditing ? "ON" : $"OFF")}");
            }

            if (!isEditing)
            {
                return;
            }
            else if (Input.GetKeyDown(KeyCode.Mouse1))
            {
                activeLayer = activeLayer == CustomHud.roots.Count ? 0 : activeLayer + 1;
                Helpers.DebugLine($"Layer changed to: {(Groups)activeLayer}");
                CustomHud.ShowTemplates(isEditing, activeLayer);
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"Now editing: {(Groups)activeLayer}");
            }

            if (Time.unscaledTime >= nextHintTemplateUpdate)
            {
                CustomHud.RefreshHintTemplates();
                nextHintTemplateUpdate = Time.unscaledTime + 0.25f;
            }
            float gameScale = GuiScaler.m_largeGuiScale;

            Vector3 mousePos = Input.mousePosition; // Select element / move element
            float scrollPos = Input.GetAxis("Mouse ScrollWheel"); // Change scale

            if (lastMousePos == Vector3.zero) lastMousePos = mousePos;
            if (lastScrollPos == 0f) lastScrollPos = scrollPos;

            // Could we have this list as global? And only update it every render, no need to re-create?
            List<KeyValuePair<string, RectTransform>> rectList = new List<KeyValuePair<string, RectTransform>>();

            // Check every element, if found add to rectList that is then later scanned if mouse is on them.
            // Could we use groups, and then toggle between groups. Ex. activeGroup param.
            foreach (HudElement e in CustomHud.elements)
            {
                try
                {
                    // Get elements only from active layer.
                    RectTransform rt = CustomHud.LocateTemplateRect(e.Name);
                    // 'rt' will get every template from different layers
                    // Add only rects from active layer
                    if (rt && rt.gameObject.activeInHierarchy && e.Group == (Groups)activeLayer)
                    {
                        rectList.Add(new KeyValuePair<string, RectTransform>(e.Name, rt));
                    }
                }
                catch
                {
                    Helpers.DebugLine($"Issues while locating UI templates. Your uiData might be corrupted.\nIssue on: {e.Name} ({e.DisplayName})");
                }
            }

            Vector3 mousePositionChange = (mousePos - lastMousePos) / gameScale;
            if (currentlyDragging != string.Empty &&
                !rectList.Exists(item => item.Key == currentlyDragging))
                currentlyDragging = string.Empty;

            if (Helpers.CheckHeldKey(Main.modKeyPrimary.Value) && rectList.Count > 0)
            {
                if (currentlyDragging != string.Empty)
                {
                    if (Helpers.CheckHeldKey(Main.modKeySecondary.Value))
                    {
                        Vector2 scaledMousePositionChange = mousePositionChange / (new Vector2(Screen.currentResolution.width, Screen.currentResolution.height) / 10);

                        CustomHud.UpdateScaleAndDimensions(currentlyDragging, scaledMousePositionChange, scrollPos);
                    }
                    else
                    {
                        CustomHud.UpdatePosition(currentlyDragging, mousePositionChange);
                        ConfigEntry<Main.CustomBarState> entry = null;

                        switch (currentlyDragging)
                        {
                            case CustomBars.FoodBar.objectName:
                                entry = Main.customFoodBar;
                                break;

                            case CustomBars.HealthBar.objectName:
                                entry = Main.customHealthBar;
                                break;

                            case CustomBars.StaminaBar.objectName:
                                entry = Main.customStaminaBar;
                                break;

                            case CustomBars.EitrBar.objectName:
                                entry = Main.customEitrBar;
                                break;

                            case CustomBars.AdrenalineBar.objectName:
                                entry = Main.customAdrenalineBar;
                                break;

                            default:
                                break;
                        }

                        // TODO you could also add rotation support to the buff bar and the hotbar here
                        if (entry != null)
                        {
                            if (scrollPos > 0)
                            {
                                entry.Value = CustomBars.BarHelper.IncrementRotation(entry.Value);
                            }
                            else if (scrollPos < 0)
                            {
                                entry.Value = CustomBars.BarHelper.DecrementRotation(entry.Value);
                            }
                        }
                    }
                }
                else
                {
                    foreach (KeyValuePair<string, RectTransform> item in rectList)
                    {
                        if (RectTransformUtility.RectangleContainsScreenPoint(item.Value, mousePos))
                        {
                            currentlyDragging = item.Key;
                            break;
                        }
                    }
                }
            }
            else
            {
                currentlyDragging = string.Empty;
            }

            lastMousePos = mousePos;
            lastScrollPos = scrollPos;
        }

        private static void UpdateDayTime(Hud hud, Player player)
        {
            if (!Main.showWorldDayTime.Value || player == null || EnvMan.instance == null || Localization.instance == null ||
                Minimap.instance == null || Minimap.instance.m_smallRoot == null || Minimap.instance.m_mapImageSmall == null ||
                !Minimap.instance.m_mapImageSmall.gameObject.activeInHierarchy)
            {
                if (dayTimePanel != null) dayTimePanel.gameObject.SetActive(false);
                return;
            }

            if (dayTimeText == null)
            {
                if (hud.m_rootObject == null || !(hud.m_rootObject.transform is RectTransform root) ||
                    hud.m_pieceDescription == null)
                    return;
                var panel = new GameObject("BetterUI Day and Time Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                panel.layer = hud.m_rootObject.layer;
                dayTimePanel = panel.GetComponent<RectTransform>();
                dayTimePanel.SetParent(root, false);
                Image background = panel.GetComponent<Image>();
                foreach (Sprite sprite in Resources.FindObjectsOfTypeAll<Sprite>())
                {
                    if (sprite.name != "InputFieldBackground") continue;
                    background.sprite = sprite;
                    background.type = Image.Type.Sliced;
                    break;
                }
                if (background.sprite == null)
                    Main.log.LogWarning("Cannot find the native day and time background sprite.");
                background.color = new Color(0f, 0f, 0f, 100f / 255f);
                background.raycastTarget = false;
                dayTimeText = Object.Instantiate(hud.m_pieceDescription, dayTimePanel);
                dayTimeText.name = "BetterUI Day and Time";
                dayTimeText.rectTransform.anchorMin = Vector2.zero;
                dayTimeText.rectTransform.anchorMax = Vector2.one;
                dayTimeText.rectTransform.offsetMin = new Vector2(10f, 0f);
                dayTimeText.rectTransform.offsetMax = new Vector2(-10f, 0f);
                dayTimeText.rectTransform.localScale = Vector3.one;
                dayTimeText.alignment = TextAlignmentOptions.MidlineLeft;
                dayTimeText.enableAutoSizing = false;
                dayTimeText.fontSize = 16f;
                dayTimeText.color = new Color(1f, 1f, 1f, 0.791f);
                dayTimeText.raycastTarget = false;
                dayTimeClock = Object.Instantiate(dayTimeText, dayTimePanel);
                dayTimeClock.name = "BetterUI Time";
                dayTimeClock.alignment = TextAlignmentOptions.MidlineRight;
                dayTimeText.gameObject.SetActive(true);
                dayTimeClock.gameObject.SetActive(true);
                clockValue = null;
                clockLayout = null;
            }

            if (dayTimePanel == null || !(Minimap.instance.m_smallRoot.transform is RectTransform minimapRect)) return;
            RectTransform rect = dayTimePanel;
            var parent = (RectTransform)rect.parent;
            bool below = Main.dayTimeBelowMinimap.Value;
            var layout = (minimapRect.localToWorldMatrix, parent.worldToLocalMatrix, minimapRect.rect, parent.rect, below);
            if (clockLayout == null || !clockLayout.Value.Equals(layout))
            {
                clockLayout = layout;
                minimapRect.GetWorldCorners(minimapCorners);
                Vector3 bottomLeft = parent.InverseTransformPoint(minimapCorners[0]);
                Vector3 topRight = parent.InverseTransformPoint(minimapCorners[2]);
                float scaleY = Mathf.Abs(parent.InverseTransformVector(minimapRect.TransformVector(Vector3.up)).y);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, below ? 1f : 0f);
                rect.sizeDelta = new Vector2(topRight.x - bottomLeft.x, 30f * scaleY);
                rect.anchoredPosition = new Vector2((bottomLeft.x + topRight.x) * 0.5f - parent.rect.center.x,
                    (below ? bottomLeft.y : topRight.y) - parent.rect.center.y);
                dayTimeText.fontSize = 16f * scaleY;
                if (dayTimeClock != null) dayTimeClock.fontSize = 16f * scaleY;
            }

            int day = EnvMan.instance.GetCurrentDay();
            int minute = Mathf.FloorToInt(Mathf.Repeat(EnvMan.instance.m_smoothDayFraction, 1f) * 1440f);
            bool use24Hour = Main.dayTime24Hour.Value;
            int language = LocalizationRevision.Value;
            var value = (day, minute, use24Hour, language);
            if (clockValue == null || !clockValue.Value.Equals(value))
            {
                if (clockValue == null || clockValue.Value.Day != day || clockValue.Value.Language != language)
                    dayTimeText.text = Localization.instance.Localize("$msg_newday", day.ToString());
                if (dayTimeClock != null && (clockValue == null || clockValue.Value.Minute != minute || clockValue.Value.Use24Hour != use24Hour))
                    dayTimeClock.text = FormatWorldTime(minute, use24Hour);
                clockValue = value;
            }
            if (!rect.gameObject.activeSelf)
                rect.gameObject.SetActive(true);
        }

        private static string FormatWorldTime(int minutes, bool use24Hour)
        {
            int hour = minutes / 60;
            return use24Hour
                ? $"{hour:00}:{minutes % 60:00}"
                : $"{(hour % 12 == 0 ? 12 : hour % 12):00}:{minutes % 60:00} {(hour < 12 ? "AM" : "PM")}";
        }

        private static void UpdateCompass(Hud hud, Player player)
        {
            Minimap map = Minimap.instance;
            if (!Main.showCompass.Value || player == null || GameCamera.instance == null || map == null)
            {
                if (compassRoot != null && compassRoot.gameObject.activeSelf)
                    compassRoot.gameObject.SetActive(false);
                nextCompassScan = 0f;
                return;
            }

            if (compassRoot == null)
            {
                if (hud.m_rootObject == null || hud.m_pieceDescription == null) return;
                compassHeadings.Clear();
                compassTicks.Clear();
                compassMarkers.Clear();
                compassMinimap = null;
                lastCompassDirection = float.NaN;
                var compass = new GameObject("BetterUI Compass", typeof(RectTransform), typeof(RectMask2D));
                compassRoot = compass.GetComponent<RectTransform>();
                compassRoot.SetParent(hud.m_rootObject.transform, false);
                compassRoot.anchorMin = compassRoot.anchorMax = new Vector2(0.5f, 1f);
                compassRoot.pivot = new Vector2(0.5f, 1f);
                compassRoot.sizeDelta = new Vector2(600f, 80f);
                compassRoot.anchoredPosition = new Vector2(0f, -12f);
                string[] headings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
                foreach (string heading in headings)
                {
                    TMP_Text text = Object.Instantiate(hud.m_pieceDescription, compassRoot);
                    text.text = heading;
                    text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    text.rectTransform.sizeDelta = new Vector2(60f, 25f);
                    text.rectTransform.localScale = Vector3.one;
                    text.enableAutoSizing = false;
                    text.fontSize = 18f;
                    text.alignment = TextAlignmentOptions.Center;
                    text.raycastTarget = false;
                    compassHeadings.Add(text);
                }
                for (int i = 0; i < 16; i++)
                {
                    var tick = new GameObject("BetterUI Compass Tick", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var tickRect = tick.GetComponent<RectTransform>();
                    tickRect.SetParent(compassRoot, false);
                    tickRect.anchorMin = tickRect.anchorMax = new Vector2(0.5f, 0.5f);
                    tickRect.sizeDelta = new Vector2(2f, i % 2 == 0 ? 10f : 5f);
                    var tickImage = tick.GetComponent<Image>();
                    tickImage.color = new Color(1f, 1f, 1f, 0.85f);
                    tickImage.raycastTarget = false;
                    compassTicks.Add(tickRect);
                }
                compassCenter = new GameObject("BetterUI Compass Center", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var centerRect = compassCenter.GetComponent<RectTransform>();
                centerRect.SetParent(compassRoot, false);
                centerRect.anchorMin = centerRect.anchorMax = new Vector2(0.5f, 0.5f);
                centerRect.sizeDelta = new Vector2(2f, 50f);
                centerRect.anchoredPosition = new Vector2(0f, 15f);
                var centerImage = compassCenter.GetComponent<Image>();
                centerImage.color = new Color(1f, 1f, 0f, 0.6f);
                centerImage.raycastTarget = false;
            }

            if (!compassRoot.gameObject.activeSelf)
                compassRoot.gameObject.SetActive(true);
            if (compassCenter != null && compassCenter.activeSelf != Main.compassShowCenter.Value)
                compassCenter.SetActive(Main.compassShowCenter.Value);
            float direction = Main.compassUsePlayerDirection.Value
                ? player.transform.eulerAngles.y
                : GameCamera.instance.transform.eulerAngles.y;
            if (direction != lastCompassDirection)
            {
                UpdateCompassScale(direction);
                lastCompassDirection = direction;
            }

            Vector3 playerPosition = player.transform.position;
            bool showMapMarkers = Main.compassShowMapMarkers.Value;
            bool showPlayers = Main.compassShowPlayers.Value;
            bool showSharedPins = map.m_sharedMapDataFade > 0f;
            float now = Time.unscaledTime;
            if (compassMinimap != map || now >= nextCompassScan || lastCompassPinCount != map.m_pins.Count ||
                showMapMarkers != lastCompassMapMarkers || showPlayers != lastCompassPlayers ||
                showSharedPins != lastCompassSharedPins)
            {
                RefreshCompassPins(map, playerPosition, showMapMarkers, showPlayers, showSharedPins);
                compassMinimap = map;
                nextCompassScan = now + 0.2f;
                lastCompassPinCount = map.m_pins.Count;
                lastCompassMapMarkers = showMapMarkers;
                lastCompassPlayers = showPlayers;
                lastCompassSharedPins = showSharedPins;
            }

            foreach (Minimap.PinData pin in nearbyCompassPins)
                UpdateCompassMarker(pin, playerPosition, direction);
        }

        private static void UpdateCompassScale(float direction)
        {
            for (int i = 0; i < compassHeadings.Count; i++)
            {
                float difference = Mathf.DeltaAngle(direction, i * 45f);
                compassHeadings[i].gameObject.SetActive(Mathf.Abs(difference) <= 60f);
                compassHeadings[i].rectTransform.anchoredPosition = new Vector2(difference * 5f, 15f);
            }
            for (int i = 0; i < compassTicks.Count; i++)
            {
                float difference = Mathf.DeltaAngle(direction, i * 22.5f);
                compassTicks[i].gameObject.SetActive(Mathf.Abs(difference) <= 60f);
                compassTicks[i].anchoredPosition = new Vector2(difference * 5f, i % 2 == 0 ? 35f : 37.5f);
            }
        }

        private static void RefreshCompassPins(Minimap map, Vector3 playerPosition, bool showMapMarkers, bool showPlayers, bool showSharedPins)
        {
            nearbyCompassPins.Clear();
            nearbyCompassPinSet.Clear();
            if (showMapMarkers || showPlayers)
            {
                foreach (Minimap.PinData pin in map.m_pins)
                {
                    Vector3 delta = pin.m_pos - playerPosition;
                    // Keep a margin beyond the display range while moving between scans.
                    if (delta.x * delta.x + delta.z * delta.z > 120f * 120f)
                        continue;
                    if (pin.m_icon == null || pin.m_shouldDelete || (pin.m_ownerID != 0 && !showSharedPins))
                        continue;
                    if (pin.m_type == Minimap.PinType.Player ? !showPlayers : !showMapMarkers)
                        continue;
                    if (pin.m_name == "Silver" || pin.m_name == "Obsidian" || pin.m_name == "Copper" || pin.m_name == "Tin")
                        continue;
                    if (nearbyCompassPinSet.Add(pin))
                        nearbyCompassPins.Add(pin);
                }
            }

            removedCompassMarkers.Clear();
            foreach (var marker in compassMarkers)
            {
                if (!nearbyCompassPinSet.Contains(marker.Key))
                    removedCompassMarkers.Add(marker.Key);
            }
            foreach (Minimap.PinData pin in removedCompassMarkers)
            {
                if (compassMarkers[pin] != null) Object.Destroy(compassMarkers[pin].gameObject);
                compassMarkers.Remove(pin);
            }
        }

        private static void UpdateCompassMarker(Minimap.PinData pin, Vector3 playerPosition, float direction)
        {
            Vector3 delta = pin.m_pos - playerPosition;
            float squareDistance = delta.x * delta.x + delta.z * delta.z;
            float difference = squareDistance < 0.05f * 0.05f ? 0f :
                Mathf.DeltaAngle(direction, Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
            compassMarkers.TryGetValue(pin, out Image marker);
            if (squareDistance > 100f * 100f || Mathf.Abs(difference) > 60f || pin.m_shouldDelete || pin.m_icon == null)
            {
                if (marker != null && marker.gameObject.activeSelf)
                    marker.gameObject.SetActive(false);
                return;
            }
            if (marker == null)
            {
                var markerObject = new GameObject("BetterUI Compass Marker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                marker = markerObject.GetComponent<Image>();
                marker.transform.SetParent(compassRoot, false);
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                marker.preserveAspect = true;
                marker.raycastTarget = false;
                compassMarkers[pin] = marker;
            }
            marker.sprite = pin.m_icon;
            RectTransform markerRect = marker.rectTransform;
            markerRect.sizeDelta = Vector2.one * (pin.m_doubleSize ? 40f : 32f);
            markerRect.anchoredPosition = new Vector2(difference * 5f, -20f);
            markerRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.65f, Mathf.Sqrt(squareDistance) / 100f);
            if (!marker.gameObject.activeSelf)
                marker.gameObject.SetActive(true);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "UpdateHealth")]
        private static void UpdateHealth(Player player)
        {
            // the class will decide if it should do something, ignore config values here
            CustomBars.HealthBar.Update(player.GetMaxHealth(), player.GetHealth());
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "UpdateStamina")]
        private static void UpdateStamina(Player player)
        {
            // the class will decide if it should do something, ignore config values here
            CustomBars.StaminaBar.Update(player.GetMaxStamina(), player.GetStamina());
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "UpdateEitr")]
        private static void UpdateEitr(Player player)
        {
            // the class will decide if it should do something, ignore config values here
            CustomBars.EitrBar.Update(player.GetMaxEitr(), player.GetEitr());
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "UpdateAdrenaline")]
        private static void UpdateAdrenaline(Player player)
        {
            // the class will decide if it should do something, ignore config values here
            CustomBars.AdrenalineBar.Update(player.GetMaxAdrenaline(), player.GetAdrenaline());
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "UpdateFood")]
        private static void UpdateFood(Player player)
        {
            // the class will decide if it should do something, ignore config values here
            CustomBars.FoodBar.Update(player);
        }
    }
}
