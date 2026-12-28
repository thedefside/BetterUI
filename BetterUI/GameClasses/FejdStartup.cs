using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUI.GameClasses
{
    [HarmonyPatch]
    public static class BetterFejdStartup
    {
        private static Button? editButton;
        private static TMP_Text? editHintText;
        private static float nextEditButtonLayout;
        private static PlayerProfile? editingProfile;
        private static PlayerCustomizaton? editingCustomization;
        private static Vector3 initialSkin;
        private static Vector3 initialHairColor;
        private static float initialSkinSlider;
        private static float initialToneSlider;
        private static float initialLevelSlider;
        private static Player? trackingPlayer;
        private static ZPackage? trackingPackage;
        private static int appearanceStringsEnd;
        private static int appearanceEnd;
        private static int appearanceStart;
        private static byte[]? originalPlayerData;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Player), nameof(Player.Load))]
        private static void TrackLoadPackage(Player __instance, ZPackage pkg)
        {
            if (__instance == trackingPlayer) trackingPackage = pkg;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.SetBeard))]
        private static void TrackAppearanceStrings(Humanoid __instance)
        {
            if (__instance == trackingPlayer && trackingPackage != null)
                appearanceStringsEnd = trackingPackage.GetPos();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Player), nameof(Player.SetPlayerModel))]
        private static void TrackAppearanceEnd(Player __instance)
        {
            if (__instance == trackingPlayer && trackingPackage != null && appearanceStringsEnd >= 0)
                appearanceEnd = trackingPackage.GetPos();
        }

        private static byte[] SerializeAppearance(string beard, string hair, Vector3 skin, Vector3 hairColor, int model)
        {
            var package = new ZPackage();
            package.Write(beard);
            package.Write(hair);
            package.Write(skin);
            package.Write(hairColor);
            package.Write(model);
            return package.GetArray();
        }

        private static bool LoadEditableAppearance(PlayerProfile profile, Player player)
        {
            appearanceStringsEnd = appearanceEnd = -1;
            trackingPlayer = player;
            try
            {
                profile.LoadPlayerData(player);
            }
            finally
            {
                trackingPlayer = null;
                trackingPackage = null;
            }

            byte[] data = profile.m_playerData;
            byte[] appearance = SerializeAppearance(player.GetBeard(), player.GetHair(), player.m_skinColor,
                player.GetHairColor(), player.GetPlayerModel());
            appearanceStart = appearanceEnd - appearance.Length;
            if (appearanceStringsEnd < 0 || appearanceEnd - appearanceStringsEnd != 28 ||
                appearanceStart < 0 || appearanceEnd > data.Length)
                return false;
            for (int i = 0; i < appearance.Length; i++)
                if (data[appearanceStart + i] != appearance[i]) return false;
            originalPlayerData = (byte[])data.Clone();
            return true;
        }

        private static byte[] ReplaceAppearance(byte[] data, int start, int end, byte[] replacement)
        {
            var result = new byte[data.Length - (end - start) + replacement.Length];
            Buffer.BlockCopy(data, 0, result, 0, start);
            Buffer.BlockCopy(replacement, 0, result, start, replacement.Length);
            Buffer.BlockCopy(data, end, result, start + replacement.Length, data.Length - end);
            return result;
        }

        private static void ShowEditError(string message)
        {
            UnifiedPopup.Push(new WarningPopup("Character edit", message, UnifiedPopup.Pop));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FejdStartup), "Awake")]
        private static void CreateEditButton(FejdStartup __instance)
        {
            if (__instance.m_csNewButton == null)
            {
                Main.log.LogWarning("Cannot create character edit button: character selection button was not found.");
                return;
            }

            editButton = UnityEngine.Object.Instantiate(__instance.m_csNewButton, __instance.m_csNewButton.transform.parent);
            editButton.name = "BetterUI Edit Character";
            TMP_Text? label = editButton.transform.Find("Text")?.GetComponent<TMP_Text>();
            if (label != null) label.text = "Edit";
            editButton.onClick = new Button.ButtonClickedEvent();
            editButton.onClick.AddListener(() => StartEditing(__instance));
            UIGamePad hint = editButton.GetComponent<UIGamePad>();
            if (hint != null)
            {
                hint.m_zinputKey = "JoyLTrigger";
                hint.m_keyCode = KeyCode.None;
            }
            editHintText = hint?.m_hint?.GetComponentInChildren<TMP_Text>(true);
            if (editHintText == null)
                Main.log.LogWarning("Cannot locate the character edit controller hint.");
            else
                editHintText.richText = true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FejdStartup), "Update")]
        private static void PositionEditButton(FejdStartup __instance)
        {
            if (editButton == null || !editButton.gameObject.activeInHierarchy ||
                __instance.m_csNewButton == null || __instance.m_csRightButton == null)
            {
                nextEditButtonLayout = 0f;
                return;
            }

            float now = Time.unscaledTime;
            if (now < nextEditButtonLayout) return;
            nextEditButtonLayout = now + 0.05f;

            if (editHintText != null && ZInput.instance != null && ZInput.IsGamepadActive())
            {
                string glyph = ZInput.instance.GetBoundKeyString("JoyLTrigger");
                if (editHintText.text != glyph) editHintText.text = glyph;
            }

            var editRect = (RectTransform)editButton.transform;
            var newRect = (RectTransform)__instance.m_csNewButton.transform;
            var arrowRect = (RectTransform)__instance.m_csRightButton.transform;
            Vector3 current = editRect.TransformPoint(editRect.rect.center);
            Vector3 newCenter = newRect.TransformPoint(newRect.rect.center);
            Vector3 arrowCenter = arrowRect.TransformPoint(arrowRect.rect.center);
            Vector3 offset = new Vector3(newCenter.x - current.x, arrowCenter.y - current.y, 0f);
            if (offset != Vector3.zero)
                editRect.position += offset;
        }

        private static void StartEditing(FejdStartup menu)
        {
            if (!Main.enableCharacterEdit.Value || menu.m_profiles == null ||
                menu.m_profileIndex < 0 || menu.m_profileIndex >= menu.m_profiles.Count)
                return;

            PlayerProfile profile = menu.m_profiles[menu.m_profileIndex];
            Player player = menu.GetPreviewPlayer();
            if (profile == null || profile.m_playerData == null || player == null)
            {
                Main.log.LogWarning("Cannot edit character: the selected profile has no loaded player data.");
                ShowEditError("This character cannot be edited because its player data is unavailable.");
                return;
            }

            menu.SetupCharacterPreview(null);
            player = menu.GetPreviewPlayer();
            if (player == null)
            {
                Main.log.LogError("Cannot create character preview for editing.");
                ShowEditError("Could not create the character preview. Check the log for details.");
                return;
            }
            try
            {
                if (!LoadEditableAppearance(profile, player))
                {
                    Main.log.LogError("Cannot edit character: the saved appearance fields could not be verified.");
                    menu.SetupCharacterPreview(profile);
                    ShowEditError("This character's saved appearance could not be verified. No changes were made.");
                    return;
                }
            }
            catch (Exception ex)
            {
                Main.log.LogError($"Cannot load character for editing: {ex}");
                menu.SetupCharacterPreview(profile);
                ShowEditError("Could not load this character for editing. No changes were made.");
                return;
            }
            int model = player.GetPlayerModel();
            Vector3 skin = player.m_skinColor;
            Vector3 hairColor = player.GetHairColor();
            string hair = player.GetHair();
            string beard = player.GetBeard();
            editingProfile = profile;
            menu.m_newCharacterPanel.SetActive(true);
            menu.m_selectCharacterPanel.SetActive(false);
            menu.m_csNewCharacterName.text = profile.GetName();
            menu.m_newCharacterError.SetActive(false);
            editingCustomization = menu.m_newCharacterPanel.GetComponentsInChildren<PlayerCustomizaton>(true)
                .FirstOrDefault(customization => customization.m_hairTone != null && customization.m_hairLevel != null);
            if (editingCustomization != null)
            {
                if (editingCustomization.m_maleToggle != null)
                    editingCustomization.m_maleToggle.SetIsOnWithoutNotify(model == 0);
                if (editingCustomization.m_femaleToggle != null)
                    editingCustomization.m_femaleToggle.SetIsOnWithoutNotify(model == 1);
                if (editingCustomization.m_skinHue != null)
                {
                    Vector3 a = Utils.ColorToVec3(editingCustomization.m_skinColor0);
                    Vector3 delta = Utils.ColorToVec3(editingCustomization.m_skinColor1) - a;
                    float value = delta.sqrMagnitude > 0f ? Vector3.Dot(skin - a, delta) / delta.sqrMagnitude : 0f;
                    editingCustomization.m_skinHue.SetValueWithoutNotify(Mathf.Clamp01(value));
                    initialSkinSlider = editingCustomization.m_skinHue.value;
                }
                SetVanillaHairSliders(editingCustomization, hairColor);
                initialToneSlider = editingCustomization.m_hairTone.value;
                initialLevelSlider = editingCustomization.m_hairLevel.value;
            }
            initialSkin = skin;
            initialHairColor = hairColor;
            player.SetPlayerModel(model);
            player.SetSkinColor(skin);
            player.SetHairColor(hairColor);
            player.SetHair(hair);
            player.SetBeard(beard);
        }

        private static void SetVanillaHairSliders(PlayerCustomizaton customization, Vector3 color)
        {
            Vector3 first = Utils.ColorToVec3(customization.m_hairColor0);
            Vector3 second = Utils.ColorToVec3(customization.m_hairColor1);
            float bestError = float.MaxValue;
            float bestTone = 0f;
            float bestLevel = 0f;
            for (int i = 0; i <= 50; i++)
            {
                float tone = i / 50f;
                Vector3 baseColor = Vector3.Lerp(first, second, tone);
                float brightness = baseColor.sqrMagnitude > 0f ? Vector3.Dot(color, baseColor) / baseColor.sqrMagnitude : 0f;
                float level = Mathf.InverseLerp(customization.m_hairMinLevel, customization.m_hairMaxLevel, brightness);
                Vector3 candidate = baseColor * Mathf.Lerp(customization.m_hairMinLevel, customization.m_hairMaxLevel, level);
                float error = (candidate - color).sqrMagnitude;
                if (error < bestError)
                {
                    bestError = error;
                    bestTone = tone;
                    bestLevel = level;
                }
            }
            customization.m_hairTone.SetValueWithoutNotify(bestTone);
            customization.m_hairLevel.SetValueWithoutNotify(bestLevel);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.OnNewCharacterDone))]
        private static bool SaveEditedCharacter(FejdStartup __instance)
        {
            if (editingProfile == null)
                return true;

            Player edited = __instance.GetPreviewPlayer();
            if (edited == null || editingProfile.m_playerData == null || originalPlayerData == null)
            {
                Main.log.LogError("Cannot save character edit: profile or preview player is unavailable.");
                ShowEditError("Could not save this character. Check the log for details.");
                return false;
            }

            string hair = edited.GetHair();
            string beard = edited.GetBeard();
            Vector3 hairColor = edited.GetHairColor();
            Vector3 skin = edited.m_skinColor;
            int model = edited.GetPlayerModel();
            if (editingCustomization != null && editingCustomization.m_skinHue != null &&
                Mathf.Approximately(editingCustomization.m_skinHue.value, initialSkinSlider))
                skin = initialSkin;
            if (!HairColorControls.IsActive(editingCustomization) && editingCustomization != null &&
                Mathf.Approximately(editingCustomization.m_hairTone.value, initialToneSlider) &&
                Mathf.Approximately(editingCustomization.m_hairLevel.value, initialLevelSlider))
                hairColor = initialHairColor;
            byte[] originalData = editingProfile.m_playerData;
            string originalName = editingProfile.GetName();
            string editedName = __instance.m_csNewCharacterName.text.Trim();
            if (editedName.Length < 3)
            {
                __instance.m_newCharacterError.SetActive(true);
                return false;
            }
            if (!originalData.SequenceEqual(originalPlayerData))
            {
                Main.log.LogError("Cannot save character edit: the profile changed since editing started.");
                ShowEditError("The character changed while editing. Cancel and try again.");
                return false;
            }
            bool saved = false;
            try
            {
                editingProfile.SetName(editedName);
                byte[] appearance = SerializeAppearance(beard, hair, skin, hairColor, model);
                editingProfile.m_playerData = ReplaceAppearance(originalData, appearanceStart, appearanceEnd, appearance);
                if (editingProfile.Save())
                {
                    var check = new PlayerProfile(editingProfile.GetFilename(), editingProfile.m_fileSource);
                    saved = check.Load() && check.m_playerData != null &&
                        check.m_playerData.SequenceEqual(editingProfile.m_playerData) && check.GetName() == editedName;
                }
            }
            catch (Exception ex)
            {
                Main.log.LogError($"Could not save edited character profile: {ex}");
            }
            finally
            {
                if (!saved)
                {
                    editingProfile.m_playerData = originalData;
                    editingProfile.SetName(originalName);
                }
            }
            if (!saved)
            {
                Main.log.LogError("Could not save edited character profile.");
                ShowEditError("Could not verify the saved character. Check the log and your character backups.");
                return false;
            }

            string filename = editingProfile.GetFilename();
            FileHelpers.FileSource source = editingProfile.m_fileSource;
            editingProfile = null;
            editingCustomization = null;
            originalPlayerData = null;
            __instance.m_selectCharacterPanel.SetActive(true);
            __instance.m_newCharacterPanel.SetActive(false);
            __instance.m_profiles = SaveSystem.GetAllPlayerProfiles();
            int index = __instance.m_profiles.FindIndex(profile => profile.GetFilename() == filename && profile.m_fileSource == source);
            if (index >= 0)
            {
                __instance.m_profileIndex = index;
                __instance.UpdateCharacterList();
            }
            else
            {
                Main.log.LogWarning("Saved character was not found in the refreshed profile list.");
                __instance.SetSelectedProfile(filename);
            }
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.OnNewCharacterCancel))]
        private static void CancelEditedCharacter(FejdStartup __instance)
        {
            if (editingProfile == null)
                return;
            editingProfile = null;
            editingCustomization = null;
            originalPlayerData = null;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FejdStartup), "OnDestroy")]
        private static void ClearEditing()
        {
            editingProfile = null;
            editingCustomization = null;
            originalPlayerData = null;
            editButton = null;
            editHintText = null;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FejdStartup), "SetupGui")]
        private static void AddWaterMark(ref FejdStartup __instance)
        {
            Patches.CustomWatermark.Apply(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.UpdateCharacterList))]
        private static void ShowCharacterStats(ref FejdStartup __instance)
        {
            if (editButton != null)
                editButton.gameObject.SetActive(Main.enableCharacterEdit.Value && __instance.m_profiles != null && __instance.m_profiles.Count > 0);
            if (Main.showCustomCharInfo.Value)
            {
                Patches.CharacterStats.Show(__instance);
            }
        }

        [HarmonyPatch]
        internal static class HairColorControls
        {
            private sealed class Controls
            {
                public Slider Tone = null!;
                public Slider Level = null!;
                public TMP_Text ToneLabel = null!;
                public TMP_Text LevelLabel = null!;
                public bool ToneActive;
                public bool LevelActive;
                public bool ToneLabelEnabled;
                public bool LevelLabelEnabled;
                public readonly Slider[] Sliders = new Slider[4];
                public readonly List<GameObject> Objects = new List<GameObject>();
                public readonly Dictionary<Selectable, Navigation> Navigation = new Dictionary<Selectable, Navigation>();
                public RectTransform? Background;
                public Vector2 BackgroundOffsetMin;
                public Vector2 BackgroundOffsetMax;
                public readonly List<BackgroundChild> BackgroundChildren = new List<BackgroundChild>();
                public Player? Player;
                public bool NeedsInitialization = true;
            }

            private sealed class BackgroundChild
            {
                public RectTransform Transform = null!;
                public Vector2 AnchoredPosition;
                public Vector2 SizeDelta;
                public Vector2 Size;
                public Vector3 Position;
            }

            private static readonly Dictionary<PlayerCustomizaton, Controls> controls = new Dictionary<PlayerCustomizaton, Controls>();

            internal static bool IsActive(PlayerCustomizaton? customization) =>
                customization != null && controls.TryGetValue(customization, out Controls data) && !data.NeedsInitialization;
            private static readonly HashSet<PlayerCustomizaton> failed = new HashSet<PlayerCustomizaton>();
            private static readonly Dictionary<PlayerCustomizaton, float> retryAfter = new Dictionary<PlayerCustomizaton, float>();

            [HarmonyPrefix]
            [HarmonyPatch(typeof(PlayerCustomizaton), "Update")]
            private static void BeforeUpdate(PlayerCustomizaton __instance, out Slider? __state)
            {
                __state = null;
                if (!Main.enableRgbHair.Value)
                {
                    RemoveControls(__instance);
                    failed.Remove(__instance);
                    retryAfter.Remove(__instance);
                    return;
                }
                if (__instance.m_hairTone == null || __instance.m_hairLevel == null ||
                    (__instance.m_rootPanel != null && !__instance.m_rootPanel.activeInHierarchy))
                    return;
                Player player = __instance.GetPlayer();
                if (player == null)
                    return;
                if (!controls.TryGetValue(__instance, out Controls data))
                {
                    if (retryAfter.TryGetValue(__instance, out float retryTime) && Time.unscaledTime < retryTime)
                        return;
                    Canvas.ForceUpdateCanvases();
                    Controls? created = CreateControls(__instance);
                    if (created == null)
                    {
                        if (failed.Add(__instance))
                            Main.log.LogWarning("Cannot yet create RGB hair controls for this customization panel; keeping the vanilla sliders and retrying.");
                        retryAfter[__instance] = Time.unscaledTime + 1f;
                        return;
                    }
                    data = created;
                    failed.Remove(__instance);
                    retryAfter.Remove(__instance);
                    controls.Add(__instance, data);
                }
                if (data.Player != player || data.NeedsInitialization)
                {
                    Initialize(data, player.GetHairColor());
                    data.Player = player;
                    data.NeedsInitialization = false;
                }
                __state = __instance.m_hairTone;
                __instance.m_hairTone = null;
            }

            [HarmonyPostfix]
            [HarmonyPatch(typeof(PlayerCustomizaton), "Update")]
            private static void AfterUpdate(PlayerCustomizaton __instance, ref Slider? __state)
            {
                if (__state == null)
                    return;
                __instance.m_hairTone = __state;
                __state = null;
                if (!controls.TryGetValue(__instance, out Controls data))
                    return;
                Player player = __instance.GetPlayer();
                if (player == null || (__instance.m_rootPanel != null && !__instance.m_rootPanel.activeInHierarchy))
                    return;
                float brightness = data.Sliders[3].value;
                player.SetHairColor(new Vector3(data.Sliders[0].value, data.Sliders[1].value, data.Sliders[2].value) * brightness);
            }

            [HarmonyFinalizer]
            [HarmonyPatch(typeof(PlayerCustomizaton), "Update")]
            private static Exception? RestoreTone(PlayerCustomizaton __instance, Slider? __state, Exception? __exception)
            {
                if (__state != null)
                    __instance.m_hairTone = __state;
                return __exception;
            }

            [HarmonyPostfix]
            [HarmonyPatch(typeof(PlayerCustomizaton), "OnEnable")]
            private static void BeginCustomization(PlayerCustomizaton __instance)
            {
                foreach (PlayerCustomizaton panel in controls.Keys.Where(panel => panel == null).ToArray())
                    controls.Remove(panel);
                failed.RemoveWhere(panel => panel == null);
                foreach (PlayerCustomizaton panel in retryAfter.Keys.Where(panel => panel == null).ToArray())
                    retryAfter.Remove(panel);
                retryAfter.Remove(__instance);
                if (controls.TryGetValue(__instance, out Controls data))
                    data.NeedsInitialization = true;
            }

            [HarmonyPostfix]
            [HarmonyPatch(typeof(PlayerCustomizaton), nameof(PlayerCustomizaton.ShowBarberGui))]
            private static void BeginBarber()
            {
                PlayerCustomizaton panel = PlayerCustomizaton.m_barberInstance;
                if (panel != null && controls.TryGetValue(panel, out Controls data))
                    data.NeedsInitialization = true;
            }

            private static void Initialize(Controls data, Vector3 color)
            {
                float brightness = Mathf.Max(1f, Mathf.Max(color.x, Mathf.Max(color.y, color.z)));
                data.Sliders[3].maxValue = Mathf.Max(2f, brightness);
                data.Sliders[0].SetValueWithoutNotify(Mathf.Clamp01(color.x / brightness));
                data.Sliders[1].SetValueWithoutNotify(Mathf.Clamp01(color.y / brightness));
                data.Sliders[2].SetValueWithoutNotify(Mathf.Clamp01(color.z / brightness));
                data.Sliders[3].SetValueWithoutNotify(brightness);
            }

            private static Controls? CreateControls(PlayerCustomizaton panel)
            {
                Slider tone = panel.m_hairTone;
                Slider level = panel.m_hairLevel;
                Transform parent = tone.transform.parent;
                while (parent != null && !level.transform.IsChildOf(parent))
                    parent = parent.parent;
                if (!(parent is RectTransform area))
                    return null;

                if (!(tone.transform is RectTransform toneTransform) || !(level.transform is RectTransform levelTransform))
                    return null;
                Rect toneRect = RelativeRect(area, toneTransform);
                Rect levelRect = RelativeRect(area, levelTransform);
                float spacing = Mathf.Abs(toneRect.center.y - levelRect.center.y);
                if (spacing < 20f)
                    return null;
                TMP_Text? toneLabel = ClosestLabel(area, tone, toneRect, spacing, null);
                TMP_Text? levelLabel = ClosestLabel(area, level, levelRect, spacing, toneLabel);
                if (toneLabel == null || levelLabel == null)
                    return null;
                Rect toneLabelRect = RelativeRect(area, toneLabel.rectTransform);
                Rect levelLabelRect = RelativeRect(area, levelLabel.rectTransform);
                if (toneRect.width < 40f || levelRect.width < 40f)
                    return null;

                var data = new Controls
                {
                    Tone = tone,
                    Level = level,
                    ToneLabel = toneLabel,
                    LevelLabel = levelLabel,
                    ToneActive = tone.gameObject.activeSelf,
                    LevelActive = level.gameObject.activeSelf,
                    ToneLabelEnabled = toneLabel.enabled,
                    LevelLabelEnabled = levelLabel.enabled
                };
                Slider topSlider = toneRect.center.y >= levelRect.center.y ? tone : level;
                Slider bottomSlider = topSlider == tone ? level : tone;
                Rect topSliderRect = topSlider == tone ? toneRect : levelRect;
                Rect topLabelRect = topSlider == tone ? toneLabelRect : levelLabelRect;
                Selectable above = topSlider.FindSelectableOnUp();
                Selectable below = bottomSlider.FindSelectableOnDown();
                Image? wood = FindBackground(area, tone, level, toneRect, levelRect, toneLabelRect, levelLabelRect);
                if (wood != null)
                {
                    ExtendBackground(data, wood, area, spacing * 2.65f);
                    topSliderRect = RelativeRect(area, (RectTransform)topSlider.transform);
                    topLabelRect = RelativeRect(area, topSlider == tone ? toneLabel.rectTransform : levelLabel.rectTransform);
                }
                else
                {
                    Main.log.LogWarning("Cannot locate the customization background for the RGB sliders.");
                }
                TMP_Text heading = UnityEngine.Object.Instantiate(toneLabel, area);
                heading.name = "BetterUI Hair Color Heading";
                foreach (MonoBehaviour behaviour in heading.GetComponents<MonoBehaviour>())
                    if (!(behaviour is TMP_Text)) behaviour.enabled = false;
                heading.text = "Hair Color";
                Place(heading.rectTransform, area, topLabelRect.center, topLabelRect.size);
                IgnoreLayout(heading.gameObject);
                heading.gameObject.SetActive(true);
                heading.enabled = true;
                data.Objects.Add(heading.gameObject);

                string[] labels = { "Red", "Green", "Blue", "Brightness" };
                for (int i = 0; i < labels.Length; i++)
                {
                    TMP_Text label = UnityEngine.Object.Instantiate(toneLabel, area);
                    label.name = "BetterUI Hair " + labels[i] + " Label";
                    foreach (MonoBehaviour behaviour in label.GetComponents<MonoBehaviour>())
                        if (!(behaviour is TMP_Text)) behaviour.enabled = false;
                    label.text = labels[i];
                    Place(label.rectTransform, area, topLabelRect.center + Vector2.down * (spacing * (i + 0.65f)), topLabelRect.size);
                    IgnoreLayout(label.gameObject);
                    label.gameObject.SetActive(true);
                    label.enabled = true;
                    data.Objects.Add(label.gameObject);

                    Slider slider = UnityEngine.Object.Instantiate(tone, area);
                    slider.name = "BetterUI Hair " + labels[i];
                    foreach (UIGamePad input in slider.GetComponentsInChildren<UIGamePad>(true))
                        input.enabled = false;
                    slider.onValueChanged = new Slider.SliderEvent();
                    slider.minValue = 0f;
                    slider.maxValue = i == 3 ? 2f : 1f;
                    slider.wholeNumbers = false;
                    Place((RectTransform)slider.transform, area, topSliderRect.center + Vector2.down * (spacing * (i + 0.65f)), topSliderRect.size);
                    IgnoreLayout(slider.gameObject);
                    Image? fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
                    if (fill != null && i < 3)
                        fill.color = i == 0 ? Color.red : i == 1 ? Color.green : Color.blue;
                    slider.gameObject.SetActive(true);
                    data.Sliders[i] = slider;
                    data.Objects.Add(slider.gameObject);
                }
                for (int i = 0; i < data.Sliders.Length; i++)
                {
                    Navigation nav = data.Sliders[i].navigation;
                    nav.mode = Navigation.Mode.Explicit;
                    nav.selectOnUp = i == 0 ? above : data.Sliders[i - 1];
                    nav.selectOnDown = i == data.Sliders.Length - 1 ? below : data.Sliders[i + 1];
                    data.Sliders[i].navigation = nav;
                }
                foreach (Selectable selectable in panel.transform.root.GetComponentsInChildren<Selectable>(true))
                {
                    if (data.Sliders.Contains(selectable) || selectable == tone || selectable == level)
                        continue;
                    Navigation nav = selectable.navigation;
                    if (nav.mode != Navigation.Mode.Explicit)
                        continue;
                    Navigation old = nav;
                    if (nav.selectOnDown == tone || nav.selectOnDown == level) nav.selectOnDown = data.Sliders[0];
                    if (nav.selectOnUp == tone || nav.selectOnUp == level) nav.selectOnUp = data.Sliders[3];
                    if (nav.selectOnLeft == tone || nav.selectOnLeft == level) nav.selectOnLeft = data.Sliders[0];
                    if (nav.selectOnRight == tone || nav.selectOnRight == level) nav.selectOnRight = data.Sliders[0];
                    if (!nav.Equals(old))
                    {
                        data.Navigation.Add(selectable, old);
                        selectable.navigation = nav;
                    }
                }
                tone.gameObject.SetActive(false);
                level.gameObject.SetActive(false);
                toneLabel.enabled = false;
                levelLabel.enabled = false;
                return data;
            }

            private static Rect RelativeRect(RectTransform parent, RectTransform child)
            {
                var corners = new Vector3[4];
                child.GetWorldCorners(corners);
                Vector3 min = parent.InverseTransformPoint(corners[0]);
                Vector3 max = parent.InverseTransformPoint(corners[2]);
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            private static TMP_Text? ClosestLabel(RectTransform parent, Slider slider, Rect sliderRect, float spacing, TMP_Text? exclude)
            {
                TMP_Text? closest = null;
                float best = float.MaxValue;
                foreach (TMP_Text text in parent.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text == exclude || text.transform.IsChildOf(slider.transform) || !text.gameObject.activeInHierarchy)
                        continue;
                    Rect rect = RelativeRect(parent, text.rectTransform);
                    if (!IsLabelAboveSlider(rect, sliderRect, spacing))
                        continue;
                    float vertical = rect.center.y - sliderRect.center.y;
                    float score = vertical + Mathf.Abs(rect.center.x - sliderRect.center.x);
                    if (score < best)
                    {
                        best = score;
                        closest = text;
                    }
                }
                return closest;
            }

            private static bool IsLabelAboveSlider(Rect label, Rect slider, float spacing)
            {
                float vertical = label.center.y - slider.center.y;
                return vertical >= 0f && vertical < spacing &&
                    label.xMax >= slider.xMin && label.xMin <= slider.xMax;
            }

            private static Image? FindBackground(RectTransform area, Slider tone, Slider level,
                Rect toneRect, Rect levelRect, Rect toneLabelRect, Rect levelLabelRect)
            {
                float left = Mathf.Min(toneRect.xMin, levelRect.xMin);
                float right = Mathf.Max(toneRect.xMax, levelRect.xMax);
                float bottom = Mathf.Min(toneRect.yMin, levelRect.yMin);
                float top = Mathf.Max(toneLabelRect.yMax, levelLabelRect.yMax);
                Image? best = null;
                float bestArea = float.MaxValue;
                foreach (Image image in area.root.GetComponentsInChildren<Image>(false))
                {
                    if (image.sprite == null || image.transform.IsChildOf(tone.transform) ||
                        image.transform.IsChildOf(level.transform))
                        continue;
                    Rect rect = RelativeRect(area, image.rectTransform);
                    if (rect.xMin > left || rect.xMax < right || rect.yMin > bottom || rect.yMax < top ||
                        rect.width < (right - left) * 1.1f)
                        continue;
                    float size = rect.width * rect.height;
                    if (size < bestArea)
                    {
                        best = image;
                        bestArea = size;
                    }
                }
                return best;
            }

            private static void ExtendBackground(Controls data, Image wood, RectTransform area, float height)
            {
                RectTransform background = wood.rectTransform;
                data.Background = background;
                data.BackgroundOffsetMin = background.offsetMin;
                data.BackgroundOffsetMax = background.offsetMax;
                foreach (Transform child in background)
                {
                    if (child is RectTransform rect)
                        data.BackgroundChildren.Add(new BackgroundChild
                        {
                            Transform = rect,
                            AnchoredPosition = rect.anchoredPosition,
                            SizeDelta = rect.sizeDelta,
                            Size = rect.rect.size,
                            Position = rect.position
                        });
                }
                float localHeight = Mathf.Abs(background.InverseTransformVector(area.TransformVector(Vector3.up * height)).y);
                background.offsetMin -= new Vector2(0f, localHeight);
                foreach (BackgroundChild child in data.BackgroundChildren)
                {
                    child.Transform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, child.Size.x);
                    child.Transform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, child.Size.y);
                    child.Transform.position = child.Position;
                }
            }

            private static void IgnoreLayout(GameObject item)
            {
                LayoutElement layout = item.GetComponent<LayoutElement>();
                if (layout == null) layout = item.AddComponent<LayoutElement>();
                layout.enabled = true;
                layout.ignoreLayout = true;
            }

            private static void Place(RectTransform rect, RectTransform parent, Vector2 center, Vector2 size)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = center - parent.rect.center;
                rect.sizeDelta = size;
                rect.localScale = Vector3.one;
            }

            private static void RemoveControls(PlayerCustomizaton panel)
            {
                if (!controls.TryGetValue(panel, out Controls data))
                    return;
                foreach (var navigation in data.Navigation)
                    if (navigation.Key != null) navigation.Key.navigation = navigation.Value;
                if (data.Tone != null) data.Tone.gameObject.SetActive(data.ToneActive);
                if (data.Level != null) data.Level.gameObject.SetActive(data.LevelActive);
                if (data.ToneLabel != null) data.ToneLabel.enabled = data.ToneLabelEnabled;
                if (data.LevelLabel != null) data.LevelLabel.enabled = data.LevelLabelEnabled;
                foreach (GameObject item in data.Objects)
                    if (item != null) UnityEngine.Object.Destroy(item);
                if (data.Background != null)
                {
                    data.Background.offsetMin = data.BackgroundOffsetMin;
                    data.Background.offsetMax = data.BackgroundOffsetMax;
                    foreach (BackgroundChild child in data.BackgroundChildren)
                    {
                        if (child.Transform == null) continue;
                        child.Transform.sizeDelta = child.SizeDelta;
                        child.Transform.anchoredPosition = child.AnchoredPosition;
                    }
                }
                controls.Remove(panel);
            }
        }
    }
}
