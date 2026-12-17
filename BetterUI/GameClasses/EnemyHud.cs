using HarmonyLib;

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUI.GameClasses
{
    [HarmonyPatch(typeof(EnemyHud))]
    public static class BetterEnemyHud
    {

        private const string BossHpPrefix = "BU_bossHPText";
        private const string EnemyHpPrefix = "BU_enemyHpText";
        private const string PlayerHpPrefix = "BU_playerHPText";

        public static readonly float maxDrawDistance = 3f;

        private enum HudKind
        {
            Player,
            Boss,
            Enemy
        }

        /// <summary>
        /// Per-HUD cache. Text is only rebuilt when the displayed values change, and vanilla-owned
        /// objects are hidden once instead of being toggled back off every frame.
        /// </summary>
        private sealed class HudState
        {
            public HudKind kind;
            public Character? character;
            public TextMeshProUGUI? hpText;
            public int hp = int.MinValue;
            public int maxHp = int.MinValue;
            public int hpSize = int.MinValue;
            public string? baseName;
            public string? prefixedName;
            public int nameLevel = int.MinValue;
            public int nameSize = int.MinValue;
            public Graphic[]? alertGraphics;
            public Graphic[]? levelGraphics;
            public bool alertHidden;
            public bool levelHidden;
        }

        // Keyed by the HUD's name label so the UpdateHuds transpiler can reach the state from the text setter call.
        private static readonly ConditionalWeakTable<TMP_Text, HudState> _states = new();
        private static bool _nameSetterPatched;
        private static bool _showLocalPlayerHud;

        [HarmonyPostfix]
        [HarmonyPatch(nameof(EnemyHud.Awake))]
        private static void AwakePostfix(ref EnemyHud __instance)
        {
            float limiter = Mathf.Min(Mathf.Abs(Main.maxShowDistance.Value), maxDrawDistance);
            __instance.m_maxShowDistance *= limiter;
            _showLocalPlayerHud = Main.showLocalPlayerEnemyHud.Value;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(EnemyHud.ShowHud))]
        static void ShowHudPostfix(EnemyHud __instance, Character c)
        {
            if (!Main.customEnemyHud.Value
                || !__instance.m_huds.TryGetValue(c, out EnemyHud.HudData hudData)
                || !hudData.m_name
                || _states.TryGetValue(hudData.m_name, out _)) {
              return;
            }

            HudState state = new HudState
            {
                character = c,
                kind = c.IsPlayer() ? HudKind.Player : c.IsBoss() ? HudKind.Boss : HudKind.Enemy
            };
            _states.Add(hudData.m_name, state);

            RectTransform hpRoot = (hudData.m_gui.transform.Find("Health") as RectTransform);

            if (state.kind == HudKind.Player)
            {
                if (Main.showPlayerHPText.Value)
                {
                    state.hpText = CreateHpText(hudData, PlayerHpPrefix, 3.5f);
                    UpdateHpText(state, Main.playerHPTextSize.Value, false);

                    hpRoot.sizeDelta = new Vector2(hpRoot.sizeDelta.x, hpRoot.sizeDelta.y * 3f);
                    hudData.m_healthFast.m_bar.sizeDelta = new Vector2(hudData.m_healthFast.m_width, hpRoot.sizeDelta.y);
                    hudData.m_healthSlow.m_bar.sizeDelta = new Vector2(hudData.m_healthSlow.m_width, hpRoot.sizeDelta.y);
                }
            }
            else if (state.kind == HudKind.Boss)
            {
                if (Main.showEnemyHPText.Value)
                {
                    // Edits to Boss HP Bar
                    state.hpText = CreateHpText(hudData, BossHpPrefix, 0.0f); // orig.y = 21f
                    UpdateHpText(state, Main.bossHPTextSize.Value, true);
                }
            }
            else
            {
                hudData.m_name.fontSize = Main.enemyNameTextSize.Value;
                if (Main.enemyLevelStyle.Value != Main.EnemyLevelStyle.DefaultStars)
                {
                    hudData.m_name.text = GetPrefixedName(state, hudData.m_name.text);
                }
                if (Main.showEnemyHPText.Value)
                {
                    hpRoot.sizeDelta = new Vector2(hpRoot.sizeDelta.x, hpRoot.sizeDelta.y * 3f);
                    state.hpText = CreateHpText(hudData, EnemyHpPrefix, 7.0f); // orig.y = 21f
                    UpdateHpText(state, Main.enemyHPTextSize.Value, false);
                }
                // Resize and position everything
                SetAlertHidden(state, hudData, Main.useCustomAlertedStatus.Value);
                hudData.m_healthFast.m_bar.sizeDelta = new Vector2(hudData.m_healthFast.m_width, hpRoot.sizeDelta.y);
                hudData.m_healthSlow.m_bar.sizeDelta = new Vector2(hudData.m_healthSlow.m_width, hpRoot.sizeDelta.y);
                if (hudData.m_healthFastFriendly)
                {
                    hudData.m_healthFastFriendly.m_bar.sizeDelta = new Vector2(hudData.m_healthFastFriendly.m_bar.sizeDelta.x, hpRoot.sizeDelta.y);
                }

                SetLevelHidden(state, hudData, Main.enemyLevelStyle.Value == Main.EnemyLevelStyle.PrefixLevelNumber);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(EnemyHud.UpdateHuds))]
        static void UpdateHudsPostfix(EnemyHud __instance)
        {
            if (!Main.customEnemyHud.Value) return;

            // Vanilla UpdateHuds has already validated, positioned and removed HUDs this frame.
            bool showPlayerHp = Main.showPlayerHPText.Value;
            bool showEnemyHp = Main.showEnemyHPText.Value;
            bool customAlerted = Main.useCustomAlertedStatus.Value;
            Main.EnemyLevelStyle levelStyle = Main.enemyLevelStyle.Value;
            bool hideLevelStars = levelStyle == Main.EnemyLevelStyle.PrefixLevelNumber;

            foreach (KeyValuePair<Character, EnemyHud.HudData> keyValuePair in __instance.m_huds)
            {
                EnemyHud.HudData value = keyValuePair.Value;

                // Hidden HUDs are skipped; vanilla re-activates them before this postfix runs, so nothing goes stale.
                if (!value.m_gui
                    || !value.m_gui.activeSelf
                    || !value.m_character
                    || !_states.TryGetValue(value.m_name, out HudState state))
                {
                    continue;
                }

                switch (state.kind)
                {
                    case HudKind.Player:
                        if (showPlayerHp)
                        {
                            UpdateHpText(state, Main.playerHPTextSize.Value, false);
                        }
                        break;

                    case HudKind.Boss:
                        if (showEnemyHp)
                        {
                            UpdateHpText(state, Main.bossHPTextSize.Value, true);
                        }
                        break;

                    default:
                        SetAlertHidden(state, value, customAlerted);
                        if (customAlerted)
                        {
                            BaseAI ai = value.m_character.GetBaseAI();
                            if (ai)
                            {
                                bool aware = ai.HaveTarget();
                                bool alerted = ai.IsAlerted();
                                value.m_name.color = (aware || alerted) ? (alerted ? Color.red : Color.yellow) : Color.white;
                            }
                        }

                        if (showEnemyHp)
                        {
                            UpdateHpText(state, Main.enemyHPTextSize.Value, false);
                        }

                        // Fallback when the UpdateHuds transpiler could not be applied.
                        if (!_nameSetterPatched && levelStyle != Main.EnemyLevelStyle.DefaultStars)
                        {
                            value.m_name.text = GetPrefixedName(state, value.m_name.text);
                        }

                        SetLevelHidden(state, value, hideLevelStars);
                        break;
                }
            }
        }

        /// <summary>
        /// Routes vanilla's per-frame enemy name assignment through <see cref="SetHudName"/> so the level prefix is
        /// applied before the text reaches TextMeshPro. Assigning the plain name and then the prefixed one forced
        /// two text mesh rebuilds per visible enemy every frame.
        /// </summary>
        [HarmonyTranspiler]
        [HarmonyPatch(nameof(EnemyHud.UpdateHuds))]
        static IEnumerable<CodeInstruction> UpdateHudsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo setText = AccessTools.PropertySetter(typeof(TMP_Text), nameof(TMP_Text.text));
            MethodInfo setHudName = AccessTools.Method(typeof(BetterEnemyHud), nameof(SetHudName));
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            bool patched = false;

            for (int i = 1; i < codes.Count; i++)
            {
                if (codes[i].Calls(setText)
                    && codes[i - 1].operand is MethodInfo previous
                    && previous.DeclaringType == typeof(Localization)
                    && previous.Name == nameof(Localization.Localize))
                {
                    codes[i] = new CodeInstruction(OpCodes.Call, setHudName).MoveLabelsFrom(codes[i]);
                    patched = true;
                }
            }

            _nameSetterPatched = patched;
            if (!patched)
            {
                Main.log.LogWarning("EnemyHud.UpdateHuds name assignment not found; using the slower level prefix fallback.");
            }

            return codes;
        }

        static void SetHudName(TMP_Text label, string name)
        {
            if (Main.customEnemyHud.Value
                && Main.enemyLevelStyle.Value != Main.EnemyLevelStyle.DefaultStars
                && _states.TryGetValue(label, out HudState state)
                && state.kind == HudKind.Enemy)
            {
                name = GetPrefixedName(state, name);
            }

            label.text = name;
        }

        private static string GetPrefixedName(HudState state, string? name)
        {
            if (state.prefixedName != null && name == state.prefixedName)
            {
                name = state.baseName ?? string.Empty;
            }

            int level = state.character ? state.character.m_level : 0;
            int size = Main.enemyNameTextSize.Value;

            if (state.prefixedName == null || level != state.nameLevel || size != state.nameSize || name != state.baseName)
            {
                state.baseName = name;
                state.nameLevel = level;
                state.nameSize = size;
                state.prefixedName = $"<size={size}><color=#ffffffff>Lv.{level} </color></size> " + name;
            }

            return state.prefixedName;
        }

        private static TextMeshProUGUI CreateHpText(EnemyHud.HudData hudData, string name, float y)
        {
            TextMeshProUGUI hpText = UnityEngine.Object.Instantiate(hudData.m_name, hudData.m_name.transform.parent);
            hpText.name = name;
            hpText.rectTransform.anchoredPosition = new Vector2(hpText.rectTransform.anchoredPosition.x, y);
            hpText.color = Color.white;
            UnityEngine.Object.Destroy(hpText.GetComponent<Outline>());
            return hpText;
        }

        private static void UpdateHpText(HudState state, int size, bool spaced)
        {
            if (!state.hpText || !state.character)
            {
                return;
            }

            int hp = RoundHp(state.character!.GetHealth());
            int maxHp = RoundHp(state.character.GetMaxHealth());

            if (hp == state.hp && maxHp == state.maxHp && size == state.hpSize)
            {
                return;
            }

            state.hp = hp;
            state.maxHp = maxHp;
            state.hpSize = size;
            state.hpText.text = spaced
                ? $"<size={size}>{hp} / {maxHp}</size>"
                : $"<size={size}>{hp}/{maxHp}</size>";
        }

        // Matches the rounding of the "0" format string used previously.
        private static int RoundHp(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

        private static void SetAlertHidden(HudState state, EnemyHud.HudData hudData, bool hide)
        {
            if (state.alertHidden == hide)
            {
                return;
            }

            state.alertGraphics ??= CollectGraphics(hudData.m_alerted, hudData.m_aware);
            SetGraphicsEnabled(state.alertGraphics, !hide);
            state.alertHidden = hide;
        }

        private static void SetLevelHidden(HudState state, EnemyHud.HudData hudData, bool hide)
        {
            if (state.levelHidden == hide)
            {
                return;
            }

            state.levelGraphics ??= CollectGraphics(hudData.m_level2, hudData.m_level3);
            SetGraphicsEnabled(state.levelGraphics, !hide);
            state.levelHidden = hide;
        }

        // Vanilla toggles these objects' active state every frame, so they are hidden by disabling their graphics instead.
        private static Graphic[] CollectGraphics(Transform first, Transform second)
        {
            List<Graphic> graphics = new List<Graphic>();
            AddEnabledGraphics(first, graphics);
            AddEnabledGraphics(second, graphics);
            return graphics.ToArray();
        }

        private static void AddEnabledGraphics(Transform root, List<Graphic> graphics)
        {
            if (!root)
            {
                return;
            }

            foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic.enabled)
                {
                    graphics.Add(graphic);
                }
            }
        }

        private static void SetGraphicsEnabled(Graphic[] graphics, bool enabled)
        {
            foreach (Graphic graphic in graphics)
            {
                if (graphic)
                {
                    graphic.enabled = enabled;
                }
            }
        }

        [HarmonyTranspiler]
        [HarmonyPatch(nameof(EnemyHud.LateUpdate))]
        static IEnumerable<CodeInstruction> LateUpdateTranspiler(IEnumerable<CodeInstruction> instructions) {
          return new CodeMatcher(instructions)
              .MatchForward(
                  useEnd: false,
                  new CodeMatch(OpCodes.Stloc_3),
                  new CodeMatch(OpCodes.Ldloc_3),
                  new CodeMatch(OpCodes.Ldloc_1),
                  new CodeMatch(OpCodes.Call))
              .Advance(offset: 3)
              .SetInstructionAndAdvance(
                  Transpilers.EmitDelegate<Func<Character, Player, bool>>(CharacterLocalPlayerEqualityDelegate))
              .InstructionEnumeration();
        }

        static bool CharacterLocalPlayerEqualityDelegate(Character character, Player player) {
          if (_showLocalPlayerHud) {
            return false;
          }

          return character == player;
        }

        public static void ShowLocalPlayerEnemyHudConfigChanged() {
          _showLocalPlayerHud = Main.showLocalPlayerEnemyHud.Value;

          if (Player.m_localPlayer
              && EnemyHud.m_instance
              && EnemyHud.m_instance.m_huds.TryGetValue(Player.m_localPlayer, out EnemyHud.HudData hudData)) {
              UnityEngine.Object.Destroy(hudData.m_gui);
              EnemyHud.m_instance.m_huds.Remove(Player.m_localPlayer);
          }
        }
  }

}
