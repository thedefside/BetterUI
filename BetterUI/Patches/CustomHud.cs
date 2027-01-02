using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUI.Patches;

internal static class CustomHud
{
    public static List<HudElement> elements;
    public static Dictionary<Groups, Transform> roots = new Dictionary<Groups, Transform>();
    public static Dictionary<Groups, Transform> templates = new Dictionary<Groups, Transform>();
    private static Transform hudRoot;
    private static Transform invRoot;
    private static Transform baseRoot;
    private static GameObject grid;
    private static readonly Dictionary<string, RectTransform> templateRects = new();
    private static readonly Vector3[] hintCorners = new Vector3[4];
    private static bool hintBoundsWarning;
    public static readonly string templateSuffix = "_template";

    // In the future give users ability to add new elements?
    private static readonly Element[] supportedElements =
    {
        new Element("HotKeyBar", Groups.HudRoot),
        new Element("BuildHud", Groups.HudRoot, "BuildHud/SelectedInfo"),
        new Element("MiniMap", Groups.HudRoot, "MiniMap/small"),
        new Element("GuardianPower", Groups.HudRoot),
        new Element("StatusEffects", Groups.HudRoot),
        new Element("SaveIcon", Groups.HudRoot),
        new Element("BadConnectionIcon", Groups.HudRoot),
        new Element("BuildHints", Groups.HudRoot, "KeyHints/BuildHints"),
        new Element("CombatHints", Groups.HudRoot, "KeyHints/CombatHints"),
        new Element("Player", Groups.Inventory, "Player", "PlayerInventory"),
        new Element("Container", Groups.Inventory, "Container", "ChestContainer"),
        new Element("Info", Groups.Inventory, "Info", "UITab"),
        new Element("Crafting", Groups.Inventory, "Crafting", "CraftingWindow"),
        new Element(CustomBars.HealthBar.objectName, Groups.HudRoot, CustomBars.HealthBar.objectName, "HP Bar"),
        new Element(CustomBars.FoodBar.objectName, Groups.HudRoot, CustomBars.FoodBar.objectName, "Food Bar"),
        new Element(CustomBars.StaminaBar.objectName, Groups.HudRoot, CustomBars.StaminaBar.objectName, "Stamina Bar"),
        new Element(CustomBars.EitrBar.objectName, Groups.HudRoot, CustomBars.EitrBar.objectName, "Eitr Bar"),
        new Element(CustomBars.AdrenalineBar.objectName, Groups.HudRoot, CustomBars.AdrenalineBar.objectName, "Adrenaline Bar"),
        new Element(CustomBars.InventoryCapacityBar.objectName, Groups.HudRoot, CustomBars.InventoryCapacityBar.objectName, "Inventory Capacity"),
        new Element(FollowerHud.objectName, Groups.HudRoot, FollowerHud.objectName, "Followers"),
        new Element("QuickSlots", Groups.HudRoot, "QuickSlotsHotkeyBar", "QuickSlots"),
        new Element("BossHud", Groups.HudRoot, "EnemyHud/HudRoot/HudBaseBoss", "Boss Health Bar")
        //new Element("QuickSlotsHotkeyBar", Groups.HudRoot, "healthpanel/Health/QuickSlotsHotkeyBar", "QuickSlotsHotkey"),
        //new Element("QuickSlotGrid", Groups.Inventory, "Player/QuickSlotGrid", "QuickSlots"),
        //new Element("EquipmentSlotGrid", Groups.Inventory, "Player/EquipmentSlotGrid", "EquipmentSlots"),
    };

    // If new items are added to mandatory items, check if user has them - if not add them.
    public static void Load(Hud hud)
    {
        try
        {
            hudRoot = hud.transform.Find("hudroot");
            invRoot = InventoryGui.instance.transform.Find("root"); // Issue, this element is hidden when inventory is closed
            Transform newBaseRoot = MessageHud.instance.transform; // This layer will be projected over other UI elements
            if (baseRoot != newBaseRoot)
                templateRects.Clear();
            baseRoot = newBaseRoot;
            CreateGrid();

            roots[Groups.HudRoot] = hudRoot;
            roots[Groups.Inventory] = invRoot;

            if (Main.uiData.Value == "none" || Main.uiData.Value == "")
            {
                Helpers.DebugLine($"User has no uiData. Creating basic template.");
                elements = new List<HudElement>();
            }
            else
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(Main.uiData.Value);
                    elements = (List<HudElement>)bytes.DeSerialize(); // Risky, as we trust the data is valid?
                    Helpers.DebugLine($"User has {elements.Count} ui elements set.");
                }
                catch
                {
                    Helpers.DebugLine($"FAILED to DeSerialize uiData: {Main.uiData.Value}");
                }

                foreach (HudElement item in elements)
                {
                    item.OnAfterDeserialize();
                }
            }

            HudElement capacity = elements.Find(e => e.Name == CustomBars.InventoryCapacityBar.objectName);
            if (capacity != null)
                CustomBars.InventoryCapacityBar.CheckSavedPosition(capacity.Position);

            foreach (Element e in supportedElements)
            {
                if (!elements.Exists(he => he.Name == e.Name))
                {
                    Helpers.DebugLine($"Adding to elements: {e.Name} with path: {e.LocationPath}");
                    elements.Add(new HudElement(e.Name, e.DisplayName, e.Group, e.LocationPath, Vector2.zero));
                }
            }

            CreateTemplates();
        }
        catch (Exception e)
        {
            Helpers.DebugLine($"Issue while CustomHud Load. {e.Message}", true, true);
        }
    }

    public static void Save()
    {
        try
        {
            // Before saving, check if unset elements -> no need to save them.
            List<HudElement> savedElements = elements.FindAll(e => e.Position != Vector2.zero);
            byte[] bytes = savedElements.Serialize();
            Helpers.DebugLine($"uiData bytes: {bytes.Length}");
            string base64String = Convert.ToBase64String(bytes);
            Main.uiData.Value = base64String;
        }
        catch (Exception e)
        {
            Helpers.DebugLine($"FAILED to Save: {e.Message}");
        }
    }

    public static void ShowTemplates(bool show, int activeLayer)
    {
        if (grid != null) grid.SetActive(show);
        // Try to find reason on using this?
        //roots.TryGetValue((Groups)activeLayer, out Transform activeTemplate);

        foreach (HudElement e in elements)
        {
            RectTransform original = LocateRectTransform(e.Group, e.Path);
            bool customBar = e.Name == CustomBars.InventoryCapacityBar.objectName ||
                e.Name == CustomBars.HealthBar.objectName || e.Name == CustomBars.FoodBar.objectName ||
                e.Name == CustomBars.StaminaBar.objectName || e.Name == CustomBars.EitrBar.objectName ||
                e.Name == CustomBars.AdrenalineBar.objectName || e.Name == FollowerHud.objectName;
            if ((Groups)activeLayer == e.Group && (!customBar || (original != null && original.gameObject.activeSelf)))
            {
                RectTransform rt = LocateTemplateRect(e.Name);
                if (rt)
                {
                    rt.gameObject.SetActive(show);
                }
            }
            else
            {
                RectTransform rt = LocateTemplateRect(e.Name);
                if (rt)
                {
                    rt.gameObject.SetActive(false);
                }
            }
        }

        if (!show) Save();
    }

    public static void UpdatePosition(string name, Vector2 posChange)
    {
        HudElement element = elements.Find(e => e.Name == name);

        if (element.Name == name)
        {
            element.Position += posChange;

            if (element.Group == Groups.Inventory)
            {
                Vector2 newPos = (Vector2)Camera.main.ScreenToViewportPoint(posChange);

                element.AnchorMin += newPos;
                element.AnchorMax += newPos;
            }

            // Update element & template position
            PositionTemplate(element);
        }
    }

    public static void UpdateScaleAndDimensions(string name, Vector2 dimensionChanges, float scaleChange)
    {
        HudElement element = elements.Find(e => e.Name == name);

        if (element.Name == name)
        {
            if (scaleChange != 0f)
            {
                element.ChangeScale(scaleChange);
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{element.DisplayName} size: {element.Scale}");
            }

            if (dimensionChanges != Vector2.zero)
            {
                element.ChangeXDims(dimensionChanges.x);
                element.ChangeYDims(dimensionChanges.y);
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{element.DisplayName} dimensions: ({element.XDimensions},{element.YDimensions})");
                // Update element & template position
                PositionTemplate(element);
            }
        }
        else
        {
            Helpers.DebugLine($"Invalid call when updating element: {name}", true, true);
        }
    }

    private static void PositionTemplate(HudElement e)
    {
        try
        {
            RectTransform rt = LocateRectTransform(e.Group, e.Path); // Original object
            RectTransform tt = LocateTemplateRect(e.Name); // Your generated template
            //Helpers.DebugLine($"{rt} {rt.anchorMin} {e.GetPosition()}");
            if (rt && tt)
            {
                // Add special handling for BossHud
                if (e.Name == "BossHud")
                {
                    // Update the original template that gets cloned
                    rt.anchoredPosition = e.Position;
                    rt.localScale = new Vector3(e.Scale * e.XDimensions, e.Scale * e.YDimensions);

                    // Update any existing boss huds in the scene
                    EnemyHud enemyHud = EnemyHud.m_instance;
                    if (enemyHud != null)
                    {
                        foreach (var hudPair in enemyHud.m_huds)
                        {
                            if (hudPair.Key.IsBoss())
                            {
                                var bossRT = hudPair.Value.m_gui.GetComponent<RectTransform>();
                                if (bossRT)
                                {
                                    bossRT.anchoredPosition = e.Position;
                                    bossRT.localScale = new Vector3(e.Scale * e.XDimensions, e.Scale * e.YDimensions);
                                }
                            }
                        }
                    }
                }

                if (e.Group == Groups.Inventory)
                {
                    float gameScale = GuiScaler.m_largeGuiScale;
                    //Helpers.DebugLine($"\n{e.GetPosition()}\n{gameScale}\n{Camera.main.ViewportToScreenPoint(e.GetAnchorMin())}\n{tt.position}");
                    //Helpers.DebugLine($"\n{e.GetPosition() / gameScale}");
                    // Original object are moved by anchors
                    Vector3 cPos = Camera.main.ViewportToScreenPoint(e.AnchorMax);
                    Vector2 ePos = e.Position;

                    rt.anchorMin = e.AnchorMin;
                    rt.anchorMax = e.AnchorMax;
                    tt.anchoredPosition = e.Position / gameScale;
                }
                else
                {
                    rt.anchoredPosition = e.Position;
                    if (!IsHint(e.Name)) tt.anchoredPosition = e.Position;
                }

                rt.localScale = new Vector3(e.Scale * e.XDimensions, e.Scale * e.YDimensions);
                if (IsHint(e.Name))
                    RefreshHintTemplates();
                else
                    tt.localScale = rt.localScale;
            }
        }
        catch
        {
            Helpers.DebugLine($"PositionTemplate Catch: {e.Name}");
        }
    }

    public static RectTransform LocateRectTransform(Groups group, string path)
    {
        try
        {
            roots.TryGetValue(group, out Transform parent);
            // We change parent to Inventory root
            if (group == Groups.Inventory) parent = InventoryGui.instance.transform.Find("root");

            // Special case for BossHud
            if (path.StartsWith("EnemyHud/"))
            {
                Transform ingameGui = hudRoot.parent.parent;
                Transform enemyHud = ingameGui.Find(path);
                if (enemyHud != null)
                {
                    return enemyHud.GetComponent<RectTransform>();
                }
            }

            return parent.Find(path).GetComponent<RectTransform>();
        }
        catch
        {
            return null;
        }
    }

    public static RectTransform LocateTemplateRect(string name)
    {
        if (templateRects.TryGetValue(name, out RectTransform existing) && existing != null)
            return existing;
        RectTransform template = baseRoot != null ? baseRoot.Find($"{name}{templateSuffix}") as RectTransform : null;
        if (template != null) templateRects[name] = template;
        return template;
    }

    public static void PositionTemplates()
    {
        foreach (HudElement e in elements) PositionTemplate(e);
    }

    private static void CreateTemplates()
    {
        foreach (HudElement e in elements)
        {
            try
            {
                RectTransform rt = LocateRectTransform(e.Group, e.Path);
                if (rt != null) CreateTemplate(e, rt);
            }
            catch (Exception ex)
            {
                Main.log.LogWarning($"Cannot create HUD editor template for {e.Name}: {ex.Message}");
            }
        }
    }

    private static void CreateTemplate(HudElement element, RectTransform rt)
    {
        if (element.Position == Vector2.zero)
        {
            element.Position = rt.anchoredPosition;
            if (element.Group == Groups.Inventory)
            {
                element.AnchorMin = rt.anchorMin;
                element.AnchorMax = rt.anchorMax;
            }
        }
        AddTemplateToHud(element, rt);
    }

    public static void RefreshElement(string name, bool editing, int activeLayer)
    {
        if (elements == null) return;
        HudElement element = elements.Find(e => e.Name == name);
        if (element == null) return;
        RectTransform original = LocateRectTransform(element.Group, element.Path);
        if (original == null) return;
        RectTransform template = LocateTemplateRect(name);
        if (template == null)
        {
            CreateTemplate(element, original);
            template = LocateTemplateRect(name);
        }
        PositionTemplate(element);
        if (template != null)
            template.gameObject.SetActive(editing && element.Group == (Groups)activeLayer && original.gameObject.activeSelf);
    }

    private static void AddTemplateToHud(HudElement element, RectTransform rt)
    {
        if (LocateTemplateRect(element.Name) != null)
            return;
        // Should we add these to their own elements? Based on their group?
        // roots.TryGetValue(Groups.HudRoot, out Transform templateRoot); // Everything on hudRoot
        // roots.TryGetValue(element.group, out Transform templateRoot);

        Transform go = UnityEngine.Object.Instantiate(hudRoot.Find("BuildHud/SelectedInfo"), baseRoot);
        go.gameObject.name = $"{element.Name}{templateSuffix}";
        go.Find("selected_piece").gameObject.SetActive(false);
        go.Find("requirements").gameObject.SetActive(false);

        TextMeshProUGUI t = go.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = $"{element.DisplayName}";
        t.font = Hud.instance.m_pieceDescription.font;
        t.fontSize = 20;
        t.alignment = TextAlignmentOptions.CenterGeoAligned;
        go.gameObject.SetActive(false); // Have it hidden when added

        RectTransform templateRT = go.GetComponent<RectTransform>();
        templateRects[element.Name] = templateRT;
        templateRT.pivot = rt.pivot;
        templateRT.anchorMin = rt.anchorMin;
        templateRT.anchorMax = rt.anchorMax;
        templateRT.offsetMin = rt.offsetMin;
        templateRT.offsetMax = rt.offsetMax;
        templateRT.sizeDelta = rt.sizeDelta;
        templateRT.anchoredPosition = rt.anchoredPosition;
        templateRT.position = rt.position;
        templateRT.localEulerAngles = rt.localEulerAngles;
        if (element.Name == "BuildHints" || element.Name == "CombatHints")
        {
            templateRT.anchorMin = templateRT.anchorMax = new Vector2(0.5f, 0.5f);
            templateRT.pivot = new Vector2(0.5f, 0.5f);
        }
        t.enableAutoSizing = true;
    }

    private static bool IsHint(string name) => name == "BuildHints" || name == "CombatHints";

    public static void RefreshHintTemplates()
    {
        if (!(baseRoot is RectTransform canvas)) return;
        RectTransform build = LocateRectTransform(Groups.HudRoot, "KeyHints/BuildHints");
        RectTransform combat = LocateRectTransform(Groups.HudRoot, "KeyHints/CombatHints");
        RectTransform buildTemplate = LocateTemplateRect("BuildHints");
        RectTransform combatTemplate = LocateTemplateRect("CombatHints");
        if (build == null || combat == null || buildTemplate == null || combatTemplate == null) return;

        bool haveBuild = TryGetHintBounds(build, canvas, out Rect buildBounds);
        bool haveCombat = TryGetHintBounds(combat, canvas, out Rect combatBounds);
        if (!haveBuild && !haveCombat)
        {
            if (!hintBoundsWarning)
                Main.log.LogWarning("Cannot measure HUD hint rows; placing editor handles near the bottom right.");
            hintBoundsWarning = true;
            Rect screen = canvas.rect;
            combatBounds = new Rect(screen.xMax - 420f, screen.yMin + 16f, 420f, 40f);
            combatBounds.position += (Vector2)canvas.InverseTransformVector(
                combat.parent.TransformVector(combat.anchoredPosition));
            haveCombat = true;
        }
        else
            hintBoundsWarning = false;
        if (!haveBuild && haveCombat)
        {
            buildBounds = combatBounds;
            buildBounds.position += (Vector2)canvas.InverseTransformVector(build.position - combat.position);
        }
        if (!haveCombat && haveBuild)
        {
            combatBounds = buildBounds;
            combatBounds.position += (Vector2)canvas.InverseTransformVector(combat.position - build.position);
        }

        SetHintTemplateBounds(buildTemplate, canvas, buildBounds);
        SetHintTemplateBounds(combatTemplate, canvas, combatBounds);
    }

    private static bool TryGetHintBounds(RectTransform root, RectTransform canvas, out Rect bounds)
    {
        bounds = default;
        Transform branch = root.Find(ZInput.IsGamepadActive() ? "Gamepad" : "Keyboard");
        if (branch == null) branch = root;
        bool visibleOnly = branch.gameObject.activeInHierarchy;
        bool found = false;
        foreach (Graphic graphic in branch.GetComponentsInChildren<Graphic>(true))
        {
            if (!graphic.enabled || !graphic.gameObject.activeSelf ||
                (visibleOnly && !graphic.gameObject.activeInHierarchy)) continue;
            graphic.rectTransform.GetWorldCorners(hintCorners);
            Vector3 min = canvas.InverseTransformPoint(hintCorners[0]);
            Vector3 max = canvas.InverseTransformPoint(hintCorners[2]);
            Rect item = Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y),
                Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
            if (item.width < 1f || item.height < 1f ||
                item.width > canvas.rect.width * 0.9f || item.height > canvas.rect.height * 0.25f) continue;
            if (!found)
            {
                bounds = item;
                found = true;
            }
            else
            {
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, item.xMin), Mathf.Min(bounds.yMin, item.yMin),
                    Mathf.Max(bounds.xMax, item.xMax), Mathf.Max(bounds.yMax, item.yMax));
            }
        }
        return found;
    }

    private static void SetHintTemplateBounds(RectTransform template, RectTransform canvas, Rect bounds)
    {
        template.localScale = Vector3.one;
        template.anchoredPosition = bounds.center - canvas.rect.center;
        template.sizeDelta = new Vector2(Mathf.Max(60f, bounds.width), Mathf.Max(24f, bounds.height));
    }

    private static void CreateGrid()
    {
        Transform existing = baseRoot.Find("BetterUI HUD Edit Grid");
        if (existing != null)
            grid = existing.gameObject;
        else
        {
            grid = new GameObject("BetterUI HUD Edit Grid", typeof(RectTransform), typeof(CanvasRenderer), typeof(HudEditGrid));
            RectTransform rect = grid.GetComponent<RectTransform>();
            rect.SetParent(baseRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            grid.GetComponent<HudEditGrid>().raycastTarget = false;
        }
        grid.transform.SetAsFirstSibling();
        grid.SetActive(false);
    }
}

internal sealed class HudEditGrid : MaskableGraphic
{
    private const float Spacing = 50f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        Vector2 center = bounds.center;
        AddLine(mesh, new Rect(center.x - 1.5f, bounds.yMin, 3f, bounds.height), 150);
        AddLine(mesh, new Rect(bounds.xMin, center.y - 1.5f, bounds.width, 3f), 150);

        for (int step = 1; step * Spacing < bounds.width / 2f; step++)
        {
            float width = step % 2 == 0 ? 2f : 1f;
            byte alpha = step % 2 == 0 ? (byte)100 : (byte)50;
            float offset = step * Spacing;
            AddLine(mesh, new Rect(center.x + offset - width / 2f, bounds.yMin, width, bounds.height), alpha);
            AddLine(mesh, new Rect(center.x - offset - width / 2f, bounds.yMin, width, bounds.height), alpha);
        }
        for (int step = 1; step * Spacing < bounds.height / 2f; step++)
        {
            float width = step % 2 == 0 ? 2f : 1f;
            byte alpha = step % 2 == 0 ? (byte)100 : (byte)50;
            float offset = step * Spacing;
            AddLine(mesh, new Rect(bounds.xMin, center.y + offset - width / 2f, bounds.width, width), alpha);
            AddLine(mesh, new Rect(bounds.xMin, center.y - offset - width / 2f, bounds.width, width), alpha);
        }
    }

    private static void AddLine(VertexHelper mesh, Rect line, byte alpha)
    {
        int first = mesh.currentVertCount;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = new Color32(255, 255, 255, alpha);
        vertex.position = new Vector3(line.xMin, line.yMin);
        mesh.AddVert(vertex);
        vertex.position = new Vector3(line.xMin, line.yMax);
        mesh.AddVert(vertex);
        vertex.position = new Vector3(line.xMax, line.yMax);
        mesh.AddVert(vertex);
        vertex.position = new Vector3(line.xMax, line.yMin);
        mesh.AddVert(vertex);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
