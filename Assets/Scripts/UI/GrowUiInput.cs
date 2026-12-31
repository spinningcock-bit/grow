using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Grow.UI
{
    public static class GrowUiInput
    {
        public static bool IsPointerOverInteractiveUi()
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            PointerEventData pointerData = new(EventSystem.current)
            {
                position = ReadPointerPosition()
            };

            List<RaycastResult> results = new();
            EventSystem.current.RaycastAll(pointerData, results);
            return results.Count > 0;
        }

        static UnityEngine.Vector2 ReadPointerPosition()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                return mouse.position.ReadValue();
            }

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.primaryTouch.press.isPressed)
            {
                return touchscreen.primaryTouch.position.ReadValue();
            }

            return UnityEngine.Vector2.zero;
        }
    }
}