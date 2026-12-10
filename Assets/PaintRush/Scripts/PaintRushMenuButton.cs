using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaintRush
{
    public sealed class PaintRushMenuButton : Button
    {
        private bool hovered;
        private bool pressed;
        private bool selected;
        private float pressUntil;
        private Color accent;
        private Image border;

        public void Style(Image outline, Color tint)
        {
            border = outline;
            accent = tint;
            transition = Transition.None;
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (!hovered && IsInteractable()) MenuAudio.Play(MenuCue.Focus);
            hovered = true;
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            hovered = false;
            pressed = false;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            pressed = eventData.button == PointerEventData.InputButton.Left;
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            pressed = false;
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            if (!hovered && !selected && IsInteractable() && eventData is AxisEventData)
                MenuAudio.Play(MenuCue.Focus);
            selected = true;
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            selected = false;
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (!IsInteractable()) return;
            pressUntil = Time.unscaledTime + .10f;
            onClick.Invoke();
        }

        private void Update()
        {
            if (border == null) return;
            bool focused = hovered || selected;
            float amount = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 19f);
            float scale = pressed || Time.unscaledTime < pressUntil ? .981f : focused ? 1.014f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale, amount);
            border.color = Color.Lerp(border.color, focused ? accent : PaintRushMenus.Steel, amount);
            if (image != null)
                image.color = Color.Lerp(image.color, focused ? new Color32(32, 55, 72, 255) : new Color32(20, 35, 49, 255), amount);
        }
    }
}
