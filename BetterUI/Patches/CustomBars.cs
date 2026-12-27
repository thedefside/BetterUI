using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BetterUI.Main;

namespace BetterUI.Patches;

internal class CustomBars
{
    private static readonly Dictionary<string, bool> nativeVisibility = new Dictionary<string, bool>();
    private static bool initialized;
    private static bool foodDependencyWarning;
    private static bool healthVisible, staminaVisible, eitrVisible, adrenalineVisible, foodVisible, capacityVisible;

    public static void BeginHud(Hud hud)
    {
        nativeVisibility.Clear();
        initialized = false;
        foodDependencyWarning = false;
        BarHelper.CaptureTemplate(hud);
    }

    public static void RefreshTemplates(bool editing, int activeLayer)
    {
        CustomHud.RefreshElement(HealthBar.objectName, editing, activeLayer);
        CustomHud.RefreshElement(StaminaBar.objectName, editing, activeLayer);
        CustomHud.RefreshElement(EitrBar.objectName, editing, activeLayer);
        CustomHud.RefreshElement(AdrenalineBar.objectName, editing, activeLayer);
        CustomHud.RefreshElement(FoodBar.objectName, editing, activeLayer);
        CustomHud.RefreshElement(InventoryCapacityBar.objectName, editing, activeLayer);
    }

    private static void HideNative(string name)
    {
        GameObject panel = Hud.instance.transform.Find("hudroot").Find(name).gameObject;
        if (!nativeVisibility.ContainsKey(name))
            nativeVisibility.Add(name, panel.activeSelf);
        panel.SetActive(false);
    }

    private static void RestoreNative(string name)
    {
        if (nativeVisibility.TryGetValue(name, out bool wasActive))
        {
            Hud.instance.transform.Find("hudroot").Find(name).gameObject.SetActive(wasActive);
            nativeVisibility.Remove(name);
        }
    }

    private static void SetBarVisible(bool visible, string nativeName, ref RectTransform root, Action create)
    {
        if (visible && root == null) create();
        if (visible && root != null)
        {
            HideNative(nativeName);
            root.gameObject.SetActive(true);
        }
        else
        {
            if (root != null) root.gameObject.SetActive(false);
            RestoreNative(nativeName);
        }
    }

    public static void Sync(Hud hud, bool editingEnabled, bool editing, int activeLayer)
    {
        bool health = Main.customHealthBar.Value != CustomBarState.off;
        if (health && Main.customFoodBar.Value == CustomBarState.off)
            Main.customFoodBar.Value = CustomBarState.on0Degrees;
        bool food = health && Main.customFoodBar.Value != CustomBarState.off;
        if (!health && Main.customFoodBar.Value != CustomBarState.off)
        {
            if (!foodDependencyWarning)
                Main.log.LogWarning($"{nameof(Main.customFoodBar)} requires {nameof(Main.customHealthBar)}.");
            foodDependencyWarning = true;
        }
        else
            foodDependencyWarning = false;
        bool stamina = Main.customStaminaBar.Value != CustomBarState.off;
        bool eitr = Main.customEitrBar.Value != CustomBarState.off;
        bool adrenaline = Main.customAdrenalineBar.Value != CustomBarState.off;
        bool capacity = Main.showInventoryCapacityBar.Value;

        if (!initialized || health != healthVisible)
        {
            SetBarVisible(health, "healthpanel", ref HealthBar.root, HealthBar.Create);
            if (editingEnabled) CustomHud.RefreshElement(HealthBar.objectName, editing, activeLayer);
        }
        food = food && HealthBar.root != null;
        if (!initialized || stamina != staminaVisible)
        {
            SetBarVisible(stamina, "staminapanel", ref StaminaBar.root, StaminaBar.Create);
            if (editingEnabled) CustomHud.RefreshElement(StaminaBar.objectName, editing, activeLayer);
        }
        if (!initialized || eitr != eitrVisible)
        {
            SetBarVisible(eitr, "eitrpanel", ref EitrBar.root, EitrBar.Create);
            if (editingEnabled) CustomHud.RefreshElement(EitrBar.objectName, editing, activeLayer);
        }
        if (!initialized || adrenaline != adrenalineVisible)
        {
            SetBarVisible(adrenaline, "adrenalinepanel", ref AdrenalineBar.root, AdrenalineBar.Create);
            if (editingEnabled) CustomHud.RefreshElement(AdrenalineBar.objectName, editing, activeLayer);
        }
        if (!initialized || food != foodVisible)
        {
            if (food && FoodBar.foodPanel == null) FoodBar.Create();
            if (food && FoodBar.foodPanel == null)
            {
                SetBarVisible(false, "healthpanel", ref HealthBar.root, HealthBar.Create);
                if (editingEnabled) CustomHud.RefreshElement(HealthBar.objectName, editing, activeLayer);
            }
            if (FoodBar.foodPanel != null) FoodBar.foodPanel.gameObject.SetActive(food);
            if (editingEnabled) CustomHud.RefreshElement(FoodBar.objectName, editing, activeLayer);
        }
        if (!initialized || capacity != capacityVisible)
        {
            if (capacity && InventoryCapacityBar.root == null)
            {
                InventoryCapacityBar.Create(hud);
                if (editingEnabled && CustomHud.elements != null)
                {
                    HudElement saved = CustomHud.elements.Find(e => e.Name == InventoryCapacityBar.objectName);
                    if (saved != null) InventoryCapacityBar.CheckSavedPosition(saved.Position);
                }
            }
            if (InventoryCapacityBar.root != null) InventoryCapacityBar.root.gameObject.SetActive(capacity);
            if (editingEnabled) CustomHud.RefreshElement(InventoryCapacityBar.objectName, editing, activeLayer);
        }
        healthVisible = health;
        staminaVisible = stamina;
        eitrVisible = eitr;
        adrenalineVisible = adrenaline;
        foodVisible = food;
        capacityVisible = capacity;
        initialized = true;
    }

    public static class BarHelper
    {
        public static float StepSize => Hud.instance.m_healthPanel.sizeDelta.x;
        private static RectTransform template;

        public const float scalingFactor = 0.6f;
        public const int padding = 0;

        public static void CaptureTemplate(Hud hud)
        {
            template = UnityEngine.Object.Instantiate(hud.m_healthBarRoot, hud.transform.Find("hudroot"));
            template.name = "BetterUI_BarTemplate";
            template.gameObject.SetActive(false);
        }

        public static RectTransform CreateFromTemplate(Hud hud)
        {
            RectTransform root = UnityEngine.Object.Instantiate(template, hud.transform.Find("hudroot"));
            root.gameObject.SetActive(true);
            return root;
        }

        public static void DiscardFailedBar(string nativeName, ref RectTransform root)
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = null;
            RestoreNative(nativeName);
        }

        public static void BaseCreate(string objectName, string origBarName, ref RectTransform root, ref GuiBar slowBar, ref GuiBar fastBar, ref TMP_Text barText)
        {
            // we've obviously already done this before if it's not null
            if (root != null)
            {
                return;
            }

            // Hide original bar
            HideNative(origBarName);

            root = CreateFromTemplate(Hud.instance);
            root.gameObject.name = objectName;

            fastBar = root.Find("fast").GetComponent<GuiBar>();
            slowBar = root.Find("slow").GetComponent<GuiBar>();

            Transform fastBarHealthText = fastBar.transform.Find("bar").Find("HealthText");
            fastBarHealthText.gameObject.SetActive(false);
            barText = UnityEngine.Object.Instantiate(fastBarHealthText.GetComponent<TMP_Text>(), root);
            barText.gameObject.AddComponent<TextScaler>();
            barText.gameObject.SetActive(true);

            SlimBar(root);
        }

        public static void SlimBar(RectTransform root)
        {
            root.Find("border").localScale = new Vector3(1f, scalingFactor, 1f);
            root.Find("bkg").localScale = new Vector3(1f, scalingFactor, 1f);
            root.Find("fast").localScale = new Vector3(1f, scalingFactor, 1f);
            root.Find("slow").localScale = new Vector3(1f, scalingFactor, 1f);
        }

        public static void UpdateRotation(int configRotation, ref RectTransform root, ref TMP_Text barText)
        {
            //configRotation = (configRotation + 180) % 360;

            root.localEulerAngles = new Vector3(0, 0, configRotation);
            barText.transform.localEulerAngles = new Vector3(0, 0, -configRotation);
        }

        // These labels are owned by BetterUI, so the last shown values identify their current text.
        private static readonly ConditionalWeakTable<TMP_Text, StrongBox<long>> shownValues = new();

        /// <summary>Returns false when the label already shows the value encoded by <paramref name="key"/>.</summary>
        public static bool TryUpdateShownValue(TMP_Text label, long key)
        {
            if (shownValues.TryGetValue(label, out StrongBox<long> shown))
            {
                if (shown.Value == key)
                {
                    return false;
                }

                shown.Value = key;
            }
            else
            {
                shownValues.Add(label, new StrongBox<long>(key));
            }

            return true;
        }

        public static void SetValueText(TMP_Text label, int current, int max)
        {
            if (TryUpdateShownValue(label, ((long)current << 32) | (uint)max))
            {
                label.text = $"{current}/{max}";
            }
        }

        public static void HealthStyleUpdate(float max, float current, ref GuiBar slowBar, ref GuiBar fastBar, ref TMP_Text barText)
        {
            fastBar.SetMaxValue(max);
            fastBar.SetValue(current);
            slowBar.SetMaxValue(max);
            slowBar.SetValue(current);

            barText.fontSize = Main.customBarTextSize.Value;
            SetValueText(barText, Mathf.CeilToInt(current), Mathf.CeilToInt(max));
        }

        public static void StaminaStyleUpdate(float max, float current, ref GuiBar slowBar, ref GuiBar fastBar, ref TMP_Text barText)
        {
            float fill = max > 0f ? current / max : 0f;

            fastBar.SetValue(fill);
            slowBar.SetValue(fill);

            barText.fontSize = Main.customBarTextSize.Value;
            SetValueText(barText, Mathf.CeilToInt(current), Mathf.CeilToInt(max));
        }

        public static CustomBarState IncrementRotation(CustomBarState state)
        {
            switch (state)
            {
                case CustomBarState.on0Degrees:
                    return CustomBarState.on90Degrees;

                case CustomBarState.on90Degrees:
                    return CustomBarState.on180Degrees;

                case CustomBarState.on180Degrees:
                    return CustomBarState.on270Degrees;

                case CustomBarState.on270Degrees:
                    return CustomBarState.on0Degrees;

                default:
                    return state;
            }
        }

        public static CustomBarState DecrementRotation(CustomBarState state)
        {
            switch (state)
            {
                case CustomBarState.on0Degrees:
                    return CustomBarState.on270Degrees;

                case CustomBarState.on90Degrees:
                    return CustomBarState.on0Degrees;

                case CustomBarState.on180Degrees:
                    return CustomBarState.on0Degrees;

                case CustomBarState.on270Degrees:
                    return CustomBarState.on180Degrees;

                default:
                    return state;
            }
        }
    }

    public static class InventoryCapacityBar
    {
        public const string objectName = "BetterUI_InventoryCapacity";
        internal static RectTransform root;
        private static GuiBar weightBar;
        private static GuiBar slotsBar;
        private static TMP_Text weightText;
        private static TMP_Text slotsText;
        private static Image weightIcon;
        private static InventoryBarIconSide? positionedIconSide;
        private static bool iconWarningLogged;
        private static float iconRetryTime;
        private static string lastWeight = "";
        private static string lastSlots = "";
        private static Vector2 legacyDefaultPosition;
        private static bool useDefaultPosition;
        private static readonly Vector3[] corners = new Vector3[4];

        public static void Create(Hud hud)
        {
            if (root != null) return;
            try
            {
                root = BarHelper.CreateFromTemplate(hud);
                root.name = objectName;
                root.position += new Vector3(0f, BarHelper.StepSize / 3f, 0f);
                legacyDefaultPosition = root.anchoredPosition;
                useDefaultPosition = true;
                root.localRotation = Quaternion.identity;
                RectTransform slotsRoot = UnityEngine.Object.Instantiate(root, root);
                slotsRoot.name = "Slots";
                slotsRoot.anchorMin = slotsRoot.anchorMax = new Vector2(0f, 0f);
                slotsRoot.pivot = new Vector2(0f, 1f);
                slotsRoot.anchoredPosition = new Vector2(0f, -3f);
                slotsRoot.localRotation = Quaternion.identity;
                slotsRoot.localScale = new Vector3(1f, 0.7f, 1f);
                BarHelper.SlimBar(root);
                BarHelper.SlimBar(slotsRoot);
                Bounds weightBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, root.Find("bkg"));
                Bounds slotBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, slotsRoot.Find("bkg"));
                slotsRoot.anchoredPosition += new Vector2(0f, weightBounds.min.y - slotBounds.max.y - 3f);
                weightBar = Setup(root, out weightText);
                slotsBar = Setup(slotsRoot, out slotsText);
                var iconObject = new GameObject("BetterUI Weight Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                weightIcon = iconObject.GetComponent<Image>();
                weightIcon.rectTransform.SetParent(root, false);
                weightIcon.rectTransform.sizeDelta = new Vector2(32f, 32f);
                weightIcon.preserveAspect = true;
                weightIcon.raycastTarget = false;
                weightIcon.enabled = false;
                positionedIconSide = null;
                PositionIcon();
                iconWarningLogged = false;
                iconRetryTime = 0f;
                lastWeight = lastSlots = "";
            }
            catch (Exception e)
            {
                Main.log.LogError($"Could not create inventory capacity bars: {e}");
                if (root != null) UnityEngine.Object.Destroy(root.gameObject);
                root = null;
            }
        }

        private static GuiBar Setup(RectTransform barRoot, out TMP_Text text)
        {
            GuiBar fast = barRoot.Find("fast").GetComponent<GuiBar>();
            barRoot.Find("slow").gameObject.SetActive(false);
            TMP_Text template = fast.transform.Find("bar/HealthText").GetComponent<TMP_Text>();
            template.gameObject.SetActive(false);
            text = UnityEngine.Object.Instantiate(template, barRoot);
            text.gameObject.SetActive(true);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(2f, 0f);
            text.rectTransform.offsetMax = new Vector2(-2f, 0f);
            text.rectTransform.localRotation = Quaternion.identity;
            text.rectTransform.localScale = Vector3.one;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMax = Mathf.Max(1f, Main.customBarTextSize.Value);
            text.fontSizeMin = Mathf.Min(6f, text.fontSizeMax);
            text.fontSize = text.fontSizeMax;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            return fast;
        }

        public static void CheckSavedPosition(Vector2 position)
        {
            useDefaultPosition = position == Vector2.zero ||
                (position - legacyDefaultPosition).sqrMagnitude < 0.0001f;
        }

        public static void PositionDefault(Hud hud, bool editingEnabled)
        {
            if (root == null || !useDefaultPosition || !(root.parent is RectTransform parent))
                return;

            Canvas.ForceUpdateCanvases();
            Canvas canvas = root.GetComponentInParent<Canvas>();
            if (canvas == null || (canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null))
            {
                Main.log.LogWarning("Cannot position inventory capacity bars: HUD canvas or camera is unavailable.");
                useDefaultPosition = false;
                return;
            }
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Vector2.zero, camera, out Vector2 screenMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width, Screen.height), camera, out Vector2 screenMax))
            {
                Main.log.LogWarning("Cannot position inventory capacity bars: screen bounds are unavailable.");
                useDefaultPosition = false;
                return;
            }
            float right = screenMin.x;
            float top = screenMin.y;
            RectTransform[] occupied =
            {
                hud.m_healthPanel, HealthBar.root, StaminaBar.root, EitrBar.root,
                AdrenalineBar.root, hud.transform.Find($"hudroot/{FoodBar.objectName}") as RectTransform,
                hud.m_gpRoot
            };
            foreach (RectTransform item in occupied)
            {
                if (item == null || (item != hud.m_gpRoot && !item.gameObject.activeSelf))
                    continue;
                item.GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector3 point = parent.InverseTransformPoint(corner);
                    right = Mathf.Max(right, point.x);
                    top = Mathf.Max(top, point.y);
                }
                if (item.gameObject.activeInHierarchy)
                {
                    Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, item);
                    right = Mathf.Max(right, bounds.max.x);
                    top = Mathf.Max(top, bounds.max.y);
                }
            }

            Bounds barBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, root);
            Vector2 target = DefaultPosition(screenMin, screenMax, barBounds.size, right, top);
            Vector2 previous = root.anchoredPosition;
            root.position += parent.TransformVector(new Vector3(target.x - barBounds.min.x, target.y - barBounds.max.y, 0f));
            useDefaultPosition = false;
            if (editingEnabled && CustomHud.elements != null &&
                CustomHud.elements.Exists(e => e.Name == objectName))
                CustomHud.UpdatePosition(objectName, root.anchoredPosition - previous);
        }

        private static Vector2 DefaultPosition(Vector2 screenMin, Vector2 screenMax, Vector2 barSize, float right, float top)
        {
            float targetLeft = right + 24f;
            float targetTop = top;
            if (targetLeft + barSize.x > screenMax.x - 10f)
            {
                targetLeft = screenMin.x + 10f;
                targetTop = top + barSize.y + 12f;
            }
            targetLeft = Mathf.Clamp(targetLeft, screenMin.x + 10f, Mathf.Max(screenMin.x + 10f, screenMax.x - barSize.x - 10f));
            float maxTop = screenMax.y - 10f;
            float minTop = Mathf.Min(screenMin.y + barSize.y + 60f, maxTop);
            targetTop = Mathf.Clamp(targetTop, minTop, maxTop);
            return new Vector2(targetLeft, targetTop);
        }

        public static void Update(Player player)
        {
            if (root == null)
                return;
            PositionIcon();
            if (weightIcon != null && weightIcon.sprite == null && Time.unscaledTime >= iconRetryTime)
            {
                InventoryGui gui = InventoryGui.instance;
                if (gui != null && gui.m_player != null)
                {
                    Image source = gui.m_player.Find("Weight/weight_icon")?.GetComponent<Image>();
                    if (source != null && source.sprite != null)
                    {
                        weightIcon.sprite = source.sprite;
                        weightIcon.color = source.color;
                        weightIcon.enabled = true;
                    }

                    else if (!iconWarningLogged)
                    {
                        Main.log.LogWarning("Cannot locate the inventory weight icon for the capacity bars.");
                        iconWarningLogged = true;
                    }
                }
                iconRetryTime = Time.unscaledTime + 1f;
            }
            Inventory inventory = player.GetInventory();
            float weight = inventory.GetTotalWeight();
            float maxWeight = player.GetMaxCarryWeight();
            int capacity = inventory.GetWidth() * inventory.GetHeight();
            int used = capacity - inventory.GetEmptySlots();
            float weightRatio = maxWeight > 0f ? weight / maxWeight : 0f;
            float slotRatio = capacity > 0 ? (float)used / capacity : 0f;
            weightBar.SetValue(Mathf.Clamp01(weightRatio));
            slotsBar.SetValue(Mathf.Clamp01(slotRatio));
            weightBar.SetColor(CapacityColor(weightRatio));
            slotsBar.SetColor(CapacityColor(slotRatio));
            float fontSize = Mathf.Max(1f, Main.customBarTextSize.Value);
            if (!Mathf.Approximately(weightText.fontSizeMax, fontSize))
            {
                weightText.fontSizeMax = slotsText.fontSizeMax = fontSize;
                weightText.fontSizeMin = slotsText.fontSizeMin = Mathf.Min(6f, fontSize);
            }
            string weightLabel = $"{weight:0}/{maxWeight:0}";
            string slotLabel = $"{used}/{capacity}";
            if (lastWeight != weightLabel) weightText.text = lastWeight = weightLabel;
            if (lastSlots != slotLabel) slotsText.text = lastSlots = slotLabel;
        }

        private static void PositionIcon()
        {
            if (weightIcon == null || positionedIconSide == Main.inventoryBarIconSide.Value) return;
            positionedIconSide = Main.inventoryBarIconSide.Value;
            bool right = positionedIconSide == InventoryBarIconSide.Right;
            RectTransform rect = weightIcon.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(right ? 1f : 0f, 0.5f);
            rect.pivot = new Vector2(right ? 0f : 1f, 0.5f);
            rect.anchoredPosition = new Vector2(right ? 6f : -6f, 0f);
        }

        private static Color CapacityColor(float ratio)
        {
            if (ratio >= 1f) return Color.red;
            if (ratio >= 0.85f) return new Color(1f, 0.5f, 0f);
            if (ratio >= 0.7f) return Color.yellow;
            return Color.green;
        }
    }

    public static class HealthBar
    {
        public const string objectName = "BetterUI_HPBar";
        internal static RectTransform root;
        internal static GuiBar slowBar;
        internal static GuiBar fastBar;
        internal static TMP_Text barText;

        public static void UpdateRotation()
        {
            if (root == null || Main.customHealthBar.Value == Main.CustomBarState.off)
            {
                return;
            }

            BarHelper.UpdateRotation((int)Main.customHealthBar.Value, ref root, ref barText);
        }

        public static void Create()
        {
            try
            {
                BarHelper.BaseCreate(objectName, "healthpanel", ref root, ref slowBar, ref fastBar, ref barText);
                UpdateRotation();

                // go to a good default position that can get overriden by the editing feature if needed
                // go up and left
                root.position += new Vector3(-BarHelper.StepSize / 4, BarHelper.StepSize / 4);
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(HealthBar)}.{nameof(Create)}() {e.Message} {e.StackTrace}");
                BarHelper.DiscardFailedBar("healthpanel", ref root);
            }
        }

        public static void Update(float max, float current)
        {
            try
            {
                if (root != null)
                {
                    BarHelper.HealthStyleUpdate(max, current, ref slowBar, ref fastBar, ref barText);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(HealthBar)}.{nameof(Update)}() {e.Message} {e.StackTrace}");
            }
        }
    }

    public static class StaminaBar
    {
        public const string objectName = "BetterUI_StaminaBar";
        internal static RectTransform root;
        internal static GuiBar slowBar;
        internal static GuiBar fastBar;
        internal static TMP_Text barText;

        public static void UpdateRotation()
        {
            if (root == null || Main.customStaminaBar.Value == Main.CustomBarState.off)
            {
                return;
            }

            BarHelper.UpdateRotation((int)Main.customStaminaBar.Value, ref root, ref barText);
        }

        public static void Create()
        {
            try
            {
                BarHelper.BaseCreate(objectName, "staminapanel", ref root, ref slowBar, ref fastBar, ref barText);
                UpdateRotation();

                fastBar.m_originalColor = Hud.instance.m_staminaBar2Fast.m_bar.GetComponent<Image>().color;
                slowBar.m_originalColor = Hud.instance.m_staminaBar2Slow.m_bar.GetComponent<Image>().color;
                fastBar.ResetColor();
                slowBar.ResetColor();

                fastBar.m_smoothDrain = Hud.instance.m_staminaBar2Fast.m_smoothDrain;
                fastBar.m_changeDelay = Hud.instance.m_staminaBar2Fast.m_changeDelay;
                fastBar.m_smoothSpeed = Hud.instance.m_staminaBar2Fast.m_smoothSpeed;

                // go to a good default position that can get overriden by the editing feature if needed
                // go left
                root.position -= new Vector3(BarHelper.StepSize / 4, 0);

                if (Main.customHealthBar.Value != Main.CustomBarState.off)
                {
                    // hold positon
                    root.position -= new Vector3(0, BarHelper.padding);
                }
                else
                {
                    // go up
                    root.position += new Vector3(0, BarHelper.StepSize / 4);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(StaminaBar)}.{nameof(Create)}() {e.Message} {e.StackTrace}");
                BarHelper.DiscardFailedBar("staminapanel", ref root);
            }
        }

        public static void Update(float max, float current)
        {
            try
            {
                if (root != null)
                {
                    BarHelper.StaminaStyleUpdate(max, current, ref slowBar, ref fastBar, ref barText);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(StaminaBar)}.{nameof(Update)}() {e.Message} {e.StackTrace}");
            }
        }
    }

    public static class EitrBar
    {
        public const string objectName = "BetterUI_EitrBar";
        internal static RectTransform root;
        internal static GuiBar slowBar;
        internal static GuiBar fastBar;
        internal static TMP_Text barText;

        public static void UpdateRotation()
        {
            if (root == null || Main.customEitrBar.Value == Main.CustomBarState.off)
            {
                return;
            }

            BarHelper.UpdateRotation((int)Main.customEitrBar.Value, ref root, ref barText);
        }

        public static void Create()
        {
            try
            {
                BarHelper.BaseCreate(objectName, "eitrpanel", ref root, ref slowBar, ref fastBar, ref barText);
                UpdateRotation();

                fastBar.m_originalColor = Hud.instance.m_eitrBarFast.m_bar.GetComponent<Image>().color;
                slowBar.m_originalColor = Hud.instance.m_eitrBarSlow.m_bar.GetComponent<Image>().color;
                fastBar.ResetColor();
                slowBar.ResetColor();

                fastBar.m_smoothDrain = Hud.instance.m_eitrBarFast.m_smoothDrain;
                fastBar.m_changeDelay = Hud.instance.m_eitrBarFast.m_changeDelay;
                fastBar.m_smoothSpeed = Hud.instance.m_eitrBarFast.m_smoothSpeed;

                // go to a good default position that can get overriden by the editing feature if needed
                // go left
                root.position -= new Vector3(BarHelper.StepSize / 4, 0);

                if (Main.customHealthBar.Value != Main.CustomBarState.off)
                {
                    // hold position
                    root.position -= new Vector3(0, BarHelper.padding);

                    if (Main.customStaminaBar.Value != Main.CustomBarState.off)
                    {
                        // go down
                        root.position -= new Vector3(0, BarHelper.StepSize / 4 + BarHelper.padding);
                    }
                }
                else
                {
                    // go up
                    root.position += new Vector3(0, BarHelper.StepSize / 4);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(EitrBar)}.{nameof(Create)}() {e.Message} {e.StackTrace}");
                BarHelper.DiscardFailedBar("eitrpanel", ref root);
            }
        }

        public static void Update(float max, float current)
        {
            try
            {
                if (root != null)
                {
                    BarHelper.StaminaStyleUpdate(max, current, ref slowBar, ref fastBar, ref barText);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(EitrBar)}.{nameof(Update)}() {e.Message} {e.StackTrace}");
            }
        }
    }

    public static class AdrenalineBar
    {
        public const string objectName = "BetterUI_AdrenalineBar";
        internal static RectTransform root;
        internal static GuiBar slowBar;
        internal static GuiBar fastBar;
        internal static TMP_Text barText;

        public static void UpdateRotation()
        {
            if (root == null || Main.customAdrenalineBar.Value == Main.CustomBarState.off)
            {
                return;
            }

            BarHelper.UpdateRotation((int)Main.customAdrenalineBar.Value, ref root, ref barText);
        }

        public static void Create()
        {
            try
            {
                BarHelper.BaseCreate(objectName, "adrenalinepanel", ref root, ref slowBar, ref fastBar, ref barText);
                UpdateRotation();

                fastBar.m_originalColor = Hud.instance.m_adrenalineBarFast.m_bar.GetComponent<Image>().color;
                slowBar.m_originalColor = Hud.instance.m_adrenalineBarSlow.m_bar.GetComponent<Image>().color;
                fastBar.ResetColor();
                slowBar.ResetColor();

                fastBar.m_smoothDrain = Hud.instance.m_adrenalineBarFast.m_smoothDrain;
                fastBar.m_changeDelay = Hud.instance.m_adrenalineBarFast.m_changeDelay;
                fastBar.m_smoothSpeed = Hud.instance.m_adrenalineBarFast.m_smoothSpeed;

                // go to a good default position that can get overriden by the editing feature if needed
                // go left
                root.position -= new Vector3(BarHelper.StepSize / 4, 0);

                if (Main.customHealthBar.Value != Main.CustomBarState.off)
                {
                    // hold position
                    root.position -= new Vector3(0, BarHelper.padding);

                    if (Main.customStaminaBar.Value != Main.CustomBarState.off)
                    {
                        // go down
                        root.position -= new Vector3(0, BarHelper.StepSize / 4 + BarHelper.padding);
                    }

                    if (Main.customEitrBar.Value != Main.CustomBarState.off)
                    {
                        // go down
                        root.position -= new Vector3(0, BarHelper.StepSize / 4 + BarHelper.padding);
                    }
                }
                else
                {
                    // go up
                    root.position += new Vector3(0, BarHelper.StepSize / 4);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(AdrenalineBar)}.{nameof(Create)}() {e.Message} {e.StackTrace}");
                BarHelper.DiscardFailedBar("adrenalinepanel", ref root);
            }
        }

        public static void Update(float max, float current)
        {
            try
            {
                if (root != null)
                {
                    BarHelper.StaminaStyleUpdate(max, current, ref slowBar, ref fastBar, ref barText);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(AdrenalineBar)}.{nameof(Update)}() {e.Message} {e.StackTrace}");
            }
        }
    }

    public static class FoodBar
    {
        public const string objectName = "BetterUI_FoodBar";
        internal static RectTransform foodPanel;
        private static RectTransform foodBarRoot;
        private static RectTransform foodBaseBar;

        private static Image[] foodBars;
        private static Image[] foodIcons;
        private static TMP_Text[] foodTimes;
        private static Transform[] foodTransforms;

        public static void UpdateRotation()
        {
            if (foodPanel == null || Main.customFoodBar.Value == Main.CustomBarState.off)
            {
                return;
            }

            int rot = ((int)Main.customFoodBar.Value + 270) % 360;
            foodPanel.localEulerAngles = new Vector3(0, 0, rot);

            foreach (Transform item in foodTransforms)
            {
                item.localEulerAngles = new Vector3(0, 0, -rot);
            }
        }

        public static void Create()
        {
            try
            {
                // we've obviously already done this before if it's not null
                if (foodPanel != null)
                {
                    return;
                }

                // original food panel gets hidden by hiding the original health bar, so if the user doesn't use that feature, then they would have two food bars
                if (Main.customHealthBar.Value == Main.CustomBarState.off)
                {
                    BetterUI.Main.log.LogWarning($"{nameof(Main.customFoodBar)} requires {nameof(Main.customHealthBar)}. No custom food bar will be created until it is enabled.");
                    return;
                }

                foodPanel = UnityEngine.Object.Instantiate(Hud.instance.m_healthPanel, Hud.instance.transform.Find("hudroot"));
                foodPanel.gameObject.name = objectName;
                foodPanel.gameObject.SetActive(true);

                foodBarRoot = foodPanel.Find("Food").GetComponent<RectTransform>();
                foodBaseBar = foodBarRoot.Find("baseBar").GetComponent<RectTransform>();

                foodBars = new Image[Hud.instance.m_foodBars.Length];
                foodIcons = new Image[Hud.instance.m_foodIcons.Length];
                foodTimes = new TMP_Text[Hud.instance.m_foodTime.Length];
                foodTransforms = new Transform[Hud.instance.m_foodTime.Length];

                for (int i = 0; i < Hud.instance.m_foodBars.Length; i++)
                {
                    foodBars[i] = foodBarRoot.Find(Hud.instance.m_foodBars[i].name).GetComponent<Image>();
                    foodTransforms[i] = foodPanel.Find($"food{i}");
                    foodIcons[i] = foodTransforms[i].Find($"foodicon{i}").GetComponent<Image>();
                    foodTimes[i] = foodTransforms[i].Find($"time").GetComponent<TMP_Text>();
                }

                UpdateRotation();

                // Stuff to remove / hide
                foodPanel.Find("Health").gameObject.SetActive(false);
                foodPanel.Find("darken").gameObject.SetActive(false);
                foodPanel.Find("healthicon").gameObject.SetActive(false);

                // hide the fork icon. mistlands renamed this one, probably from editor dropping a new version into the scene (might also explain why the armor icon had a fork icon)
                foodPanel.Find("foodicon (1)").gameObject.SetActive(false);

                foodPanel.position = Hud.instance.m_gpRoot.position;
                foodPanel.position += new Vector3(-foodPanel.sizeDelta.x / 4, foodPanel.sizeDelta.x / 2);
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(FoodBar)}.{nameof(Create)}() {e.Message} {e.StackTrace}");
                if (foodPanel != null) UnityEngine.Object.Destroy(foodPanel.gameObject);
                foodPanel = null;
            }
        }

        // based on HUD.UpdateFood()
        public static void Update(Player player)
        {
            try
            {
                if (foodPanel != null)
                {
                    List<Player.Food> foods = player.GetFoods();
                    float baseHP = player.GetBaseFoodHP() / 25f * 32f;
                    foodBaseBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, baseHP);
                    float barLength = baseHP;

                    for (int i = 0; i < Hud.instance.m_foodBars.Length; i++)
                    {
                        Image foodBar = foodBars[i];
                        Image foodIcon = foodIcons[i];
                        TMP_Text foodTime = foodTimes[i];

                        if (i < foods.Count)
                        {
                            foodBar.gameObject.SetActive(true);
                            Player.Food food = foods[i];
                            foodIcon.gameObject.SetActive(true);
                            foodIcon.sprite = food.m_item.GetIcon();

                            if (food.CanEatAgain())
                            {
                                foodIcon.color = new Color(1f, 1f, 1f, 0.7f + Mathf.Sin(Time.time * 5f) * 0.3f);
                            }
                            else
                            {
                                foodIcon.color = Color.white;
                            }

                            foodTime.gameObject.SetActive(true);
                            foodTime.fontSize = customFoodBarTextSize.Value;

                            if (food.m_time >= 60f)
                            {
                                int minutes = Mathf.CeilToInt(food.m_time / 60f);
                                if (BarHelper.TryUpdateShownValue(foodTime, ((long)minutes << 1) | 1))
                                {
                                    foodTime.text = minutes + "m";
                                }
                                foodTime.color = Color.white;
                            }
                            else
                            {
                                int seconds = Mathf.FloorToInt(food.m_time);
                                if (BarHelper.TryUpdateShownValue(foodTime, (long)seconds << 1))
                                {
                                    foodTime.text = seconds + "s";
                                }
                                foodTime.color = new Color(1f, 1f, 1f, 0.4f + Mathf.Sin(Time.time * 10f) * 0.6f);
                            }
                        }
                        else
                        {
                            foodBar.gameObject.SetActive(false);
                            foodIcon.gameObject.SetActive(false);
                            foodTime.gameObject.SetActive(false);
                        }
                    }

                    float size = Mathf.Ceil(player.GetMaxHealth() / 25f * 32f);
                    foodBarRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size);
                }
            }
            catch (Exception e)
            {
                BetterUI.Main.log.LogError($"{nameof(FoodBar)}.{nameof(Update)}() {e.Message} {e.StackTrace}");
            }
        }
    }
}