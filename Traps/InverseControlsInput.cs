namespace SbgArchipelago.Traps
{
    /// <summary>
    /// Reads the player's jump key through the game's own input actions, so it follows whatever the player has bound it to.
    /// </summary>
    internal static class InverseControlsInput
    {
        private const float PRESSED_THRESHOLD = 0.5f;

        /// <summary>
        /// Whether the key or button bound to Jump is held down right now.
        /// </summary>
        internal static bool IsJumpKeyHeld()
        {
            // The game's own PlayerInput class, not the input system's one of the same name.
            UnityEngine.InputSystem.InputAction jump = global::PlayerInput.Controls?.Gameplay.Jump;
            return jump != null && jump.ReadValue<float>() > PRESSED_THRESHOLD;
        }
    }
}
