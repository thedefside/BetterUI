using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterUI.GameClasses;

[HarmonyPatch]
internal static class DeathRecap
{
    private sealed class RecapContent
    {
        internal readonly string Cause;
        internal readonly string Damage;
        internal readonly string Stats;

        internal RecapContent(string cause, string damage, string stats)
        {
            Cause = cause;
            Damage = damage;
            Stats = stats;
        }

        internal string Text => Cause + "\n" + Damage + "\n\n" + Stats;
    }

    private static RecapContent? pendingRecap;
    private static WarningPopup? recapPopup;
    private static TMP_Text? formattedBody;
    private static readonly List<GameObject> recapTextObjects = new List<GameObject>();
    private static bool previousBodyEnabled;
    private static bool previousAutoSizing;
    private static float previousMinSize;
    private static float previousFontSize;
    private static TextAlignmentOptions previousAlignment;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
    private static void CaptureDeath(Player __instance)
    {
        if (__instance != Player.m_localPlayer || !__instance.m_nview.IsOwner())
            return;

        pendingRecap = null;
        if (!Main.showDeathRecap.Value)
            return;
        if (!UnifiedPopup.IsAvailable())
        {
            Main.log.LogWarning("Death recap popup unavailable; using the normal death screen.");
            return;
        }

        HitData hit = __instance.m_lastHit;
        string cause = "Killed by: " + EmphasizeValue(GetCause(hit));
        var damage = new StringBuilder("Killing blow:\n");
        bool hasDamage = hit != null && AppendDamage(damage, hit.m_damage);
        float worldLevelBonus = hit == null ? 0f : hit.GetTotalDamage() - hit.m_damage.GetTotalDamage();
        if (worldLevelBonus > 0f)
        {
            if (hasDamage)
                damage.AppendLine();
            damage.Append("World level bonus: ").Append(EmphasizeValue(worldLevelBonus.ToString("0.#")));
            hasDamage = true;
        }
        if (!hasDamage)
            damage.Append("Unknown");

        PlayerProfile profile = Game.instance.GetPlayerProfile();
        // The game increments this stat immediately after the death prefix runs.
        damage.AppendLine().AppendLine().Append("Total deaths: ").Append((profile
            .GetStat(PlayerStatType.Deaths, DifficultyRequirement.RawStats) + 1f).ToString("0"));

        var foods = new List<string>();
        foreach (Player.Food food in __instance.GetFoods())
            foods.Add(Localization.instance.Localize(food.m_item.m_shared.m_name));

        var stats = new StringBuilder("Character stats:\n");
        stats.Append("Max health: ").AppendLine(__instance.GetMaxHealth().ToString("0.#"));
        stats.Append("Max stamina: ").AppendLine(__instance.GetMaxStamina().ToString("0.#"));
        stats.Append("Armor: ").AppendLine(__instance.GetBodyArmor().ToString("0.#"));
        stats.Append("Days survived: ").AppendLine(profile
            .GetStat(PlayerStatType.ConsecutiveDaysSurvived, DifficultyRequirement.RawStats).ToString("0"));
        stats.Append("Food: ").Append(foods.Count == 0 ? "None" : string.Join(", ", foods));
        pendingRecap = new RecapContent(cause, damage.ToString(), stats.ToString());
    }

    private static string GetCause(HitData? hit)
    {
        if (hit == null)
            return "Unknown";

        Character attacker = hit.GetAttacker();
        if (attacker != null)
        {
            string name = Localization.instance.Localize(attacker.GetHoverName());
            int stars = attacker.GetLevel() - 1;
            return stars > 0 && !attacker.IsPlayer()
                ? FormatStarredName(name, stars)
                : name;
        }

        switch (hit.m_hitType)
        {
            case HitData.HitType.Fall: return "Falling";
            case HitData.HitType.Drowning: return "Drowning";
            case HitData.HitType.Tree: return "Tree";
            case HitData.HitType.Burning: return "Burning";
            case HitData.HitType.Freezing: return "Freezing";
            case HitData.HitType.Poisoned: return "Poison";
            case HitData.HitType.Water: return "Water";
            case HitData.HitType.Smoke: return "Smoke";
            case HitData.HitType.EdgeOfWorld: return "Edge of the world";
            case HitData.HitType.Impact: return "Impact";
            case HitData.HitType.Cart: return "Cart";
            case HitData.HitType.Self: return "Self";
            case HitData.HitType.Structural: return "Falling structure";
            case HitData.HitType.Turret: return "Turret";
            case HitData.HitType.Boat: return "Boat";
            case HitData.HitType.Stalagtite: return "Stalactite";
            case HitData.HitType.Catapult: return "Catapult";
            case HitData.HitType.CinderFire: return "Cinder fire";
            case HitData.HitType.AshlandsOcean: return "Ashlands ocean";
            case HitData.HitType.AshlandsLava: return "Lava";
            case HitData.HitType.Incinerator: return "Incinerator";
            case HitData.HitType.DrawBridge: return "Drawbridge";
            default: return "Unknown";
        }
    }

    private static string FormatStarredName(string name, int stars)
    {
        return $"<color=yellow>{new string('\u2605', stars)}</color> {name}";
    }

    private static string EmphasizeValue(string value)
    {
        return $"<size=125%><b>{value}</b></size>";
    }

    private static bool AppendDamage(StringBuilder text, HitData.DamageTypes damage)
    {
        bool any = false;
        void Add(string name, float value)
        {
            if (value <= 0f)
                return;
            if (any)
                text.AppendLine();
            text.Append(name).Append(": ").Append(EmphasizeValue(value.ToString("0.#")));
            any = true;
        }

        Add("Damage", damage.m_damage);
        Add("Blunt", damage.m_blunt);
        Add("Slash", damage.m_slash);
        Add("Pierce", damage.m_pierce);
        Add("Chop", damage.m_chop);
        Add("Pickaxe", damage.m_pickaxe);
        Add("Fire", damage.m_fire);
        Add("Frost", damage.m_frost);
        Add("Lightning", damage.m_lightning);
        Add("Poison", damage.m_poison);
        Add("Spirit", damage.m_spirit);
        Add("Non-player", damage.m_nonPlayer);
        return any;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Player), nameof(Player.Message))]
    private static bool HideDeathMessage(MessageHud.MessageType type, string msg)
    {
        return pendingRecap == null || type != MessageHud.MessageType.Center || msg != "$msg_youdied";
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Game), "_RequestRespawn")]
    private static bool ShowBeforeRespawn(Game __instance)
    {
        if (pendingRecap == null || !__instance.m_respawnAfterDeath)
            return true;

        if (recapPopup != null)
            return false;

        if (!UnifiedPopup.IsAvailable())
        {
            Main.log.LogWarning("Death recap popup unavailable; continuing with the normal respawn.");
            pendingRecap = null;
            return true;
        }

        recapPopup = new WarningPopup(Localization.instance.Localize("$msg_youdied"), pendingRecap.Text, () =>
        {
            pendingRecap = null;
            recapPopup = null;
            RestoreBodyStyle();
            UnifiedPopup.Pop();
            if (__instance != null && !__instance.IsShuttingDown())
                __instance.RequestRespawn(0f, true);
        }, false);
        UnifiedPopup.Push(recapPopup);
        UnifiedPopup.SetFocus();
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(UnifiedPopup), "Show")]
    private static void BeforeShowPopup()
    {
        RestoreBodyStyle();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(UnifiedPopup), "Show")]
    private static void StyleRecap(UnifiedPopup __instance, PopupBase popup)
    {
        if (popup != recapPopup || pendingRecap == null)
            return;

        __instance.buttonCenterText.text = "Respawn";
        formattedBody = __instance.bodyText;
        previousBodyEnabled = formattedBody.enabled;
        previousAutoSizing = formattedBody.enableAutoSizing;
        previousMinSize = formattedBody.fontSizeMin;
        previousFontSize = formattedBody.fontSize;
        previousAlignment = formattedBody.alignment;

        if (TryCreateColumns(__instance, pendingRecap))
        {
            formattedBody.enabled = false;
            return;
        }

        Main.log.LogWarning("Cannot fit death recap columns in the popup; using the standard layout.");
        formattedBody.enableAutoSizing = true;
        formattedBody.fontSizeMin = 12f;
        formattedBody.alignment = TextAlignmentOptions.Left;
    }

    private static bool TryCreateColumns(UnifiedPopup popup, RecapContent recap)
    {
        TMP_Text body = popup.bodyText;
        if (!(body.transform.parent is RectTransform parent))
            return false;

        Canvas.ForceUpdateCanvases();
        Rect bodyBounds = GetRelativeRect(parent, body.rectTransform);
        Rect titleBounds = GetRelativeRect(parent, popup.headerText.rectTransform);
        Rect buttonBounds = GetRelativeRect(parent, popup.buttonCenter.GetComponent<RectTransform>());
        if (!TryGetColumnBounds(bodyBounds, titleBounds, buttonBounds,
                out Rect causeBounds, out Rect damageBounds, out Rect statsBounds))
            return false;

        CreateRecapText(body, parent, "BetterUI Death Recap Cause", recap.Cause, causeBounds);
        CreateRecapText(body, parent, "BetterUI Death Recap Damage", recap.Damage, damageBounds);
        CreateRecapText(body, parent, "BetterUI Death Recap Stats", recap.Stats, statsBounds);
        return true;
    }

    private static bool TryGetColumnBounds(Rect body, Rect title, Rect button,
        out Rect cause, out Rect damage, out Rect stats)
    {
        const float padding = 8f;
        float bottom = button.yMax + padding;
        float top = title.yMin - padding;
        float height = top - bottom;
        float columnWidth = body.width - padding;
        float causeHeight = height * 0.22f;
        float columnHeight = height - causeHeight - padding;
        float damageWidth = columnWidth * 0.4f;
        cause = new Rect(body.xMin, top - causeHeight, body.width, causeHeight);
        damage = new Rect(body.xMin, bottom, damageWidth, columnHeight);
        stats = new Rect(body.xMin + damageWidth + padding, bottom, columnWidth - damageWidth, columnHeight);
        return columnWidth > 0f && columnHeight > 0f && causeHeight > 0f;
    }

    private static Rect GetRelativeRect(RectTransform parent, RectTransform target)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 min = parent.InverseTransformPoint(corners[0]);
        Vector3 max = parent.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void CreateRecapText(TMP_Text template, RectTransform parent, string name, string value, Rect bounds)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        recapTextObjects.Add(textObject);
        var rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = bounds.size;
        rect.anchoredPosition = bounds.center - parent.rect.center;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.font = template.font;
        text.fontSharedMaterial = template.fontSharedMaterial;
        text.color = template.color;
        text.fontStyle = template.fontStyle;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = 1f;
        text.fontSizeMax = Mathf.Max(12f, Mathf.Min(template.fontSize, 20f));
        text.raycastTarget = false;
        text.text = value;
    }

    private static void RestoreBodyStyle()
    {
        foreach (GameObject textObject in recapTextObjects)
        {
            if (textObject != null)
            {
                textObject.SetActive(false);
                UnityEngine.Object.Destroy(textObject);
            }
        }
        recapTextObjects.Clear();
        if (formattedBody != null)
        {
            formattedBody.enabled = previousBodyEnabled;
            formattedBody.enableAutoSizing = previousAutoSizing;
            formattedBody.fontSizeMin = previousMinSize;
            formattedBody.fontSize = previousFontSize;
            formattedBody.alignment = previousAlignment;
        }
        formattedBody = null;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Game), "OnDestroy")]
    private static void ClearPending()
    {
        pendingRecap = null;
        recapPopup = null;
        RestoreBodyStyle();
    }
}
