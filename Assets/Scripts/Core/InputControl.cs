/*
 * Copyright 2019 Google LLC
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */


using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class InputControl : MonoBehaviour
{
  [SerializeField] UserMain userMain;

  struct ActionMap
  {
    public KeyCode keyCode;
    public KeyCode modKeyCode;
    public KeyCode keyCodeAlt;
    public KeyCode modKeyCodeAlt;
  }

  // Movement and mouse X/Y/wheel are handled with Unity's built in Input manager
  // All other input actions are here
  Dictionary<string, ActionMap> actions = new Dictionary<string, ActionMap>{
    {"Jump",new ActionMap(){
      keyCode=KeyCode.Space,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"View",new ActionMap(){
      keyCode=KeyCode.V,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Action1",new ActionMap(){
      keyCode=KeyCode.Mouse0,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Action2",new ActionMap(){
      keyCode=KeyCode.Mouse1,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"MoveCamera",new ActionMap(){
      keyCode=KeyCode.Mouse1,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"RotateCamera",new ActionMap(){
      keyCode=KeyCode.Mouse2,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"ToggleBuildPlay",new ActionMap(){
      keyCode=KeyCode.Tab,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Sprint",new ActionMap(){
      keyCode=KeyCode.LeftShift,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Pause",new ActionMap(){
      keyCode=KeyCode.P,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Reset",new ActionMap(){
      keyCode=KeyCode.R,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Undo",new ActionMap(){
      keyCode=KeyCode.Z,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.Z,
      modKeyCodeAlt=KeyCode.LeftCommand}},
    {"Redo",new ActionMap(){
      keyCode=KeyCode.Y,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.Y,
      modKeyCodeAlt=KeyCode.LeftCommand}},
    {"Copy",new ActionMap(){
      keyCode=KeyCode.C,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.C,
      modKeyCodeAlt=KeyCode.LeftCommand}},
    {"Delete",new ActionMap(){
      keyCode=KeyCode.Delete,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.Backspace,
      modKeyCodeAlt=KeyCode.None}},
    {"Focus",new ActionMap(){
      keyCode=KeyCode.F,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Snap",new ActionMap(){
      keyCode=KeyCode.LeftControl,
      modKeyCode=KeyCode.LeftControl, //hack
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"PrevToolOption",new ActionMap(){
      keyCode=KeyCode.Q,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"NextToolOption",new ActionMap(){
      keyCode=KeyCode.E,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"PrevToolSecondaryOption",new ActionMap(){
      keyCode=KeyCode.Z,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"NextToolSecondaryOption",new ActionMap(){
      keyCode=KeyCode.X,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"ToolOption1",new ActionMap(){
      keyCode=KeyCode.Alpha1,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"ToolOption2",new ActionMap(){
      keyCode=KeyCode.Alpha2,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"ToolOption3",new ActionMap(){
      keyCode=KeyCode.Alpha3,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"ToolOption4",new ActionMap(){
      keyCode=KeyCode.Alpha4,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Rotate",new ActionMap(){
      keyCode=KeyCode.R,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"ToggleCursor",new ActionMap(){
      keyCode=KeyCode.LeftAlt,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Save",new ActionMap(){
      keyCode=KeyCode.S,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.S,
      modKeyCodeAlt=KeyCode.LeftCommand}},
    {"ListActors",new ActionMap(){
      keyCode=KeyCode.L,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.L,
      modKeyCodeAlt=KeyCode.LeftCommand}},
    {"Console",new ActionMap(){
      keyCode=KeyCode.BackQuote,
      modKeyCode=KeyCode.None,
      keyCodeAlt=KeyCode.None,
      modKeyCodeAlt=KeyCode.None}},
    {"Parent",new ActionMap(){
      keyCode=KeyCode.H,
      modKeyCode=KeyCode.LeftControl,
      keyCodeAlt=KeyCode.H,
      modKeyCodeAlt=KeyCode.LeftCommand}}
  };

  HashSet<KeyCode> overlappingKeycodes = new HashSet<KeyCode>();
  Vector2 touchMove;
  Vector2 touchLookDelta;
  Vector2 touchMouseDelta;
  float touchZoomDelta;
  int touchLookFrame = -1;
  int touchMouseFrame = -1;
  int touchZoomFrame = -1;
  readonly HashSet<string> touchButtonsHeld = new HashSet<string>();
  readonly Dictionary<string, int> touchButtonDownFrames = new Dictionary<string, int>();
  readonly Dictionary<string, int> touchButtonUpFrames = new Dictionary<string, int>();

  public void SetTouchMove(Vector2 value)
  {
    touchMove = Vector2.ClampMagnitude(value, 1f);
  }

  public void AddTouchLookDelta(Vector2 value)
  {
    if (touchLookFrame != Time.frameCount) touchLookDelta = Vector2.zero;
    touchLookDelta += value;
    touchLookFrame = Time.frameCount;
  }

  public void AddTouchMouseDelta(Vector2 value)
  {
    if (touchMouseFrame != Time.frameCount) touchMouseDelta = Vector2.zero;
    touchMouseDelta += value;
    touchMouseFrame = Time.frameCount;
  }

  public void AddTouchZoomDelta(float value)
  {
    if (touchZoomFrame != Time.frameCount) touchZoomDelta = 0f;
    touchZoomDelta += value;
    touchZoomFrame = Time.frameCount;
  }

  public void SetTouchButton(string action, bool held)
  {
    bool wasHeld = touchButtonsHeld.Contains(action);
    if (held == wasHeld) return;
    if (held)
    {
      touchButtonsHeld.Add(action);
      touchButtonDownFrames[action] = Time.frameCount + 1;
    }
    else
    {
      touchButtonsHeld.Remove(action);
      touchButtonUpFrames[action] = Time.frameCount + 1;
    }
  }

  public void ClearTouchInput()
  {
    touchMove = Vector2.zero;
    touchLookDelta = Vector2.zero;
    touchMouseDelta = Vector2.zero;
    touchZoomDelta = 0f;
    touchLookFrame = -1;
    touchMouseFrame = -1;
    touchZoomFrame = -1;
    touchButtonDownFrames.Clear();
    touchButtonUpFrames.Clear();
    foreach (string action in touchButtonsHeld)
      touchButtonUpFrames[action] = Time.frameCount + 1;
    touchButtonsHeld.Clear();
  }

  bool TouchButtonDown(string action)
  {
    return touchButtonDownFrames.TryGetValue(action, out int frame) && frame == Time.frameCount;
  }

  bool TouchButtonUp(string action)
  {
    return touchButtonUpFrames.TryGetValue(action, out int frame) && frame == Time.frameCount;
  }

  public void Setup()
  {
    //see which keys have nones that matter
    foreach (KeyValuePair<string, ActionMap> action in actions)
    {
      PopulateKeyCodeOverlapSet(action.Value, action.Value.keyCode);
      PopulateKeyCodeOverlapSet(action.Value, action.Value.keyCodeAlt);
    }
  }

  bool DoesKeyCodeOverlap(KeyCode kc)
  {
    if (kc == KeyCode.None) return false;
    return overlappingKeycodes.Contains(kc);
  }

  void PopulateKeyCodeOverlapSet(ActionMap comparedAction, KeyCode kc)
  {
    foreach (KeyValuePair<string, ActionMap> action in actions)
    {
      if (comparedAction.Equals(action.Value)) continue;
      if (kc == action.Value.keyCode
      || kc == action.Value.keyCodeAlt)
      {
        overlappingKeycodes.Add(kc);
        break;
      }
    }
  }

  enum ButtonQuery
  {
    Held,
    PressedThisFrame,
    ReleasedThisFrame
  }

  static bool ReadGamepadButton(ButtonControl button, ButtonQuery query)
  {
    switch (query)
    {
      case ButtonQuery.Held: return button.isPressed;
      case ButtonQuery.PressedThisFrame: return button.wasPressedThisFrame;
      case ButtonQuery.ReleasedThisFrame: return button.wasReleasedThisFrame;
      default: return false;
    }
  }

  bool IsGamepadActionEnabled(string action)
  {
    if (GamepadUINavigation.IsConsumingFaceButtons &&
      (action == "Jump" || action == "View" || action == "Action1" || action == "Action2"))
    {
      return false;
    }

    if (action == "Jump" || action == "Action1" || action == "Action2")
    {
      // Face buttons must not become editor clicks while building.
      return userMain != null && !userMain.InEditMode();
    }

    return true;
  }

  bool GetGamepadButton(string action, ButtonQuery query)
  {
    Gamepad gamepad = Gamepad.current;
    if (gamepad == null || !IsGamepadActionEnabled(action)) return false;

    switch (action)
    {
      case "Jump": return ReadGamepadButton(gamepad.buttonSouth, query);
      case "View": return ReadGamepadButton(gamepad.buttonNorth, query);
      case "Action1": return ReadGamepadButton(gamepad.buttonWest, query);
      case "Action2": return ReadGamepadButton(gamepad.buttonEast, query);
      case "Sprint": return ReadGamepadButton(gamepad.leftStickButton, query);
      case "Pause": return ReadGamepadButton(gamepad.startButton, query);
      default: return false;
    }
  }

  public bool GetButton(string action)
  {
    if (!actions.ContainsKey(action)) Debug.Log(action);

    ActionMap map = actions[action];
    return (Input.GetKey(map.keyCode) && ModKeyHeld(map.keyCode, map.modKeyCode)) ||
      (Input.GetKey(map.keyCodeAlt) && ModKeyHeld(map.keyCodeAlt, map.modKeyCodeAlt)) ||
      touchButtonsHeld.Contains(action) ||
      GetGamepadButton(action, ButtonQuery.Held);
  }

  public bool GetButtonDown(string action)
  {
    if (!actions.ContainsKey(action)) Debug.Log(action);

    ActionMap map = actions[action];
    return (Input.GetKeyDown(map.keyCode) && ModKeyHeld(map.keyCode, map.modKeyCode)) ||
      (Input.GetKeyDown(map.keyCodeAlt) && ModKeyHeld(map.keyCodeAlt, map.modKeyCodeAlt)) ||
      TouchButtonDown(action) ||
      GetGamepadButton(action, ButtonQuery.PressedThisFrame);
  }

  public bool GetButtonUp(string action)
  {
    if (!actions.ContainsKey(action)) Debug.Log(action);

    ActionMap map = actions[action];
    return (Input.GetKeyUp(map.keyCode) && ModKeyHeld(map.keyCode, map.modKeyCode)) ||
      (Input.GetKeyUp(map.keyCodeAlt) && ModKeyHeld(map.keyCodeAlt, map.modKeyCodeAlt)) ||
      TouchButtonUp(action) ||
      GetGamepadButton(action, ButtonQuery.ReleasedThisFrame);
  }
  public Vector3 GetMoveAxes()
  {
    float moveY = Input.GetAxis("Move Y");
    Vector2 move = new Vector2(Input.GetAxis("Move X"), Input.GetAxis("Move Z"));
    Gamepad gamepad = Gamepad.current;
    if (gamepad != null)
    {
      Vector2 stick = gamepad.leftStick.ReadValue();
      if (stick != Vector2.zero)
      {
        move += stick;
        if (move.sqrMagnitude > 1f) move.Normalize();
      }

      float vertical = TriggerAxis(gamepad.rightTrigger.ReadValue()) -
        TriggerAxis(gamepad.leftTrigger.ReadValue());
      if (vertical != 0f) moveY = Mathf.Clamp(moveY + vertical, -1f, 1f);
    }

    if (touchMove != Vector2.zero)
    {
      move += touchMove;
      if (move.sqrMagnitude > 1f) move.Normalize();
    }
    return new Vector3(move.x, moveY, move.y);
  }

  static float TriggerAxis(float value)
  {
    const float deadZone = 0.1f;
    value = Mathf.Clamp01(value);
    return value <= deadZone ? 0f : (value - deadZone) / (1f - deadZone);
  }

  public bool IsGamepadLookActive()
  {
    Gamepad gamepad = Gamepad.current;
    return gamepad != null && gamepad.rightStick.ReadValue().sqrMagnitude > 0.01f;
  }

  //ctrl, cmd or none?
  public bool ModKeyHeld(KeyCode primaryKey, KeyCode modKey)
  {
    if (modKey == KeyCode.LeftControl || modKey == KeyCode.RightControl)
    {
      return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
    }
    else if (modKey == KeyCode.LeftCommand || modKey == KeyCode.RightCommand)
    {
      return Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
    }
    else if (modKey == KeyCode.None)
    {
      if (DoesKeyCodeOverlap(primaryKey))
      {
        return !Input.GetKey(KeyCode.LeftControl)
        && !Input.GetKey(KeyCode.RightControl)
        && !Input.GetKey(KeyCode.LeftCommand)
        && !Input.GetKey(KeyCode.RightCommand);
      }
      else
      {
        return true;
      }

    }
    else //unforeseen
    {
      return Input.GetKey(modKey);
    }
  }


  public string GetKeysForAction(string action)
  {
    if (!actions.ContainsKey(action)) return "";

    ActionMap map = actions[action];
    string keys = map.modKeyCode == KeyCode.None ? "" : ScrubName(map.modKeyCode.ToString()) + "+";
    keys += ScrubName(map.keyCode.ToString());

    if (map.keyCodeAlt != KeyCode.None)
    {
      string altKey = map.modKeyCodeAlt == KeyCode.None ? "" : ScrubName(map.modKeyCodeAlt.ToString()) + "+";
      altKey += ScrubName(map.keyCodeAlt.ToString());
      keys += altKey;
    }

    return keys;
  }


  public Vector2 GetLookAxes()
  {
    float invertMod = 1;
    if (userMain.playerOptions.invertMouselook) invertMod = -1;

    Vector2 lookAxes = Input.touchCount > 0
      ? Vector2.zero
      : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    Gamepad gamepad = Gamepad.current;
    if (gamepad != null) lookAxes += gamepad.rightStick.ReadValue();
    if (touchLookFrame == Time.frameCount) lookAxes += touchLookDelta * 0.01f;
    return new Vector2(
      lookAxes.x * userMain.playerOptions.mouseLookSensitivity,
      invertMod * userMain.playerOptions.mouseLookSensitivity * lookAxes.y);
  }

  public float GetZoom()
  {
    float zoom = Input.GetAxis("Mouse ScrollWheel") * userMain.playerOptions.mouseWheelSensitivity;
    if (touchZoomFrame == Time.frameCount) zoom += touchZoomDelta;
    return zoom;
  }

  public Vector2 GetMouseAxes()
  {
    Vector2 axes = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    if (touchMouseFrame == Time.frameCount) axes += touchMouseDelta * 0.01f;
    return axes;
  }

  public int GetNumberKeyDown()
  {
    for (int i = 0; i < 10; i++)
    {
      if (Input.GetKeyDown((KeyCode)(48))) return 9;
      if (Input.GetKeyDown((KeyCode)(48 + i))) return i - 1;
    }
    return -1;
  }

  public static string ConvertMouseButtonName(string name)
  {
    if (name.Contains("Left")) return "LMB";
    if (name.Contains("Right")) return "RMB";
    else if (name.Contains("Middle")) return "MMB";
    else if (name.Contains("Mouse Wheel")) return name.Substring(6, name.Length - 6);
    else return name;
  }

  public static string ScrubName(string name)
  {
    if (name.Contains("Keypad")) return name.Substring(7, name.Length - 7);
    if (name.Contains("Alpha"))
    {
      return name.Substring(5, name.Length - 5);
    }
    if (name.Contains("Control")) return "Ctrl";
    if (name.Contains("Command")) return "Cmd";
    return name;
  }



}




