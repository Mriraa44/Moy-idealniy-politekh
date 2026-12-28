using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Единая обёртка над вводом. Работает и со старым Input Manager,
// и с новым Input System (в Unity 6 по умолчанию включён новый).
public static class Inp
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    public static bool Left  { get { var k = Keyboard.current; return k != null && (k.aKey.isPressed || k.leftArrowKey.isPressed); } }
    public static bool Right { get { var k = Keyboard.current; return k != null && (k.dKey.isPressed || k.rightArrowKey.isPressed); } }
    public static bool Up    { get { var k = Keyboard.current; return k != null && (k.wKey.isPressed || k.upArrowKey.isPressed); } }
    public static bool Down  { get { var k = Keyboard.current; return k != null && (k.sKey.isPressed || k.downArrowKey.isPressed); } }
    public static bool JumpDown  { get { var k = Keyboard.current; return k != null && k.spaceKey.wasPressedThisFrame; } }
    public static bool EDown     { get { var k = Keyboard.current; return k != null && k.eKey.wasPressedThisFrame; } }
    public static bool EnterDown { get { var k = Keyboard.current; return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame); } }
    public static bool SkipDayDown { get { var k = Keyboard.current; return k != null && k.f9Key.wasPressedThisFrame; } }
    public static bool EscDown   { get { var k = Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame; } }
    public static bool AnyKeyDown
    {
        get
        {
            var k = Keyboard.current; var m = Mouse.current;
            return (k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
        }
    }
#else
    public static bool Left  { get { return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow); } }
    public static bool Right { get { return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow); } }
    public static bool Up    { get { return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow); } }
    public static bool Down  { get { return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow); } }
    public static bool JumpDown  { get { return Input.GetKeyDown(KeyCode.Space); } }
    public static bool EDown     { get { return Input.GetKeyDown(KeyCode.E); } }
    public static bool EnterDown { get { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter); } }
    public static bool SkipDayDown { get { return Input.GetKeyDown(KeyCode.F9); } }
    public static bool EscDown   { get { return Input.GetKeyDown(KeyCode.Escape); } }
    public static bool AnyKeyDown { get { return Input.anyKeyDown; } }
#endif
}
