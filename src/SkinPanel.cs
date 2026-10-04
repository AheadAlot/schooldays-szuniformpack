using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PengchengUniform
{
    // Native uGUI, hosted by BaseUnityPlugin; BepInEx 5 itself does not provide a skin UI.
    internal sealed class SkinPanel : IDisposable
    {
        private const int PageSize = 8;
        private const float RowHeight = 56f;
        // White surfaces, light-blue controls and blue accents.
        private static readonly Color Paper = new Color32(250, 253, 255, 255);
        private static readonly Color PaperDeep = new Color32(222, 237, 250, 255);
        private static readonly Color Ink = new Color32(30, 58, 88, 255);
        private static readonly Color Blue = new Color32(37, 104, 184, 255);
        private static readonly Color BlueHover = new Color32(48, 119, 201, 255);
        private static readonly Color BluePressed = new Color32(28, 83, 151, 255);
        private static readonly Color Muted = new Color32(89, 115, 142, 255);
        private readonly SkinCatalog catalog;
        private readonly Func<bool> changed;
        private readonly Action<string> log;
        private readonly GameObject canvas;
        private readonly GameObject overlay;
        private readonly RectTransform rows;
        private readonly Text pageLabel;
        private readonly Text keyLabel;
        private readonly Button keyButton;
        private readonly Text feedback;
        private readonly Text presetLabel;
        private readonly Text emptyLabel;
        private readonly InputField search;
        private readonly Button clearSearch;
        private readonly Button previousPage;
        private readonly Button nextPage;
        private readonly Button close;
        private readonly Func<string> toggleKey;
        private readonly Func<Key, bool> setToggleKey;
        private readonly Func<bool> live2DDisabled;
        private readonly Func<bool, bool> setLive2DDisabled;
        private readonly Button live2DButton;
        private bool capturingHotkey;
        private int captureStartFrame;
        private readonly Font font;
        private readonly bool ownsFont;
        private sealed class ResourceRow
        {
            internal GameObject Root;
            internal Text Name;
            internal Text Type;
            internal Button Choice;
            internal SkinEntry Entry;
        }
        private readonly List<ResourceRow> rowViews = new List<ResourceRow>();
        private readonly Dictionary<string, Button> presetButtons = new Dictionary<string, Button>();
        private string filter = "";
        private int page;
        private GameObject previousSelection;

        public SkinPanel(Transform parent, SkinCatalog catalog, Func<bool> changed, Action<string> log, Func<string> toggleKey, Func<Key, bool> setToggleKey,
            Func<bool> live2DDisabled, Func<bool, bool> setLive2DDisabled)
        {
            this.catalog = catalog;
            this.changed = changed;
            this.log = log;
            this.toggleKey = toggleKey;
            this.setToggleKey = setToggleKey;
            this.live2DDisabled = live2DDisabled;
            this.setLive2DDisabled = setLive2DDisabled;
            try
            {
            Text gameText = Resources.FindObjectsOfTypeAll<Text>().FirstOrDefault(t =>
                t.font != null && t.font.HasCharacter('换') && t.font.HasCharacter('肤'));
            ownsFont = gameText == null;
            font = gameText != null ? gameText.font : Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
            canvas = new GameObject("PengchengUniform.UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(parent, false);
            Canvas c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 30000;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            overlay = new GameObject("Modal", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvas.transform, false);
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color32(15, 35, 58, 210);
            RectTransform panel = Box(overlay.transform, "Panel", 0, 0, 1400, 820);
            panel.GetComponent<Image>().color = Paper;
            Label(panel, "鹏城校服包", -202, 342, 900, 52, 34);
            live2DButton = Button(panel, "", 500, 342, 304, 44, ToggleLive2D);
            feedback = Label(panel, "整包替换，或逐项轮换。选择自动保存，不修改存档。", 0, 294, 1304, 32, 18);
            feedback.color = Muted;
            Rule(panel, 0, 258, 1304, 1);
            Rule(panel, -312, -18, 1, 548);
            Label(panel, "整包预设", -492, 222, 320, 38, 24);
            presetLabel = Label(panel, "", -492, 185, 320, 30, 16);
            presetLabel.color = Muted;
            Label(panel, "资源选择", 180, 222, 944, 38, 24);

            RectTransform presetViewport = Box(panel, "PresetViewport", -492, -12, 328, 344);
            presetViewport.GetComponent<Image>().color = Color.clear;
            presetViewport.gameObject.AddComponent<RectMask2D>();
            RectTransform presetContent = Box(presetViewport, "PresetContent", 0, 0, 320, Math.Max(344, catalog.Presets.Count * 84));
            presetContent.GetComponent<Image>().color = Color.clear;
            presetContent.GetComponent<Image>().raycastTarget = false;
            presetContent.anchorMin = presetContent.anchorMax = new Vector2(0.5f, 1);
            presetContent.pivot = new Vector2(0.5f, 1);
            presetContent.anchoredPosition = Vector2.zero;
            ScrollRect presetScroll = presetViewport.gameObject.AddComponent<ScrollRect>();
            presetScroll.viewport = presetViewport;
            presetScroll.content = presetContent;
            presetScroll.horizontal = false;
            presetScroll.movementType = ScrollRect.MovementType.Clamped;
            presetScroll.inertia = false;
            presetScroll.scrollSensitivity = 32;
            int index = 0;
            foreach (KeyValuePair<string, SkinConfig> preset in catalog.Presets)
            {
                SkinConfig config = preset.Value;
                string title = PresetTitle(preset.Key);
                Button presetButton = Button(presetContent, title, 0, 0, 312, 72, () => {
                    catalog.Apply(config); ChoicesChanged("已应用「" + title + "」");
                });
                RectTransform presetRect = presetButton.GetComponent<RectTransform>();
                presetRect.anchorMin = presetRect.anchorMax = new Vector2(0.5f, 1);
                presetRect.anchoredPosition = new Vector2(0, -40 - index * 84);
                presetButtons.Add(preset.Key, presetButton);
                index++;
            }
            if (catalog.Presets.Count == 0)
                Label(presetContent, "暂无整包预设\n可在右侧逐项选择", 0, -60, 300, 72, 18);
            Text hint = Label(panel, "点按皮肤名称轮换。\n选择“原版”可保留游戏资源。", -492, -215, 320, 52, 16);
            hint.color = Muted;
            Button(panel, "全部恢复原版", -492, -268, 320, 48, () => {
                catalog.Reset(); ChoicesChanged("已恢复全部原版资源");
            });
            Label(panel, "搜索资源", -230, 178, 124, 32, 18);
            search = SearchField(panel, 174, 178, 660, 44);
            search.onValueChanged.AddListener(value => { filter = value; page = 0; DrawRows(); });
            clearSearch = Button(panel, "清空", 600, 178, 104, 44, () => { search.text = ""; });
            rows = Box(panel, "Rows", 180, -73, 944, PageSize * RowHeight);
            rows.GetComponent<Image>().color = Color.clear;
            rows.GetComponent<Image>().raycastTarget = false;
            emptyLabel = Label(rows, "", 0, 0, 840, 100, 22);
            emptyLabel.alignment = TextAnchor.MiddleCenter;
            BuildRows();
            Rule(panel, 0, -310, 1304, 1);
            previousPage = Button(panel, "上一页", -222, -356, 140, 48, () => { page--; DrawRows(); });
            nextPage = Button(panel, "下一页", -58, -356, 140, 48, () => { page++; DrawRows(); });
            pageLabel = Label(panel, "", 180, -356, 288, 48, 18);
            pageLabel.alignment = TextAnchor.MiddleCenter;
            close = Button(panel, "返回游戏", 546, -356, 212, 52, Toggle);
            StyleButton(close, true);
            keyButton = Button(panel, "", -492, -356, 320, 52, BeginHotkeyCapture);
            keyLabel = keyButton.GetComponentInChildren<Text>();
            keyLabel.fontSize = keyLabel.resizeTextMaxSize = 16;
            keyLabel.resizeTextMinSize = 14;
            overlay.SetActive(false);
            DrawRows();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Toggle()
        {
            bool open = !overlay.activeSelf;
            if (open && EventSystem.current != null) previousSelection = EventSystem.current.currentSelectedGameObject;
            if (!open) EndHotkeyCapture();
            overlay.SetActive(open);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(open ? close.gameObject : previousSelection);
            if (open) DrawRows();
            log("[UI] 换肤面板 " + (open ? "打开" : "关闭") + "；Canvas active=" + canvas.activeInHierarchy);
        }

        private void BeginHotkeyCapture()
        {
            capturingHotkey = true;
            captureStartFrame = Time.frameCount;
            keyButton.interactable = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            UpdateHotkeyLabel();
            feedback.text = "请按新的面板快捷键，Esc 取消。";
            feedback.color = Muted;
        }

        // Return true even on completion so the captured key cannot close the panel this frame.
        internal bool CaptureHotkey(Keyboard keyboard)
        {
            if (!capturingHotkey) return false;
            // Ignore the click/keyboard-submit frame that started capture.
            if (keyboard == null || Time.frameCount <= captureStartFrame) return true;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                EndHotkeyCapture();
                feedback.text = "已取消修改快捷键，仍使用 " + toggleKey() + "。";
                feedback.color = Muted;
                return true;
            }
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                bool saved = setToggleKey(key.keyCode);
                EndHotkeyCapture();
                feedback.text = saved ? "快捷键已改为 " + toggleKey() + "，已保存。" :
                    "快捷键保存失败，保留原绑定。请查看 BepInEx/LogOutput.log。";
                feedback.color = saved ? Muted : Ink;
                return true;
            }
            return true;
        }

        private void EndHotkeyCapture()
        {
            capturingHotkey = false;
            keyButton.interactable = true;
            UpdateHotkeyLabel();
        }

        private void UpdateHotkeyLabel()
        {
            keyLabel.text = capturingHotkey ? "请按新键（Esc 取消）" : "快捷键：" + toggleKey() + "（点击修改）";
        }

        private void ToggleLive2D()
        {
            bool saved = setLive2DDisabled(!live2DDisabled());
            UpdateLive2DLabel();
            feedback.text = saved ? "设置已保存。重新进入对话后生效，仍未切换时请重启游戏。" :
                "Live2D 设置保存失败，保留原设置。请查看 BepInEx/LogOutput.log。";
            feedback.color = saved ? Muted : Ink;
        }

        private void UpdateLive2DLabel()
        {
            bool disabled = live2DDisabled();
            live2DButton.GetComponentInChildren<Text>().text = "强制禁用 Live2D：" + (disabled ? "开" : "关");
            StyleButton(live2DButton, disabled);
        }

        private void DrawRows()
        {
            // Reuse the eight rows so clicks keep keyboard focus and do not allocate UI every time.
            List<SkinEntry> entries = catalog.Entries.Where(e =>
                (e.Type + "/" + e.Name).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            int pages = Math.Max(1, (entries.Count + PageSize - 1) / PageSize);
            page = Math.Max(0, Math.Min(page, pages - 1));
            List<SkinEntry> visible = entries.Skip(page * PageSize).Take(PageSize).ToList();
            for (int i = 0; i < rowViews.Count; i++)
            {
                ResourceRow row = rowViews[i];
                row.Root.SetActive(i < visible.Count);
                if (i >= visible.Count) continue;
                row.Entry = visible[i];
                row.Name.text = row.Entry.Name;
                row.Type.text = TypeTitle(row.Entry.Type) + " / " + row.Entry.Type;
                string selected = catalog.Selected(row.Entry);
                row.Choice.GetComponentInChildren<Text>().text = selected == SkinCatalog.Original ? "原版" : selected;
                StyleButton(row.Choice, selected != SkinCatalog.Original);
            }
            emptyLabel.gameObject.SetActive(entries.Count == 0);
            emptyLabel.text = catalog.Entries.Count == 0
                ? "未找到服装资源\n启用服装 Mod 后，请重启游戏。"
                : "没有匹配的资源\n试试其他关键词，或清空搜索。";
            previousPage.interactable = page > 0;
            nextPage.interactable = page + 1 < pages;
            clearSearch.interactable = filter.Length > 0;
            pageLabel.text = string.Format("{0} / {1} 页 · {2} 项", page + 1, pages, entries.Count);
            UpdateHotkeyLabel();
            UpdateLive2DLabel();
            string activePreset = null;
            foreach (KeyValuePair<string, Button> preset in presetButtons)
            {
                bool active = catalog.MatchesPreset(catalog.Presets[preset.Key]);
                StyleButton(preset.Value, active);
                if (active) activePreset = PresetTitle(preset.Key);
            }
            presetLabel.text = activePreset != null ? "当前：" + activePreset :
                (catalog.Entries.Any(e => catalog.Selected(e) != SkinCatalog.Original) ? "当前：自定义选择" : "当前：原版资源");
        }

        private void ChoicesChanged(string message)
        {
            bool saved = changed();
            feedback.text = saved ? message + "，选择已保存。" : "保存或刷新失败，请查看 BepInEx/LogOutput.log。";
            feedback.color = saved ? Muted : Ink;
            DrawRows();
        }

        private void BuildRows()
        {
            for (int i = 0; i < PageSize; i++)
            {
                ResourceRow row = new ResourceRow();
                RectTransform root = Box(rows, "ResourceRow", 0, 196 - i * RowHeight, 944, 52);
                root.GetComponent<Image>().color = Color.clear;
                root.GetComponent<Image>().raycastTarget = false;
                row.Root = root.gameObject;
                row.Name = Label(root, "", -150, 12, 628, 26, 18);
                row.Type = Label(root, "", -150, -14, 628, 22, 14);
                row.Type.color = Muted;
                row.Choice = Button(root, "", 334, 0, 260, 44, () => {
                    List<string> options = new List<string> { SkinCatalog.Original };
                    options.AddRange(row.Entry.Skins.Keys);
                    int next = (options.IndexOf(catalog.Selected(row.Entry)) + 1) % options.Count;
                    catalog.Select(row.Entry, options[next]);
                    ChoicesChanged("已更新 " + row.Entry.Name);
                });
                rowViews.Add(row);
            }
        }

        private static string PresetTitle(string name) { return name.Replace("鹏城校服包-", ""); }

        private static string TypeTitle(string type)
        {
            switch (type)
            {
                case "role_full": return "全身立绘";
                case "role_half": return "半身立绘";
                case "role_head": return "头像";
                case "l2d": return "Live2D";
                case "cg": return "剧情插图";
                default: return "资源";
            }
        }

        private void Rule(Transform parent, float x, float y, float width, float height)
        {
            RectTransform rule = Box(parent, "Divider", x, y, width, height);
            rule.GetComponent<Image>().color = PaperDeep;
            rule.GetComponent<Image>().raycastTarget = false;
        }

        private RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(PanelGraphic));
            go.transform.SetParent(parent, false);
            go.GetComponent<PanelGraphic>().Radius = name == "Panel" ? 24f : 10f;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private Text Label(Transform parent, string value, float x, float y, float width, float height, int size)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.color = Ink;
            text.text = value;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private Button Button(Transform parent, string title, float x, float y, float width, float height, Action action)
        {
            RectTransform rect = Box(parent, title, x, y, width, height);
            Image image = rect.GetComponent<Image>();
            image.color = Color.white;
            Outline focus = rect.gameObject.AddComponent<Outline>();
            focus.effectColor = Ink;
            focus.effectDistance = new Vector2(2, -2);
            focus.enabled = false;
            Button button = rect.gameObject.AddComponent<PanelButton>();
            button.targetGraphic = image;
            StyleButton(button, false);
            button.onClick.AddListener(() => action());
            Text caption = Label(rect, title, 0, 0, width - 24, height - 8, 20);
            caption.alignment = TextAnchor.MiddleCenter;
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 19;
            caption.resizeTextMaxSize = 20;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            rect.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-4, -4, -4, -4);
            return button;
        }

        private static void StyleButton(Button button, bool primary)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = primary ? Blue : PaperDeep;
            colors.highlightedColor = primary ? BlueHover : Paper;
            colors.pressedColor = primary ? BluePressed : PaperDeep;
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = Paper;
            colors.fadeDuration = 0.16f;
            button.colors = colors;
            Text caption = button.GetComponentInChildren<Text>();
            if (caption != null) caption.color = primary ? Color.white : Ink;
        }

        private InputField SearchField(Transform parent, float x, float y, float width, float height)
        {
            RectTransform rect = Box(parent, "Search", x, y, width, height);
            rect.GetComponent<Image>().color = PaperDeep;
            Outline focus = rect.gameObject.AddComponent<Outline>();
            focus.effectColor = Ink;
            focus.effectDistance = new Vector2(2, -2);
            focus.enabled = false;
            InputField input = rect.gameObject.AddComponent<PanelInputField>();
            input.targetGraphic = rect.GetComponent<Image>();
            input.textComponent = Label(rect, "", 0, 0, width - 32, height, 18);
            Text hint = Label(rect, "输入资源名或类型，如 role_full / l2d", 0, 0, width - 32, height, 18);
            hint.color = Muted;
            ColorBlock colors = input.colors;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            input.colors = colors;
            input.caretColor = Ink;
            input.customCaretColor = true;
            input.selectionColor = new Color32(48, 119, 201, 100);
            input.placeholder = hint;
            return input;
        }

        public void Dispose()
        {
            if (overlay != null && overlay.activeSelf && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            if (canvas != null) Object.Destroy(canvas);
            if (ownsFont && font != null) Object.Destroy(font);
        }
    }
}
