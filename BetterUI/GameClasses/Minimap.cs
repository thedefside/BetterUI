using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterUI.GameClasses
{
  [HarmonyPatch]
  public static class BetterMinimap
  {
    private static TMP_Text? coordinates;
    private static Vector2Int? heightPosition;
    private static (Vector3Int Player, Vector2Int Cursor, int? Height)? shownCoordinates;
    private static WorldGenerator? heightWorld;
    private static float cursorHeight;
    private static float nextCoordinateSample;
    private static float coordinateWidth;
    private static float originalPinSizeLarge;
    private static float originalPinSizeSmall;
    private static float pinScale;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minimap), "Awake")]
    private static void ScalePins(Minimap __instance)
    {
      originalPinSizeLarge = __instance.m_pinSizeLarge;
      originalPinSizeSmall = __instance.m_pinSizeSmall;
      ApplyPinScale(__instance);
    }

    private static void ApplyPinScale(Minimap minimap)
    {
      pinScale = Main.mapPinScaleSize.Value;
      minimap.m_pinSizeLarge = originalPinSizeLarge * pinScale;
      minimap.m_pinSizeSmall = originalPinSizeSmall * pinScale;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minimap), "Update")]
    private static void UpdateCoordinates(Minimap __instance)
    {
      if (pinScale != Main.mapPinScaleSize.Value) ApplyPinScale(__instance);
      if (!Main.showMapCoordinates.Value || !Minimap.IsOpen() || Player.m_localPlayer == null)
      {
        if (coordinates != null && coordinates.gameObject.activeSelf)
          coordinates.gameObject.SetActive(false);
        nextCoordinateSample = 0f;
        return;
      }

      if (coordinates == null)
      {
        if (Hud.instance == null || Hud.instance.m_pieceDescription == null || __instance.m_mapImageLarge == null) return;
        coordinates = UnityEngine.Object.Instantiate(Hud.instance.m_pieceDescription, __instance.m_mapImageLarge.transform);
        coordinates.name = "BetterUI Map Coordinates";
        RectTransform rect = coordinates.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(12f, -12f);
        rect.sizeDelta = new Vector2(600f, 60f);
        rect.localScale = Vector3.one;
        coordinates.alignment = TextAlignmentOptions.TopLeft;
        coordinates.fontSize = 18f;
        coordinates.enableAutoSizing = true;
        coordinates.fontSizeMin = 12f;
        coordinates.fontSizeMax = 18f;
        coordinates.enableWordWrapping = false;
        coordinates.raycastTarget = false;
        shownCoordinates = null;
        coordinateWidth = 600f;
      }

      if (!coordinates.gameObject.activeSelf)
        coordinates.gameObject.SetActive(true);

      float now = Time.unscaledTime;
      if (now < nextCoordinateSample)
        return;
      // The overlay shows whole coordinates. Sample at 20 Hz instead of
      // running a terrain query on each frame of a map drag.
      nextCoordinateSample = now + 0.05f;

      float width = Mathf.Min(600f, Mathf.Max(1f, __instance.m_mapImageLarge.rectTransform.rect.width - 24f));
      if (width != coordinateWidth)
      {
        coordinates.rectTransform.sizeDelta = new Vector2(width, 60f);
        coordinateWidth = width;
      }

      Vector3 screenPoint = ZInput.IsMouseActive() || ZInput.IsTouchPressedDown()
        ? ZInput.pointerPosition
        : new Vector3(Screen.width / 2f, Screen.height / 2f);
      Vector3 cursor = __instance.ScreenToWorldPoint(screenPoint);
      Vector3 player = Player.m_localPlayer.transform.position;
      Vector2Int position = new Vector2Int(RoundCoordinate(cursor.x), RoundCoordinate(cursor.z));
      WorldGenerator world = WorldGenerator.instance;
      if (!ReferenceEquals(heightWorld, world))
      {
        heightPosition = null;
        heightWorld = world;
      }
      if (world != null && heightPosition != position)
      {
        cursorHeight = world.GetHeight(cursor.x, cursor.z);
        heightPosition = position;
      }
      var playerPosition = new Vector3Int(RoundCoordinate(player.x), RoundCoordinate(player.y), RoundCoordinate(player.z));
      int? height = world != null ? RoundCoordinate(cursorHeight) : null;
      var display = (playerPosition, position, height);
      if (shownCoordinates == null || !shownCoordinates.Value.Equals(display))
      {
        string heightText = height?.ToString() ?? "?";
        coordinates.text = $"Player: x: {playerPosition.x}, z: {playerPosition.z}, y: {playerPosition.y}\nCursor: x: {position.x}, z: {position.y}, y: {heightText}";
        shownCoordinates = display;
      }
    }

    private static int RoundCoordinate(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minimap), "OnDestroy")]
    private static void ClearCoordinates()
    {
      if (coordinates != null) UnityEngine.Object.Destroy(coordinates.gameObject);
      coordinates = null;
      shownCoordinates = null;
      nextCoordinateSample = 0f;
      heightPosition = null;
      heightWorld = null;
    }
  }
}
