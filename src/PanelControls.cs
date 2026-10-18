using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PengchengUniform
{
    public sealed class PanelButton : Button
    {
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            Outline focus = GetComponent<Outline>();
            if (focus != null)
                focus.enabled = state == SelectionState.Selected || state == SelectionState.Highlighted;
            transform.localScale = state == SelectionState.Pressed ? new Vector3(0.98f, 0.98f, 1) : Vector3.one;
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            // Keep keyboard-selected presets visible inside their bounded scroll region.
            ScrollRect scroll = GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            RectTransform rect = GetComponent<RectTransform>();
            float offset = scroll.content.anchoredPosition.y;
            float top = offset + rect.anchoredPosition.y + rect.rect.height * (1f - rect.pivot.y);
            float bottom = top - rect.rect.height;
            if (top > 0) offset -= top;
            else if (bottom < -scroll.viewport.rect.height) offset += -scroll.viewport.rect.height - bottom;
            Vector2 position = scroll.content.anchoredPosition;
            position.y = Mathf.Clamp(offset, 0, Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height));
            scroll.content.anchoredPosition = position;
        }
    }

    public sealed class PanelInputField : InputField
    {
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            Outline focus = GetComponent<Outline>();
            if (focus != null) focus.enabled = state == SelectionState.Selected || isFocused;
        }
    }
}
