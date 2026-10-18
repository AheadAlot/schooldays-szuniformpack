using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PengchengUniform
{
    public sealed class HookDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action<PointerEventData> Begin;
        internal Action<PointerEventData> Move;
        internal Action<PointerEventData> End;
        internal Action Cancel;
        private PointerEventData pointer;

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            pointer = data;
            if (Begin != null) Begin(data);
        }
        public void OnDrag(PointerEventData data) { if (pointer != null) pointer = data; }
        private void Update() { if (pointer != null && Move != null) Move(pointer); }
        public void OnEndDrag(PointerEventData data)
        {
            if (pointer == null) return;
            pointer = null;
            if (End != null) End(data);
        }
        private void OnDisable()
        {
            if (pointer == null) return;
            pointer = null;
            if (Cancel != null) Cancel();
        }
    }
}
