using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Runtime.CompilerServices;

namespace BetterUI.Patches;

class XPNotification
{
    public static void Show(Skills.Skill skill, float factor)
    {
        if (skill.m_level >= 100) return;

        if (Main.skipRunningSkillNotifications.Value && skill.m_info.m_skill == Skills.SkillType.Run)
        {
            return;
        }

        string notif_str = $"$skill_{skill.m_info.m_skill.ToString().ToLower()}: {skill.GetLevelPercentage():P2}";

        if (Main.extendedXPNotification.Value)
        {
            float acc = (float)Math.Round(skill.m_accumulator * 100f) / 100f;
            float max = (float)Math.Round(skill.GetNextLevelRequirement() * 100f) / 100f;
            notif_str += $" (+{skill.m_info.m_increseStep * factor})\n[{acc}/{max}]";
        }

        // ShowMessage localizes the whole notice before it queues it.
        GameClasses.TopLeftNotifications.ShowSkillProgress(
            skill.m_info.m_skill, $"<size={Main.notificationTextSizeXP.Value}>{notif_str}</size>");
    }
}

class SkillUI
{
    private const float Padding = 0.15f;

    private sealed class Row
    {
        public readonly TMP_Text Name;
        public readonly TMP_Text Level;
        public readonly TMP_Text Bonus;
        public readonly GuiBar Progress;
        public readonly GameObject Total;
        public readonly GameObject Current;
        public readonly RectTransform ProgressRoot;
        public readonly Vector2 Size;
        public readonly Vector2 Position;
        public readonly Vector2 LevelPosition;
        public readonly float NameSize;
        public readonly bool TotalVisible;
        public readonly bool CurrentVisible;

        public Row(GameObject element)
        {
            Transform root = element.transform;
            Name = Utils.FindChild(root, "name").GetComponent<TMP_Text>();
            Level = Utils.FindChild(root, "leveltext").GetComponent<TMP_Text>();
            Bonus = Utils.FindChild(root, "bonustext").GetComponent<TMP_Text>();
            Progress = Utils.FindChild(root, "levelbar").GetComponent<GuiBar>();
            Total = Utils.FindChild(root, "levelbar_total").gameObject;
            Current = Utils.FindChild(root, "currentlevel").gameObject;
            ProgressRoot = (RectTransform)Progress.m_bar.parent;
            Size = ProgressRoot.sizeDelta;
            Position = ProgressRoot.anchoredPosition;
            LevelPosition = Level.rectTransform.anchoredPosition;
            NameSize = Name.fontSize;
            TotalVisible = Total.activeSelf;
            CurrentVisible = Current.activeSelf;
        }

        public void Restore()
        {
            Name.fontSize = NameSize;
            ProgressRoot.sizeDelta = Size;
            ProgressRoot.anchoredPosition = Position;
            Level.rectTransform.anchoredPosition = LevelPosition;
            Total.SetActive(TotalVisible);
            Current.SetActive(CurrentVisible);
        }
    }

    private static readonly ConditionalWeakTable<GameObject, Row> rows = new();

    public static void RestoreRows(SkillsDialog dialog)
    {
        foreach (GameObject element in dialog.m_elements)
        {
            if (!rows.TryGetValue(element, out Row row))
                continue;
            row.Restore();
            rows.Remove(element);
        }
    }

    public static void UpdateDialog(SkillsDialog dialog, Player player)
    {
        Skills skills = player.GetSkills();
        List<Skills.Skill> skillList = skills.GetSkillList();
        int count = Math.Min(skillList.Count, dialog.m_elements.Count);
        int textSize = Main.skillUITextSize.Value;
        for (int i = 0; i < count; i++)
        {
            Skills.Skill skill = skillList[i];
            GameObject element = dialog.m_elements[i];
            if (!element.activeSelf)
                continue;

            if (!rows.TryGetValue(element, out Row row))
            {
                row = new Row(element);
                rows.Add(element, row);
            }

            // Vanilla owns the rows, navigation, localized names, icons and tooltips.
            ((RectTransform)element.transform).anchoredPosition = new Vector2(0f, (-i - Padding) * dialog.m_spacing);
            row.Name.text = $"{row.Name.text}\n<size={textSize - 2}>Lvl: {(int)skill.m_level}</size>";
            if (row.Bonus.gameObject.activeSelf)
                row.Name.text += $" <size={textSize - 2}><color=#00ffffff>{row.Bonus.text}</color></size>";
            row.Name.fontSize = textSize;
            row.Bonus.gameObject.SetActive(false);
            row.Total.SetActive(false);
            row.Current.SetActive(false);

            float progress = skill.GetLevelPercentage();
            float xp = (float)Math.Round(skill.m_accumulator * 100f) / 100f;
            row.Level.text = $"<size={textSize - 4}>{xp} ({progress * 100f:0.##}%)</size>";
            row.Progress.SetValue(progress);
            row.ProgressRoot.sizeDelta = row.Size + new Vector2(0f, 4f);
            row.ProgressRoot.anchoredPosition = new Vector2(-4f, 0f);
            row.Level.rectTransform.anchoredPosition = row.LevelPosition + new Vector2(0f, 2f);
        }

        float size = Mathf.Max(dialog.m_baseListSize, (count + Padding) * dialog.m_spacing);
        dialog.m_listRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
        dialog.m_totalSkillText.text =
            $"<color=#ffa500ff>{skills.GetTotalSkill():0}</color><color=#ffffffff> / </color><color=#ffa500ff>{skills.GetTotalSkillCap():0}</color>";
    }
}
