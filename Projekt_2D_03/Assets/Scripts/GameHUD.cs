using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Manages the 2D game HUD:
    /// - Lives (hearts)
    /// - Collected resources counter (Golden Fish)
    /// - Elapsed timer & Best time
    /// - Live Minimap showing obstacles, player position, and remaining fish
    /// - Win and Game Over panels with Restart button
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Optional Pre-bound References")]
        [SerializeField] private Sprite heartSprite;
        [SerializeField] private Sprite fishSprite;

        private Text _fishText;
        private Text _timerText;
        private Text _bestTimeText;
        private readonly List<Image> _heartImages = new List<Image>();

        private GameObject _endPanel;
        private Text _endTitleText;
        private Text _endDetailsText;
        private VirtualJoystick _joystick;
        private GameObject _joystickRoot;

        private RawImage _minimapImage;
        private Texture2D _minimapTex;
        private Color32[] _baseMapPixels;
        private int _mapCols;
        private int _mapRows;
        private const int MiniScale = 6;

        private Font _uiFont;

        public void Initialize(Sprite heart, Sprite fish, System.Action onRestart, PlayerController2D player = null)
        {
            if (heart != null) heartSprite = heart;
            if (fish != null) fishSprite = fish;

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
            {
                _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            BuildUI(onRestart, player);
        }

        public void SetJoystickVisible(bool visible)
        {
            if (_joystick != null && !visible)
            {
                _joystick.ResetJoystick();
            }
            if (_joystickRoot != null)
            {
                _joystickRoot.SetActive(visible);
            }
        }

        public void UpdateLives(int currentLives, int maxLives)
        {
            for (int i = 0; i < _heartImages.Count; i++)
            {
                bool alive = i < currentLives;
                _heartImages[i].color = alive ? Color.white : new Color(0.25f, 0.25f, 0.3f, 0.45f);
            }
        }

        public void UpdateFishCount(int collected, int total)
        {
            if (_fishText != null)
            {
                _fishText.text = $"Rybki: {collected} / {total}";
            }
        }

        public void UpdateTimer(float seconds, float bestTime)
        {
            if (_timerText != null)
            {
                _timerText.text = $"Czas: {FormatTime(seconds)}";
            }
            if (_bestTimeText != null)
            {
                _bestTimeText.text = bestTime > 0f ? $"Rekord: {FormatTime(bestTime)}" : "Rekord: --:--.--";
            }
        }

        public void ShowEndPanel(bool won, float finalTime, float bestTime, int collected, int total)
        {
            if (_endPanel == null) return;
            _endPanel.SetActive(true);

            if (won)
            {
                _endTitleText.text = "WYGRANA!";
                _endTitleText.color = new Color(0.2f, 0.85f, 0.35f);
                _endDetailsText.text = $"Zebrano wszystkie złote rybki ({collected}/{total})!\n" +
                                       $"Twój czas: {FormatTime(finalTime)}\n" +
                                       $"Najlepszy czas: {FormatTime(bestTime)}";
            }
            else
            {
                _endTitleText.text = "KONIEC GRY";
                _endTitleText.color = new Color(0.95f, 0.3f, 0.3f);
                _endDetailsText.text = $"Lew morski wciągnął pingwina pod lód!\n" +
                                       $"Zebrane rybki: {collected}/{total}\n" +
                                       $"Czas gry: {FormatTime(finalTime)}";
            }
        }

        public void HideEndPanel()
        {
            if (_endPanel != null) _endPanel.SetActive(false);
        }

        public void BuildMinimapBase(LevelGenerator level)
        {
            if (level == null || _minimapImage == null) return;

            _mapCols = level.GridCols;
            _mapRows = level.GridRows;
            int w = _mapCols * MiniScale;
            int h = _mapRows * MiniScale;

            if (_minimapTex == null || _minimapTex.width != w || _minimapTex.height != h)
            {
                _minimapTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point
                };
                _minimapImage.texture = _minimapTex;
            }

            _baseMapPixels = new Color32[w * h];
            Color32 snow = new Color32(215, 236, 250, 235);
            Color32 wall = new Color32(68, 105, 138, 255);
            Color32 hazard = new Color32(30, 58, 92, 255);

            for (int r = 0; r < _mapRows; r++)
            {
                for (int c = 0; c < _mapCols; c++)
                {
                    Color32 col = snow;
                    if (level.IsSolidCell(c, r)) col = wall;
                    else if (level.IsHazardCell(c, r)) col = hazard;

                    for (int py = 0; py < MiniScale; py++)
                    {
                        for (int px = 0; px < MiniScale; px++)
                        {
                            int x = c * MiniScale + px;
                            int y = r * MiniScale + py;
                            _baseMapPixels[y * w + x] = col;
                        }
                    }
                }
            }
        }

        public void UpdateMinimap(LevelGenerator level, Vector3 playerPos)
        {
            if (_minimapTex == null || _baseMapPixels == null || level == null) return;

            int w = _minimapTex.width;
            int h = _minimapTex.height;
            Color32[] frame = (Color32[])_baseMapPixels.Clone();

            // Draw remaining fish in gold
            foreach (var fish in level.SpawnedFish)
            {
                if (fish == null) continue;
                Vector2 n = level.WorldToNormalized(fish.transform.position);
                DrawDot(frame, w, h, Mathf.RoundToInt(n.x * (w - 1)), Mathf.RoundToInt(n.y * (h - 1)), 2, new Color32(255, 195, 25, 255));
            }

            // Draw player in bright red
            Vector2 pn = level.WorldToNormalized(playerPos);
            DrawDot(frame, w, h, Mathf.RoundToInt(pn.x * (w - 1)), Mathf.RoundToInt(pn.y * (h - 1)), 3, new Color32(235, 45, 55, 255));

            _minimapTex.SetPixels32(frame);
            _minimapTex.Apply(false);
        }

        private static void DrawDot(Color32[] buf, int w, int h, int cx, int cy, int radius, Color32 color)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy > radius * radius) continue;
                    int x = Mathf.Clamp(cx + dx, 0, w - 1);
                    int y = Mathf.Clamp(cy + dy, 0, h - 1);
                    buf[y * w + x] = color;
                }
            }
        }

        public static string FormatTime(float seconds)
        {
            int mins = Mathf.FloorToInt(seconds / 60f);
            float secs = seconds % 60f;
            return $"{mins:00}:{secs:00.00}";
        }

        private void BuildUI(System.Action onRestart, PlayerController2D player)
        {
            // Clean up any existing child Canvas if re-initialized
            Transform existing = transform.Find("HUDCanvas");
            if (existing != null) Destroy(existing.gameObject);

            GameObject canvasObj = new GameObject("HUDCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Top-left panel (Hearts + Fish counter)
            RectTransform topLeft = CreatePanel(canvasObj.transform, "TopLeftPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(360f, 120f),
                new Color(0.08f, 0.14f, 0.24f, 0.78f));

            _heartImages.Clear();
            for (int i = 0; i < 3; i++)
            {
                GameObject hObj = new GameObject($"Heart_{i}");
                hObj.transform.SetParent(topLeft, false);
                RectTransform hRt = hObj.AddComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 1f);
                hRt.anchorMax = new Vector2(0f, 1f);
                hRt.pivot = new Vector2(0f, 1f);
                hRt.anchoredPosition = new Vector2(18f + i * 52f, -14f);
                hRt.sizeDelta = new Vector2(44f, 44f);
                Image img = hObj.AddComponent<Image>();
                img.sprite = heartSprite;
                img.preserveAspect = true;
                _heartImages.Add(img);
            }

            if (fishSprite != null)
            {
                GameObject fIcon = new GameObject("FishIcon");
                fIcon.transform.SetParent(topLeft, false);
                RectTransform fRt = fIcon.AddComponent<RectTransform>();
                fRt.anchorMin = new Vector2(0f, 0f);
                fRt.anchorMax = new Vector2(0f, 0f);
                fRt.pivot = new Vector2(0f, 0f);
                fRt.anchoredPosition = new Vector2(18f, 12f);
                fRt.sizeDelta = new Vector2(42f, 42f);
                Image fImg = fIcon.AddComponent<Image>();
                fImg.sprite = fishSprite;
                fImg.preserveAspect = true;
            }

            _fishText = CreateText(topLeft, "FishText", "Rybki: 0 / 10", 30, TextAnchor.MiddleLeft,
                new Vector2(72f, 12f), new Vector2(270f, 44f), Color.white, anchorBottomLeft: true);

            // Top-right panel (Timer + Best Time + Restart shortcut)
            RectTransform topRight = CreatePanel(canvasObj.transform, "TopRightPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(330f, 110f),
                new Color(0.08f, 0.14f, 0.24f, 0.78f));

            _timerText = CreateText(topRight, "TimerText", "Czas: 00:00.00", 30, TextAnchor.MiddleRight,
                new Vector2(-18f, -14f), new Vector2(290f, 42f), Color.white, anchorTopRight: true);

            _bestTimeText = CreateText(topRight, "BestText", "Rekord: --:--.--", 22, TextAnchor.MiddleRight,
                new Vector2(-18f, -58f), new Vector2(290f, 36f), new Color(0.8f, 0.92f, 1f), anchorTopRight: true);

            // Bottom-right Minimap
            RectTransform miniPanel = CreatePanel(canvasObj.transform, "MinimapPanel",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(200f, 200f),
                new Color(0.08f, 0.14f, 0.24f, 0.85f));

            GameObject rawObj = new GameObject("MinimapTexture");
            rawObj.transform.SetParent(miniPanel, false);
            RectTransform rawRt = rawObj.AddComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(8f, 8f);
            rawRt.offsetMax = new Vector2(-8f, -8f);
            _minimapImage = rawObj.AddComponent<RawImage>();

            // Bottom-left Virtual Joystick (Mobile Landscape)
            CreateVirtualJoystick(canvasObj.transform, player);

            // Bottom-center Controls hint
            Text hintTxt = CreateText(canvasObj.transform, "ControlsHint", "Joystick / WASD / Strzałki  |  R: Nowa mapa", 20,
                TextAnchor.LowerCenter, new Vector2(0f, 18f), new Vector2(560f, 36f),
                new Color(0.1f, 0.2f, 0.32f, 0.85f));
            RectTransform hintRt = hintTxt.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 18f);

            // Center Win / Game Over Panel
            RectTransform endRt = CreatePanel(canvasObj.transform, "EndPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 380f),
                new Color(0.07f, 0.12f, 0.22f, 0.94f));
            _endPanel = endRt.gameObject;

            _endTitleText = CreateText(endRt, "EndTitle", "WYGRANA!", 52, TextAnchor.MiddleCenter,
                new Vector2(0f, 110f), new Vector2(560f, 80f), Color.white, anchorCenter: true);
            _endTitleText.fontStyle = FontStyle.Bold;

            _endDetailsText = CreateText(endRt, "EndDetails", "", 28, TextAnchor.MiddleCenter,
                new Vector2(0f, 5f), new Vector2(560f, 130f), new Color(0.9f, 0.95f, 1f), anchorCenter: true);

            CreateButton(endRt, "RestartButton", "Zagraj ponownie", new Vector2(0f, -115f), new Vector2(280f, 64f), onRestart);

            _endPanel.SetActive(false);
        }

        private RectTransform CreatePanel(Transform parent, string objName, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            return rt;
        }

        private Text CreateText(Transform parent, string objName, string content, int fontSize, TextAnchor align,
            Vector2 anchoredPos, Vector2 size, Color color,
            bool anchorBottomLeft = false, bool anchorTopRight = false, bool anchorCenter = false)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();

            if (anchorCenter)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
            }
            else if (anchorTopRight)
            {
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
            }
            else if (anchorBottomLeft)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
            }

            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        private void CreateButton(Transform parent, string objName, string label, Vector2 anchoredPos, Vector2 size, System.Action onClick)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.18f, 0.58f, 0.92f, 1f);

            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            CreateText(go.transform, "Label", label, 28, TextAnchor.MiddleCenter,
                Vector2.zero, size, Color.white, anchorCenter: true);
        }

        private void CreateVirtualJoystick(Transform parent, PlayerController2D player)
        {
            GameObject joyObj = new GameObject("VirtualJoystick");
            joyObj.transform.SetParent(parent, false);
            RectTransform joyRt = joyObj.AddComponent<RectTransform>();
            joyRt.anchorMin = new Vector2(0f, 0f);
            joyRt.anchorMax = new Vector2(0f, 0f);
            joyRt.pivot = new Vector2(0f, 0f);
            joyRt.anchoredPosition = new Vector2(42f, 38f);
            joyRt.sizeDelta = new Vector2(220f, 220f);

            Image bgImg = joyObj.AddComponent<Image>();
            bgImg.sprite = LoadUISprite("UI/JoystickRing");
            bgImg.color = new Color(1f, 1f, 1f, 0.88f);
            bgImg.preserveAspect = true;
            bgImg.raycastTarget = true;

            GameObject knobObj = new GameObject("JoystickKnob");
            knobObj.transform.SetParent(joyObj.transform, false);
            RectTransform knobRt = knobObj.AddComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.anchoredPosition = Vector2.zero;
            knobRt.sizeDelta = new Vector2(96f, 96f);

            Image knobImg = knobObj.AddComponent<Image>();
            knobImg.sprite = LoadUISprite("UI/JoystickKnob");
            knobImg.preserveAspect = true;
            knobImg.raycastTarget = false;

            _joystick = joyObj.AddComponent<VirtualJoystick>();
            _joystick.Setup(joyRt, knobRt, player, 72f);
            _joystickRoot = joyObj;
        }

        private static Sprite LoadUISprite(string resourcePath)
        {
            Sprite spr = Resources.Load<Sprite>(resourcePath);
            if (spr != null) return spr;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            return null;
        }
    }
}
