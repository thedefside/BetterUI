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
    private static string? pendingText;
    private static WarningPopup? recapPopup;
    private static TMP_Text? formattedBody;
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

        pendingText = null;
        if (!Main.showDeathRecap.Value)
            return;
        if (!UnifiedPopup.IsAvailable())
        {
            Main.log.LogWarning("Death recap popup unavailable; using the normal death screen.");
            return;
        }

        HitData hit = __instance.m_lastHit;
        var text = new StringBuilder();
        text.Append("Killed by: ").AppendLine(GetCause(hit));
        text.Append("World day: ").AppendLine(EnvMan.instance.GetDay().ToString());
        text.Append("Days survived: ").AppendLine(Game.instance.GetPlayerProfile()
            .GetStat(PlayerStatType.ConsecutiveDaysSurvived, DifficultyRequirement.RawStats).ToString("0"));
        text.Append("Max health: ").AppendLine(__instance.GetMaxHealth().ToString("0.#"));

        var foods = new List<string>();
        foreach (Player.Food food in __instance.GetFoods())
            foods.Add(Localization.instance.Localize(food.m_item.m_shared.m_name));
        text.Append("Food: ").AppendLine(foods.Count == 0 ? "None" : string.Join(", ", foods));
        text.AppendLine("\nKilling blow:");
        bool hasDamage = hit != null && AppendDamage(text, hit.m_damage);
        float worldLevelBonus = hit == null ? 0f : hit.GetTotalDamage() - hit.m_damage.GetTotalDamage();
        if (worldLevelBonus > 0f)
        {
            if (hasDamage)
                text.AppendLine();
            text.Append("World level bonus: ").Append(worldLevelBonus.ToString("0.#"));
            hasDamage = true;
        }
        if (!hasDamage)
            text.Append("Unknown");
        pendingText = text.ToString();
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
            return stars > 0 && !attacker.IsPlayer() ? $"{stars} Star {name}" : name;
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

    private static bool AppendDamage(StringBuilder text, HitData.DamageTypes damage)
    {
        bool any = false;
        void Add(string name, float value)
        {
            if (value <= 0f)
                return;
            if (any)
                text.AppendLine();
            text.Append(name).Append(": ").Append(value.ToString("0.#"));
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
        return pendingText == null || type != MessageHud.MessageType.Center || msg != "$msg_youdied";
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Game), "_RequestRespawn")]
    private static bool ShowBeforeRespawn(Game __instance)
    {
        if (pendingText == null || !__instance.m_respawnAfterDeath)
            return true;

        if (recapPopup != null)
            return false;

        if (!UnifiedPopup.IsAvailable())
        {
            Main.log.LogWarning("Death recap popup unavailable; continuing with the normal respawn.");
            pendingText = null;
            return true;
        }

        recapPopup = new WarningPopup(Localization.instance.Localize("$msg_youdied"), pendingText, () =>
        {
            pendingText = null;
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
        if (popup != recapPopup)
            return;

        __instance.buttonCenterText.text = "Respawn";
        formattedBody = __instance.bodyText;
        previousAutoSizing = formattedBody.enableAutoSizing;
        previousMinSize = formattedBody.fontSizeMin;
        previousFontSize = formattedBody.fontSize;
        previousAlignment = formattedBody.alignment;
        formattedBody.enableAutoSizing = true;
        formattedBody.fontSizeMin = 12f;
        formattedBody.alignment = TextAlignmentOptions.Left;
    }

    private static void RestoreBodyStyle()
    {
        if (formattedBody != null)
        {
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
        pendingText = null;
        recapPopup = null;
        RestoreBodyStyle();
    }
}
