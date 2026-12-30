using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUI.Patches;

internal static class FollowerHud
{
    internal const string objectName = "BetterUI_Followers";
    private const int TileLimit = 20;
    private const int LayoutReferenceTileCount = 10;
    private const float Width = 200f;
    private const float HeaderHeight = 24f;
    private const float TileHeight = 30f;
    private const float TileStep = 33f;
    private const float RefreshInterval = 0.5f;

    [Flags]
    private enum Barrier
    {
        None = 0,
        Protection = 1,
        NorthernVengeance = 2
    }

    private static readonly int protectionStatus = "Staff_shield".GetStableHashCode();
    private static readonly int northernStatus = "Staff_FrostOrbs".GetStableHashCode();
    private static readonly int protectionEffect = "vfx_StaffShield".GetStableHashCode();
    private static readonly int northernEffect = "vfx_FrostOrbs".GetStableHashCode();
    private static readonly string[] creaturePrefixes = { "Wolf", "Skeleton", "Bjorn", "Bear", "Boar", "Moose", "Asksvin" };
    private static readonly string[] trophyPrefabs = { "TrophyWolf", "TrophySkeleton", "TrophyBjorn", "TrophyBjorn", "TrophyBoar", "TrophyMoose", "TrophyAsksvin" };
    private static readonly List<Character> followers = new List<Character>();
    private static readonly Dictionary<ZDOID, Barrier> barriers = new Dictionary<ZDOID, Barrier>();
    private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    private static readonly HashSet<string> missingIcons = new HashSet<string>();
    private static readonly Tile?[] tiles = new Tile?[TileLimit];
    private static readonly Vector3[] corners = new Vector3[4];
    private static Hud? currentHud;
    private static RectTransform? root;
    private static RectTransform? content;
    private static TMP_Text? heading;
    private static int firstLayoutFrame;
    private static int visibleTiles;
    private static int headingCount;
    private static float nextRefresh;
    private static float layoutScale = 1f;
    private static float listBottom;
    private static bool lastEnabled;
    private static bool missingHudWarning;
    private static bool ambiguousFollowWarning;
    private static bool missingSceneWarning;

    internal static void BeginHud(Hud hud)
    {
        if (currentHud != null && currentHud != hud)
            EndHud(currentHud);
        currentHud = hud;
        // Let the HUD canvas complete a frame before measuring its screen bounds.
        firstLayoutFrame = Time.frameCount + 2;
        nextRefresh = 0f;
        missingHudWarning = false;
        ambiguousFollowWarning = false;
        missingSceneWarning = false;
    }

    private static bool Create(Hud hud)
    {
        if (root != null) return true;
        Transform parent = hud.transform.Find("hudroot");
        if (!(parent is RectTransform hudRoot) || hud.m_pieceDescription == null)
        {
            if (!missingHudWarning)
                Main.log.LogWarning("Cannot create follower HUD: the HUD root or text template is unavailable.");
            missingHudWarning = true;
            return false;
        }

        missingHudWarning = false;
        var rootObject = new GameObject(objectName, typeof(RectTransform));
        root = rootObject.GetComponent<RectTransform>();
        root.SetParent(hudRoot, false);
        root.anchorMin = root.anchorMax = new Vector2(1f, 0.5f);
        // Top pivot keeps the panel's top edge fixed, so the list only grows downward.
        root.pivot = new Vector2(1f, 1f);
        PositionDefault(hud, hudRoot, root);
        root.sizeDelta = new Vector2(Width, HeaderHeight + TileStep) * layoutScale;

        content = CreateRect("Content", root);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        heading = CreateText(hud.m_pieceDescription, content, "Heading", 16f);
        heading.fontStyle = FontStyles.Bold;
        heading.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(heading.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, HeaderHeight));

        content.gameObject.SetActive(false);
        lastEnabled = true;
        return true;
    }

    internal static void Update(Hud hud, Player player, bool editorReady, bool editing, int activeLayer)
    {
        if (currentHud != hud)
            BeginHud(hud);
        bool enabled = Main.showFollowerPanel.Value;
        if (root == null)
        {
            if (!enabled || player == null || Time.frameCount < firstLayoutFrame) return;
            if (!Create(hud)) return;
            if (editorReady)
                CustomHud.RefreshElement(objectName, editing, activeLayer);
        }

        if (enabled != lastEnabled)
        {
            root.gameObject.SetActive(enabled);
            if (editorReady)
                CustomHud.RefreshElement(objectName, editing, activeLayer);
            lastEnabled = enabled;
            nextRefresh = 0f;
        }
        if (!enabled) return;

        if (player == null)
        {
            SetVisibleCount(0);
            nextRefresh = 0f;
            return;
        }
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + RefreshInterval;
        RefreshFollowers(player);
    }

    private static void RefreshFollowers(Player player)
    {
        followers.Clear();
        bool uniqueName = HasUniquePlayerName(player);
        string playerName = player.GetPlayerName();
        foreach (Character character in Character.GetAllCharacters())
        {
            if (character == null || character.IsPlayer() || character.m_nview == null ||
                !character.m_nview.IsValid() || character.IsDead())
                continue;
            MonsterAI ai = character.GetComponent<MonsterAI>();
            if (ai == null) continue;

            GameObject target = ai.GetFollowTarget();
            if (target != null)
            {
                if (target != player.gameObject) continue;
            }
            else
            {
                string savedTarget = character.m_nview.GetZDO().GetString(ZDOVars.s_follow, "");
                if (!MatchesSavedTarget(savedTarget, playerName, uniqueName)) continue;
            }
            followers.Add(character);
        }

        followers.Sort(CompareFollowers);
        // Measured from the current top edge, which the player may have moved or rescaled.
        int capacity = VisibleTileCapacity(root!.localPosition.y - listBottom,
            layoutScale * Mathf.Max(0.01f, Mathf.Abs(root.localScale.y)));
        int visibleCount = Math.Min(followers.Count, capacity);
        SetVisibleCount(visibleCount);
        if (visibleCount == 0) return;
        if (headingCount != followers.Count)
        {
            headingCount = followers.Count;
            heading!.text = headingCount == 1 ? "1 Follower" : $"{headingCount} Followers";
        }
        CollectBarriers();
        for (int i = 0; i < visibleCount; i++)
        {
            Character character = followers[i];
            ZDOID id = character.GetZDOID();
            barriers.TryGetValue(id, out Barrier barrier);
            SEMan status = character.GetSEMan();
            if (status != null)
            {
                if (status.HaveStatusEffect(protectionStatus)) barrier |= Barrier.Protection;
                if (status.HaveStatusEffect(northernStatus)) barrier |= Barrier.NorthernVengeance;
            }
            tiles[i]!.Update(character, barrier);
        }
    }

    private static bool HasUniquePlayerName(Player player)
    {
        if (ZNet.instance == null)
        {
            WarnAmbiguousFollow();
            return false;
        }
        string name = player.GetPlayerName();
        ZDOID localId = player.GetZDOID();
        bool foundLocal = false;
        foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
        {
            if (!string.Equals(info.m_name, name, StringComparison.Ordinal)) continue;
            if (info.m_characterID == localId)
                foundLocal = true;
            else
            {
                WarnAmbiguousFollow();
                return false;
            }
        }
        if (!foundLocal) WarnAmbiguousFollow();
        else ambiguousFollowWarning = false;
        return foundLocal;
    }

    private static void WarnAmbiguousFollow()
    {
        if (ambiguousFollowWarning) return;
        Main.log.LogWarning("Cannot identify name-based follower targets uniquely; only confirmed follow targets will be displayed.");
        ambiguousFollowWarning = true;
    }

    private static bool MatchesSavedTarget(string savedTarget, string playerName, bool uniqueName)
    {
        return uniqueName && !string.IsNullOrEmpty(playerName) &&
            string.Equals(savedTarget, playerName, StringComparison.Ordinal);
    }

    private static int CompareFollowers(Character left, Character right)
    {
        return CompareFollowerIds(left.GetZDOID(), right.GetZDOID());
    }

    private static int CompareFollowerIds(ZDOID a, ZDOID b)
    {
        int user = a.UserID.CompareTo(b.UserID);
        return user != 0 ? user : a.ID.CompareTo(b.ID);
    }

    private static void CollectBarriers()
    {
        barriers.Clear();
        if (ZNetScene.instance == null)
        {
            if (!missingSceneWarning)
                Main.log.LogWarning("Cannot inspect networked follower barriers: the network scene is unavailable.");
            missingSceneWarning = true;
            return;
        }
        missingSceneWarning = false;
        var instances = ZNetScene.instance.m_instances;
        foreach (ZDO zdo in instances.Keys)
        {
            Barrier barrier = GetBarrier(zdo.GetPrefab());
            if (barrier == Barrier.None || !instances.TryGetValue(zdo, out ZNetView view) ||
                view == null || !view.IsValid()) continue;
            long user = zdo.GetLong(ZDOVars.s_ownerZDOUserId, 0);
            uint id = (uint)zdo.GetLong(ZDOVars.s_ownerZDOId, 0);
            if (user == 0 || id == 0) continue;
            var owner = new ZDOID(user, id);
            barriers.TryGetValue(owner, out Barrier existing);
            barriers[owner] = existing | barrier;
        }
    }

    private static Barrier GetBarrier(int prefab)
    {
        return prefab == protectionEffect ? Barrier.Protection :
            prefab == northernEffect ? Barrier.NorthernVengeance : Barrier.None;
    }

    private static void SetVisibleCount(int count)
    {
        if (count == visibleTiles || root == null || content == null) return;
        for (int i = count; i < visibleTiles; i++)
            tiles[i]!.SetActive(false);
        for (int i = visibleTiles; i < count; i++)
        {
            tiles[i] ??= new Tile(currentHud!.m_pieceDescription, content, i);
            tiles[i]!.SetActive(true);
        }
        if ((visibleTiles == 0) != (count == 0))
            content.gameObject.SetActive(count > 0);
        visibleTiles = count;
        float height = (HeaderHeight + Math.Max(1, count) * TileStep) * layoutScale;
        if (root.sizeDelta.y != height)
        {
            root.sizeDelta = new Vector2(Width * layoutScale, height);
            RectTransform template = CustomHud.LocateTemplateRect(objectName);
            if (template != null) template.sizeDelta = root.sizeDelta;
        }
    }

    private static void PositionDefault(Hud hud, RectTransform parent, RectTransform panel)
    {
        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera : null;
        if (canvas == null || (canvas.renderMode != RenderMode.ScreenSpaceOverlay && camera == null) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Vector2.zero, camera, out Vector2 min) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width, Screen.height), camera, out Vector2 max))
        {
            Main.log.LogWarning("Cannot measure screen bounds for the follower HUD; using the HUD root bounds.");
            min = parent.rect.min;
            max = parent.rect.max;
        }

        float bottom = min.y + 16f;
        float top = max.y - 16f;
        float middle = (min.y + max.y) * 0.5f;
        if (TryGetVerticalBounds(parent, hud.m_statusEffectListRoot, out float statusMin, out float statusMax) &&
            statusMin > middle && statusMin < top)
            top = statusMin - 12f;
        if (top <= bottom)
        {
            bottom = min.y + 16f;
            top = max.y - 16f;
        }
        layoutScale = DefaultLayoutScale(max.x - min.x, top - bottom);
        listBottom = bottom;
        float referenceHeight = (HeaderHeight + LayoutReferenceTileCount * TileStep) * layoutScale;
        panel.anchoredPosition = new Vector2(max.x - parent.rect.xMax - 20f,
            (bottom + top + referenceHeight) * 0.5f - parent.rect.center.y);
    }

    private static float DefaultLayoutScale(float availableWidth, float availableHeight)
    {
        float widthScale = (availableWidth - 40f) / Width;
        float heightScale = availableHeight / (HeaderHeight + LayoutReferenceTileCount * TileStep);
        return Mathf.Clamp(Mathf.Min(1f, Mathf.Min(widthScale, heightScale)), 0.1f, 1f);
    }

    private static int VisibleTileCapacity(float availableHeight, float scale)
    {
        return Mathf.Clamp(Mathf.FloorToInt((availableHeight / scale - HeaderHeight) / TileStep), 1, TileLimit);
    }

    private static bool TryGetVerticalBounds(RectTransform parent, RectTransform rect, out float min, out float max)
    {
        min = max = 0f;
        if (rect == null) return false;
        rect.GetWorldCorners(corners);
        min = float.MaxValue;
        max = float.MinValue;
        foreach (Vector3 corner in corners)
        {
            float y = parent.InverseTransformPoint(corner).y;
            min = Mathf.Min(min, y);
            max = Mathf.Max(max, y);
        }
        return max - min > 1f;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var image = obj.GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(TMP_Text template, Transform parent, string name, float size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        TMP_Text text = obj.GetComponent<TMP_Text>();
        text.rectTransform.SetParent(parent, false);
        text.font = template.font;
        text.fontSharedMaterial = template.fontSharedMaterial;
        text.fontSize = size * layoutScale;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.richText = false;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position * layoutScale;
        rect.sizeDelta = size * layoutScale;
    }

    private static string? IconPrefab(string prefab)
    {
        if (string.Equals(prefab, "SummonNPC_Summon", StringComparison.OrdinalIgnoreCase))
            return "TrophySkeleton";

        for (int i = 0; i < creaturePrefixes.Length; i++)
        {
            string prefix = creaturePrefixes[i];
            if (string.Equals(prefab, prefix, StringComparison.OrdinalIgnoreCase) ||
                (prefab.Length > prefix.Length && prefab[prefix.Length] == '_' &&
                 prefab.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                return trophyPrefabs[i];
        }
        return null;
    }

    private static string FollowerName(string prefab, string name)
    {
        if (!string.IsNullOrWhiteSpace(name) ||
            !prefab.EndsWith("_spiritcaller", StringComparison.OrdinalIgnoreCase))
            return name;

        switch (IconPrefab(prefab))
        {
            case "TrophyWolf": return "Spirit Wolf";
            case "TrophyBjorn": return "Spirit Bear";
            case "TrophyBoar": return "Spirit Boar";
            case "TrophyMoose": return "Spirit Moose";
            case "TrophyAsksvin": return "Spirit Asksvin";
            default: return "Spirit";
        }
    }

    private static Sprite? GetIcon(string? prefab)
    {
        if (prefab == null) return null;
        if (ObjectDB.instance == null)
        {
            if (missingIcons.Add("ObjectDB"))
                Main.log.LogWarning("Cannot load follower icons: the item database is unavailable.");
            return null;
        }
        missingIcons.Remove("ObjectDB");
        if (icons.TryGetValue(prefab, out Sprite icon) && icon != null) return icon;
        GameObject item = ObjectDB.instance.GetItemPrefab(prefab);
        ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
        icon = drop != null ? drop.m_itemData.GetIcon() : null;
        if (icon == null)
        {
            if (missingIcons.Add(prefab))
                Main.log.LogWarning($"Cannot find follower icon {prefab}; using a generic icon.");
            return null;
        }
        icons[prefab] = icon;
        missingIcons.Remove(prefab);
        return icon;
    }

    internal static void EndHud(Hud hud)
    {
        if (currentHud != hud) return;
        if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        root = null;
        content = null;
        heading = null;
        visibleTiles = 0;
        headingCount = 0;
        currentHud = null;
        followers.Clear();
        barriers.Clear();
        icons.Clear();
        missingIcons.Clear();
        Array.Clear(tiles, 0, tiles.Length);
    }

    private sealed class Tile
    {
        private readonly GameObject tile;
        private readonly Image icon;
        private readonly TMP_Text fallback;
        private readonly TMP_Text name;
        private readonly RectTransform healthFill;
        private readonly GameObject protection;
        private readonly GameObject northern;

        internal Tile(TMP_Text template, RectTransform parent, int index)
        {
            Image background = CreateImage("Follower " + index, parent, new Color(0f, 0f, 0f, 0.35f));
            tile = background.gameObject;
            SetRect(background.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -HeaderHeight - index * TileStep), new Vector2(Width, TileHeight));

            icon = CreateImage("Icon", tile.transform, Color.white);
            icon.preserveAspect = true;
            SetRect(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), Vector2.zero, new Vector2(TileHeight, TileHeight));
            fallback = CreateText(template, icon.transform, "Unknown", 20f);
            fallback.text = "?";
            fallback.alignment = TextAlignmentOptions.Center;
            SetRect(fallback.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            name = CreateText(template, tile.transform, "Name", 14f);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            SetRect(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 1f), new Vector2(34f, -1f), new Vector2(-72f, 20f));

            Image healthBackground = CreateImage("Health", tile.transform, new Color(0.08f, 0.08f, 0.08f, 0.9f));
            SetRect(healthBackground.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 0f), new Vector2(34f, 3f), new Vector2(-38f, 5f));
            Image fill = CreateImage("Fill", healthBackground.transform, new Color(0.3f, 0.8f, 0.3f, 1f));
            healthFill = fill.rectTransform;
            healthFill.anchorMin = Vector2.zero;
            healthFill.anchorMax = Vector2.one;
            healthFill.offsetMin = healthFill.offsetMax = Vector2.zero;

            protection = CreateBadge(template, tile.transform, "P", new Color(0.85f, 0.16f, 0.16f), -21f);
            northern = CreateBadge(template, tile.transform, "N", new Color(0.2f, 0.55f, 1f), -4f);
            tile.SetActive(false);
        }

        internal void SetActive(bool active)
        {
            if (tile.activeSelf != active) tile.SetActive(active);
        }

        internal void Update(Character character, Barrier barrier)
        {
            string prefab = character.m_nview.GetPrefabName();
            Sprite sprite = GetIcon(IconPrefab(prefab));
            bool spirit = prefab.EndsWith("_spiritcaller", StringComparison.OrdinalIgnoreCase);
            icon.sprite = sprite;
            icon.color = spirit ? new Color(1f, 0.5f, 0.8f, 0.65f) : Color.white;
            icon.enabled = sprite != null;
            fallback.gameObject.SetActive(sprite == null);
            name.text = FollowerName(prefab, Localization.instance.Localize(character.GetHoverName()));
            float maxHealth = character.GetMaxHealth();
            float fraction = HealthFraction(character.GetHealth(), maxHealth);
            healthFill.anchorMax = new Vector2(fraction, 1f);
            protection.SetActive((barrier & Barrier.Protection) != 0);
            northern.SetActive((barrier & Barrier.NorthernVengeance) != 0);
        }

        private static GameObject CreateBadge(TMP_Text template, Transform parent, string letter, Color color, float right)
        {
            var obj = new GameObject("Barrier " + letter, typeof(RectTransform), typeof(CanvasRenderer), typeof(FollowerShieldBadge));
            var rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetRect(rect, Vector2.one, Vector2.one, Vector2.one, new Vector2(right, -2f), new Vector2(14f, 17f));
            var graphic = obj.GetComponent<FollowerShieldBadge>();
            graphic.color = color;
            graphic.raycastTarget = false;
            TMP_Text label = CreateText(template, rect, "Label", 11f);
            label.text = letter;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            SetRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            obj.SetActive(false);
            return obj;
        }

        private static float HealthFraction(float health, float maxHealth)
        {
            return maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
        }
    }
}

internal sealed class FollowerShieldBadge : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Color32 c = color;
        mesh.AddVert(new Vector3(r.xMin, r.yMax), c, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMax, r.yMax), c, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMax, r.yMin + r.height * 0.4f), c, Vector2.zero);
        mesh.AddVert(new Vector3(r.center.x, r.yMin), c, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMin, r.yMin + r.height * 0.4f), c, Vector2.zero);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
        mesh.AddTriangle(0, 3, 4);
    }
}
