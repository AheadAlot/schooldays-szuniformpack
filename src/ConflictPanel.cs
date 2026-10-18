using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PengchengUniform
{
    internal sealed partial class SkinPanel
    {
        private readonly ConflictDiagnostics diagnostics = new ConflictDiagnostics();
        private List<HookEntry> hooks = new List<HookEntry>();
        private GameObject diagnosticPanel;
        private Text diagnosticStatus;
        private Text diagnosticSummary;
        private Text hookDetails;
        private ScrollRect hookScroll;
        private RectTransform hookContent;
        private RectTransform dropMarker;
        private readonly List<HookListRow> hookRows = new List<HookListRow>();
        private HookListRow draggedRow;
        private HookListRow dropRow;

        private sealed class HookListRow
        {
            internal HookEntry Entry;
            internal List<HookEntry> Group;
            internal RectTransform Rect;
            internal int Index;
            internal float Top;
        }

        private void BuildDiagnostics()
        {
            RectTransform root = Box(overlay.transform, "Panel", 0, 0, 1400, 820);
            diagnosticPanel = root.gameObject;
            root.GetComponent<Image>().color = Paper;
            Label(root, "换肤冲突诊断", -180, 350, 940, 50, 32);
            Button(root, "返回设置", 540, 350, 220, 48, () => {
                CancelHookDrag();
                diagnosticPanel.SetActive(false);
            });
            diagnosticSummary = Label(root, "", -170, 290, 960, 36, 18);
            diagnosticSummary.color = Muted;
            Button(root, "刷新", 410, 290, 130, 40, RefreshDiagnostics);
            Button(root, "导出日志", 570, 290, 160, 40, () => {
                foreach (HookEntry hook in hooks) log("[Diagnostics] " + DescribeHook(hook));
                diagnosticStatus.text = "已导出到 BepInEx/LogOutput.log。";
            });
            RectTransform viewport = Box(root, "HookList", 0, -6, 1300, 540);
            viewport.GetComponent<Image>().color = PaperDeep;
            viewport.gameObject.AddComponent<RectMask2D>();
            hookContent = Box(viewport, "HookContent", 0, 0, 1280, 540);
            hookContent.GetComponent<Image>().color = Color.clear;
            hookContent.GetComponent<Image>().raycastTarget = false;
            hookContent.anchorMin = hookContent.anchorMax = hookContent.pivot = new Vector2(0.5f, 1);
            hookContent.anchoredPosition = Vector2.zero;
            hookScroll = viewport.gameObject.AddComponent<ScrollRect>();
            hookScroll.viewport = viewport;
            hookScroll.content = hookContent;
            hookScroll.horizontal = false;
            hookScroll.movementType = ScrollRect.MovementType.Clamped;
            hookScroll.scrollSensitivity = 40;
            hookScroll.inertia = false;
            hookDetails = Label(root, "点击一行查看插件信息。", 0, -316, 1300, 62, 16);
            hookDetails.supportRichText = false;
            diagnosticStatus = Label(root, "拖动左侧手柄，在同组内调整顺序；本次运行生效。", 0, -374, 1300, 44, 17);
            diagnosticStatus.supportRichText = false;
            diagnosticPanel.SetActive(false);
        }

        private void OpenDiagnostics()
        {
            EndHotkeyCapture();
            diagnosticPanel.SetActive(true);
            RefreshDiagnostics();
        }

        private void RefreshDiagnostics()
        {
            CancelHookDrag();
            try
            {
                hooks = diagnostics.Scan();
                diagnosticStatus.text = "拖动左侧手柄，在同组内调整顺序；本次运行生效。";
            }
            catch (Exception ex)
            {
                hooks.Clear();
                diagnosticStatus.text = "扫描失败，请查看日志。";
                log("[Diagnostics] " + ex);
            }
            DrawHookList();
        }

        private void DrawHookList()
        {
            CancelHookDrag();
            foreach (Transform child in hookContent)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
            hookRows.Clear();
            float y = 8;
            int groupCount = 0;
            foreach (var target in hooks.GroupBy(e => e.Target))
            foreach (var kind in target.GroupBy(e => e.Kind))
            {
                List<HookEntry> group = ConflictDiagnostics.SortedGroup(kind);
                groupCount++;
                Text heading = Label(hookContent, HookTargetTitle(group[0]) +
                    "  ·  " + kind.Key + "  ·  " + group.Count + " 个 Hook", -10, 0, 1230, 40, 20);
                PlaceHookItem(heading.rectTransform, -10, y, 40);
                y += 44;
                for (int i = 0; i < group.Count; i++)
                {
                    HookEntry entry = group[i];
                    var row = new HookListRow { Entry = entry, Group = group, Index = i, Top = y };
                    Button body = Button(hookContent, "", 0, 0, 1250, 78, () => {
                        hookDetails.text = entry.PluginLabel + "\n" + entry.Patch.PatchMethod.DeclaringType.FullName + "." + entry.Patch.PatchMethod.Name +
                            "   |   before: " + string.Join(", ", entry.Patch.before) + "   after: " + string.Join(", ", entry.Patch.after);
                    });
                    row.Rect = body.GetComponent<RectTransform>();
                    PlaceHookItem(row.Rect, 0, y, 78);
                    body.GetComponentInChildren<Text>().text = "";
                    Text title = Label(row.Rect, entry.DisplayName, -105, 18, 880, 30, 20);
                    title.supportRichText = false;
                    Text subtitle = Label(row.Rect, entry.Patch.owner + "  ·  " + entry.Patch.PatchMethod.Name, -105, -18, 880, 26, 15);
                    subtitle.supportRichText = false;
                    subtitle.color = Muted;
                    Label(row.Rect, "priority " + entry.Patch.priority, 500, 0, 210, 36, 18).alignment = TextAnchor.MiddleRight;
                    RectTransform handle = Box(row.Rect, "Drag", -584, 0, 62, 64);
                    handle.GetComponent<Image>().color = Paper;
                    Label(handle, "≡", 0, 0, 50, 48, 28).alignment = TextAnchor.MiddleCenter;
                    HookDragHandle drag = handle.gameObject.AddComponent<HookDragHandle>();
                    drag.Begin = data => BeginHookDrag(row);
                    drag.Move = MoveHookDrag;
                    drag.End = EndHookDrag;
                    drag.Cancel = CancelHookDrag;
                    hookRows.Add(row);
                    y += 84;
                }
                y += 12;
            }
            if (hooks.Count == 0)
                PlaceHookItem(Label(hookContent, "暂无换肤 Hook", 0, 0, 1200, 60, 22).rectTransform, 0, 30, 60);
            hookContent.sizeDelta = new Vector2(1280, Math.Max(540, y));
            Vector2 position = hookContent.anchoredPosition;
            position.y = Mathf.Clamp(position.y, 0, Mathf.Max(0, y - 540));
            hookContent.anchoredPosition = position;
            dropMarker = Box(hookContent, "DropMarker", 0, 0, 1250, 4);
            dropMarker.GetComponent<Image>().color = Blue;
            dropMarker.GetComponent<Image>().raycastTarget = false;
            dropMarker.gameObject.SetActive(false);
            diagnosticSummary.text = hooks.Select(e => e.DisplayName).Distinct().Count() + " 个来源 · " + groupCount + " 组换肤 Hook · " + hooks.Count + " 条";
        }

        private static void PlaceHookItem(RectTransform rect, float x, float top, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        }

        private void BeginHookDrag(HookListRow row)
        {
            if (row.Group.Count < 2)
            {
                diagnosticStatus.text = "此组只有一个 Hook。";
                return;
            }
            draggedRow = dropRow = row;
            row.Rect.GetComponent<Image>().color = new Color32(180, 214, 247, 255);
            hookScroll.StopMovement();
            diagnosticStatus.text = "正在移动：" + row.Entry.DisplayName;
        }

        private void MoveHookDrag(PointerEventData data)
        {
            if (draggedRow == null) return;
            Vector2 viewportPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hookScroll.viewport, data.position, data.pressEventCamera, out viewportPoint);
            float half = hookScroll.viewport.rect.height * 0.5f;
            float speed = viewportPoint.y > half - 45 ? -350 : viewportPoint.y < -half + 45 ? 350 : 0;
            Vector2 scroll = hookContent.anchoredPosition;
            scroll.y = Mathf.Clamp(scroll.y + speed * Time.unscaledDeltaTime, 0, Mathf.Max(0, hookContent.rect.height - hookScroll.viewport.rect.height));
            hookContent.anchoredPosition = scroll;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hookContent, data.position, data.pressEventCamera, out local);
            dropRow = hookRows.Where(r => r.Group == draggedRow.Group).OrderBy(r => Mathf.Abs(-local.y - (r.Top + 39))).First();
            float top = dropRow.Top + (dropRow.Index > draggedRow.Index ? 80 : 0);
            PlaceHookItem(dropMarker, 0, top, 4);
            dropMarker.SetAsLastSibling();
            dropMarker.gameObject.SetActive(true);
        }

        private void EndHookDrag(PointerEventData data)
        {
            if (draggedRow == null) return;
            MoveHookDrag(data);
            HookListRow from = draggedRow;
            HookListRow to = dropRow;
            bool inside = RectTransformUtility.RectangleContainsScreenPoint(hookScroll.viewport, data.position, data.pressEventCamera);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hookContent, data.position, data.pressEventCamera, out local);
            var groupRows = hookRows.Where(r => r.Group == from.Group).ToArray();
            inside = inside && -local.y >= groupRows[0].Top && -local.y <= groupRows[groupRows.Length - 1].Top + 84;
            CancelHookDrag();
            if (!inside || from == to)
            {
                diagnosticStatus.text = "顺序未变更。";
                return;
            }
            var ordered = new List<HookEntry>(from.Group);
            ordered.RemoveAt(from.Index);
            ordered.Insert(to.Index, from.Entry);
            string message;
            try
            {
                ConflictDiagnostics.Reorder(ordered);
                var actual = ConflictDiagnostics.SortedGroup(ConflictDiagnostics.Entries(from.Entry.Target).Where(e => e.Kind == from.Entry.Kind));
                bool matched = actual.Select(e => e.Key).SequenceEqual(ordered.Select(e => e.Key));
                message = matched ? "顺序已更新。" : "优先级已更新，列表按 Hook 的 before/after 关系排列。";
                log("[Diagnostics] 拖动排序 " + from.Entry.Target + " / " + from.Entry.Kind + "：" + message);
            }
            catch (Exception ex)
            {
                message = ex.Message;
                log("[Diagnostics] 排序失败：" + ex);
            }
            RefreshDiagnostics();
            diagnosticStatus.text = message;
        }

        private void CancelHookDrag()
        {
            if (draggedRow != null && draggedRow.Rect != null) draggedRow.Rect.GetComponent<Image>().color = Color.white;
            draggedRow = dropRow = null;
            if (dropMarker != null) dropMarker.gameObject.SetActive(false);
        }

        private static string HookTargetTitle(HookEntry entry)
        {
            string type = entry.Target.DeclaringType.Name;
            string title = type == "UISprite" ? "静态立绘" : type == "L2DModel" ? "Live2D 模型" :
                type == "CfgExtension" && entry.Target.Name == "IsUseImg" ? "立绘显示方式" : "贴图渲染";
            return title + "  /  " + type + "." + entry.Target.Name;
        }

        private static string DescribeHook(HookEntry entry)
        {
            var patch = entry.Patch;
            return entry.Source + "\n目标：" + entry.Target.DeclaringType.FullName + "." + entry.Target +
                "\n类型：" + entry.Kind + "    priority=" + patch.priority + "    index=" + patch.index +
                "\nHarmony owner：" + patch.owner +
                "\n补丁：" + patch.PatchMethod.DeclaringType.FullName + "." + patch.PatchMethod.Name +
                "\nbefore：" + string.Join(", ", patch.before) + "\nafter：" + string.Join(", ", patch.after);
        }
    }
}
