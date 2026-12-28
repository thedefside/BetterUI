using HarmonyLib;
using System;
using System.Collections;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BetterUI.GameClasses;

[HarmonyPatch(typeof(MessageHud), nameof(MessageHud.ShowMessage))]
internal static class TopLeftNotifications
{
    private enum Kind { Exact, Status, SkillProgress, SkillLevel }

    private sealed class NoticeKey
    {
        public readonly Kind Kind;
        public readonly string? Subject;

        public NoticeKey(Kind kind, string? subject)
        {
            Kind = kind;
            Subject = subject;
        }
    }

    // MsgData is private in the shipped game. Bind the fields and methods once.
    private static readonly Type queueType = AccessTools.Field(typeof(MessageHud), "m_msgQeue").FieldType;
    private static readonly Type entryType = queueType.GetGenericArguments()[0];
    private static readonly AccessTools.FieldRef<object, string> messageText =
        AccessTools.FieldRefAccess<string>(entryType, "m_text");
    private static readonly AccessTools.FieldRef<object, int> messageAmount =
        AccessTools.FieldRefAccess<int>(entryType, "m_amount");
    private static readonly AccessTools.FieldRef<object, Sprite?> messageIcon =
        AccessTools.FieldRefAccess<Sprite?>(entryType, "m_icon");
    private static readonly FastInvokeHandler dequeue = MethodInvoker.GetHandler(AccessTools.Method(queueType, "Dequeue"));
    private static readonly FastInvokeHandler enqueue = MethodInvoker.GetHandler(AccessTools.Method(queueType, "Enqueue"));

    // Keys travel with queued entries and are collected when the HUD releases them.
    private static readonly ConditionalWeakTable<object, NoticeKey> pendingKeys = new();

    [ThreadStatic]
    private static (string? Text, NoticeKey? Key) skillProgress;

    public static void ShowSkillProgress(Skills.SkillType skill, string text)
    {
        MessageHud hud = MessageHud.instance;
        if (hud == null)
            return;

        var previous = skillProgress;
        skillProgress = (text, new NoticeKey(Kind.SkillProgress, "$skill_" + skill.ToString().ToLowerInvariant()));
        try
        {
            hud.ShowMessage(MessageHud.MessageType.TopLeft, text);
        }
        finally
        {
            skillProgress = previous;
        }
    }

    [HarmonyPrefix]
    private static void BeforeShow(MessageHud.MessageType type, string text, ICollection ___m_msgQeue,
        out (int Count, string? Text) __state)
    {
        // Capture the raw text before the game localizes it, so two items with
        // the same translated name cannot accidentally share a total.
        __state = type == MessageHud.MessageType.TopLeft
            ? (___m_msgQeue.Count, text)
            : (-1, null);
    }

    [HarmonyPostfix]
    private static void AfterShow(ICollection ___m_msgQeue, (int Count, string? Text) __state)
    {
        if (__state.Count >= 0 && ___m_msgQeue.Count == __state.Count + 1)
            Coalesce(___m_msgQeue, GetKey(__state.Text));
    }

    private static NoticeKey GetKey(string? text)
    {
        if (ReferenceEquals(text, skillProgress.Text) && skillProgress.Key != null)
            return skillProgress.Key;

        // Vanilla sends these level notices with a skill token before localization.
        const string levelPrefix = "$msg_skillup ";
        if (text != null && text.StartsWith(levelPrefix + "$skill_", StringComparison.Ordinal))
        {
            int separator = text.IndexOf(':', levelPrefix.Length);
            if (separator > levelPrefix.Length)
                return new NoticeKey(Kind.SkillLevel, text.Substring(levelPrefix.Length, separator - levelPrefix.Length));
        }

        switch (text)
        {
            case "$msg_walk $hud_on":
            case "$msg_walk $hud_off":
                return new NoticeKey(Kind.Status, "$msg_walk");
            case "$hud_autopickup:$hud_on":
            case "$hud_autopickup:$hud_off":
                return new NoticeKey(Kind.Status, "$hud_autopickup");
            case "Debug fly:True":
            case "Debug fly:False":
                return new NoticeKey(Kind.Status, "Debug fly");
            case "No placement cost:True":
            case "No placement cost:False":
                return new NoticeKey(Kind.Status, "No placement cost");
        }

        // The gamepad alternate-placement notice is already localized by Player.Update.
        if (text != null && text.Length > 0 && text[0] != '$' && text.IndexOf(' ') >= 0)
        {
            Localization localization = Localization.instance;
            string label = localization.Localize("$hud_altplacement");
            if (text.StartsWith(label, StringComparison.Ordinal)
                && (text == label + " " + localization.Localize("$hud_on")
                    || text == label + " " + localization.Localize("$hud_off")))
                return new NoticeKey(Kind.Status, "$hud_altplacement");
        }

        return new NoticeKey(Kind.Exact, text);
    }

    private static void Coalesce(ICollection queue, NoticeKey key)
    {
        object? incoming = null;
        foreach (object entry in queue)
            incoming = entry;
        if (incoming == null)
            return;
        if (queue.Count == 1)
        {
            pendingKeys.Add(incoming, key);
            return;
        }

        object? match = null;
        object? staleProgress = null;

        foreach (object entry in queue)
        {
            if (ReferenceEquals(entry, incoming))
                break;

            if (!pendingKeys.TryGetValue(entry, out NoticeKey previous) || previous.Subject != key.Subject)
                continue;

            if (key.Kind == Kind.SkillLevel && previous.Kind == Kind.SkillProgress)
                staleProgress = entry;

            if (match == null && key.Kind == previous.Kind && CanMerge(key.Kind, entry, incoming))
                match = entry;
        }

        if (match == null)
            pendingKeys.Add(incoming, key);

        if (match == null && staleProgress == null)
            return;

        if (match != null)
        {
            messageText(match) = messageText(incoming);
            messageIcon(match) = messageIcon(incoming);
            int amount = messageAmount(incoming);
            messageAmount(match) = key.Kind == Kind.Exact && amount > 0 ? messageAmount(match) + amount : amount;
        }

        // Keep the first matching position so a busy stream cannot starve itself.
        int count = queue.Count;
        var argument = new object[1];
        for (int i = 0; i < count; i++)
        {
            object entry = dequeue(queue);
            if (ReferenceEquals(entry, staleProgress) || (match != null && ReferenceEquals(entry, incoming)))
                continue;

            argument[0] = entry;
            enqueue(queue, argument);
        }
    }

    private static bool CanMerge(Kind kind, object previous, object incoming)
    {
        if (kind != Kind.Exact)
            return true;

        if (!ReferenceEquals(messageIcon(previous), messageIcon(incoming)))
            return false;

        int amount = messageAmount(incoming);
        int previousAmount = messageAmount(previous);
        if (amount <= 0)
            return previousAmount == amount;

        return previousAmount > 0 && previousAmount <= int.MaxValue - amount;
    }
}
