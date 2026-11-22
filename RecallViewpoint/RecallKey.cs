using UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecallViewpoint
{
    // Ctrl+B goes back to the last view.
    internal sealed class RecallKey : MonoBehaviour
    {
        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || CameraSelector.shared == null)
                return;
            if (!kb.bKey.wasPressedThisFrame || !kb.ctrlKey.isPressed || kb.shiftKey.isPressed || kb.altKey.isPressed)
                return;
            if (EditorInput.IsTextFieldFocused())
                return;
            Viewpoints.Recall();
        }
    }
}
