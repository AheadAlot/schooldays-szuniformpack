using UnityEngine;
using UnityEngine.UI;

namespace PengchengUniform
{
    internal sealed partial class SkinPanel
    {
        private GameObject settingsPanel;
        private Text settingsStatus;

        private void BuildSettings()
        {
            RectTransform root = Box(overlay.transform, "Panel", 0, 0, 1400, 820);
            settingsPanel = root.gameObject;
            root.GetComponent<Image>().color = Paper;
            Label(root, "设置", -180, 350, 940, 50, 32);
            Button(root, "返回换肤", 540, 350, 220, 48, () => {
                EndHotkeyCapture();
                settingsPanel.SetActive(false);
            });
            Rule(root, 0, 298, 1300, 1);
            Label(root, "面板快捷键", -390, 222, 500, 42, 24);
            Label(root, "点击右侧按钮，然后按下新按键。", -390, 178, 500, 36, 18).color = Muted;
            keyButton = Button(root, "", 390, 206, 500, 60, BeginHotkeyCapture);
            keyLabel = keyButton.GetComponentInChildren<Text>();
            Rule(root, 0, 120, 1300, 1);
            Label(root, "换肤冲突诊断", -390, 46, 500, 42, 24);
            Label(root, "查看各 Mod 的换肤 Hook，拖动调整顺序。", -340, 2, 600, 36, 18).color = Muted;
            Button(root, "打开冲突诊断", 390, 30, 500, 60, OpenDiagnostics);
            settingsStatus = Label(root, "", 0, -350, 1300, 48, 18);
            settingsStatus.color = Muted;
            settingsPanel.SetActive(false);
        }

        private void OpenSettings()
        {
            settingsStatus.text = "";
            UpdateHotkeyLabel();
            settingsPanel.SetActive(true);
        }
    }
}
