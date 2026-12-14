using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class AndroidTouchControls : MonoBehaviour
{
  bool previousMouseTouchSimulation;

  Canvas canvas;
  RectTransform controlsRoot;
  UserMain userMain;
  InputControl inputControl;
  Rect lastSafeArea;
  readonly Dictionary<int, Vector2> cameraTouchPositions = new Dictionary<int, Vector2>();
  bool cameraGestureActive;
  float previousPinchDistance;
  int lookFingerId = -1;
  static Sprite circleSprite;
  static Texture2D circleTexture;

  public static void Install(NavigationControls navigationControls, UserMain userMain, InputControl inputControl)
  {
    if (Application.platform != RuntimePlatform.Android || navigationControls == null || inputControl == null) return;
    if (navigationControls.GetComponentInChildren<AndroidTouchControls>(true) != null) return;

    var root = new GameObject("AndroidTouchControls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
    root.transform.SetParent(navigationControls.transform, false);
    var controls = root.AddComponent<AndroidTouchControls>();
    controls.Initialize(userMain, inputControl);
  }

  void Initialize(UserMain main, InputControl input)
  {
    userMain = main;
    inputControl = input;
    previousMouseTouchSimulation = Input.simulateMouseWithTouches;
    canvas = GetComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    canvas.overrideSorting = true;
    canvas.sortingOrder = 5;

    var scaler = GetComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1280, 720);
    scaler.matchWidthOrHeight = 0.5f;

    var root = new GameObject("Controls", typeof(RectTransform));
    controlsRoot = (RectTransform)root.transform;
    controlsRoot.SetParent(transform, false);
    controlsRoot.anchorMin = Vector2.zero;
    controlsRoot.anchorMax = Vector2.one;
    controlsRoot.offsetMin = Vector2.zero;
    controlsRoot.offsetMax = Vector2.zero;

    CreateJoystick();
    CreateActionButton("JumpButton", "↑", "Jump", new Vector2(1, 0), new Vector2(-125, 145), 124);
    CreateActionButton("PrimaryActionButton", "A", "Action1", new Vector2(1, 0), new Vector2(-275, 95), 104);
    CreateActionButton("SecondaryActionButton", "B", "Action2", new Vector2(1, 0), new Vector2(-185, 265), 104);
    CreateActionButton("SprintButton", "RUN", "Sprint", new Vector2(1, 0), new Vector2(-315, 245), 96);

    EnsureInputModule();
    ApplySafeArea();
  }

  void Update()
  {
    bool editing = userMain.InEditMode();
    UpdateCameraGesture(editing);
    bool simulateMouse = editing && !cameraGestureActive;
    if (Input.simulateMouseWithTouches != simulateMouse)
      Input.simulateMouseWithTouches = simulateMouse;
    bool shouldShow = !editing && !userMain.KeyLock();
    if (controlsRoot.gameObject.activeSelf != shouldShow)
    {
      controlsRoot.gameObject.SetActive(shouldShow);
      lookFingerId = -1;
      if (!shouldShow) inputControl.ClearTouchInput();
    }
    if (!shouldShow) return;

    if (Screen.safeArea != lastSafeArea) ApplySafeArea();
    UpdateLookInput();
  }

  void UpdateCameraGesture(bool editing)
  {
    int firstId = -1;
    int secondId = -1;
    Vector2 firstPosition = Vector2.zero;
    Vector2 secondPosition = Vector2.zero;
    for (int i = 0; i < Input.touchCount; i++)
    {
      Touch touch = Input.GetTouch(i);
      if (touch.phase == TouchPhase.Began && IsOverUi(touch.fingerId)) continue;
      if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
      {
        cameraTouchPositions.Remove(touch.fingerId);
        continue;
      }
      if (!cameraTouchPositions.ContainsKey(touch.fingerId) && touch.phase != TouchPhase.Began) continue;
      if (firstId < 0)
      {
        firstId = touch.fingerId;
        firstPosition = touch.position;
      }
      else if (secondId < 0)
      {
        secondId = touch.fingerId;
        secondPosition = touch.position;
      }
    }

    // Two-finger pan/pinch is useful while editing and for isometric play mode.
    // First/third-person play mode uses the single-finger look gesture below.
    bool panGestureSupported = editing || userMain.GetCameraView() == CameraView.Isometric;
    bool active = panGestureSupported && firstId >= 0 && secondId >= 0;
    inputControl.SetTouchButton("MoveCamera", active);
    if (active)
    {
      Vector2 centroid = (firstPosition + secondPosition) * 0.5f;
      Vector2 previousFirst = Vector2.zero;
      Vector2 previousSecond = Vector2.zero;
      bool hadPreviousPositions =
        cameraTouchPositions.TryGetValue(firstId, out previousFirst) &&
        cameraTouchPositions.TryGetValue(secondId, out previousSecond);
      float distance = Vector2.Distance(firstPosition, secondPosition);
      if (cameraGestureActive && hadPreviousPositions)
      {
        Vector2 previousCentroid = (previousFirst + previousSecond) * 0.5f;
        inputControl.AddTouchMouseDelta(centroid - previousCentroid);
        inputControl.AddTouchZoomDelta((distance - previousPinchDistance) / Mathf.Max(1f, Screen.height) * 3f);
      }
      previousPinchDistance = distance;
    }
    else
    {
      previousPinchDistance = 0f;
    }
    for (int i = 0; i < Input.touchCount; i++)
    {
      Touch touch = Input.GetTouch(i);
      if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled &&
          cameraTouchPositions.ContainsKey(touch.fingerId))
        cameraTouchPositions[touch.fingerId] = touch.position;
    }
    if (firstId >= 0) cameraTouchPositions[firstId] = firstPosition;
    if (secondId >= 0) cameraTouchPositions[secondId] = secondPosition;
    cameraGestureActive = active;
  }

  void EnsureInputModule()
  {
    EventSystem eventSystem = EventSystem.current;
    if (eventSystem == null)
    {
      var eventSystemObject = new GameObject("AndroidTouchEventSystem", typeof(EventSystem));
      eventSystemObject.transform.SetParent(transform, false);
      eventSystem = eventSystemObject.GetComponent<EventSystem>();
    }

    var legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
    if (legacyModule != null) legacyModule.enabled = false;

    var inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
    if (inputModule == null) inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
    inputModule.AssignDefaultActions();
  }

  void ApplySafeArea()
  {
    lastSafeArea = Screen.safeArea;
    controlsRoot.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
    controlsRoot.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
    controlsRoot.offsetMin = Vector2.zero;
    controlsRoot.offsetMax = Vector2.zero;
  }

  void UpdateLookInput()
  {
    for (int i = 0; i < Input.touchCount; i++)
    {
      Touch touch = Input.GetTouch(i);
      if (touch.phase == TouchPhase.Began && lookFingerId < 0 &&
          touch.position.x >= Screen.width * 0.5f && touch.position.y >= Screen.height * 0.36f &&
          !IsOverUi(touch.fingerId))
      {
        lookFingerId = touch.fingerId;
      }

      if (touch.fingerId != lookFingerId) continue;
      if (touch.phase == TouchPhase.Moved)
        inputControl.AddTouchLookDelta(touch.deltaPosition);
      if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        lookFingerId = -1;
    }
  }

  static bool IsOverUi(int fingerId)
  {
    return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
  }

  void CreateJoystick()
  {
    RectTransform background = CreateImage("MoveJoystick", controlsRoot, new Vector2(0, 0), new Vector2(150, 150), 200,
      new Color(0.02f, 0.03f, 0.05f, 0.62f), true);
    var knob = CreateImage("MoveKnob", background, new Vector2(0.5f, 0.5f), Vector2.zero, 84,
      new Color(0.9f, 0.94f, 1f, 0.9f), false);
    var joystick = background.gameObject.AddComponent<AndroidTouchJoystick>();
    joystick.Configure(inputControl, knob);
  }

  void CreateActionButton(string name, string label, string action, Vector2 anchor, Vector2 position, float size)
  {
    RectTransform rect = CreateImage(name, controlsRoot, anchor, position, size,
      new Color(0.08f, 0.18f, 0.3f, 0.78f), true);
    Image image = rect.GetComponent<Image>();
    var button = rect.gameObject.AddComponent<Button>();
    button.targetGraphic = image;
    var touchButton = rect.gameObject.AddComponent<AndroidTouchButton>();
    touchButton.Configure(inputControl, action);

    var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
    var labelRect = (RectTransform)labelObject.transform;
    labelRect.SetParent(rect, false);
    labelRect.anchorMin = Vector2.zero;
    labelRect.anchorMax = Vector2.one;
    labelRect.offsetMin = Vector2.zero;
    labelRect.offsetMax = Vector2.zero;
    var text = labelObject.GetComponent<TextMeshProUGUI>();
    text.font = TMP_Settings.defaultFontAsset;
    text.text = label;
    text.fontSize = size * 0.34f;
    text.fontStyle = FontStyles.Bold;
    text.alignment = TextAlignmentOptions.Center;
    text.outlineWidth = 0.22f;
    text.outlineColor = new Color(0f, 0f, 0f, 0.9f);
    text.raycastTarget = false;
  }

  static RectTransform CreateImage(string name, Transform parent, Vector2 anchor, Vector2 position, float size, Color color, bool raycastTarget)
  {
    var item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    var rect = (RectTransform)item.transform;
    rect.SetParent(parent, false);
    rect.anchorMin = anchor;
    rect.anchorMax = anchor;
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.sizeDelta = new Vector2(size, size);
    rect.anchoredPosition = position;
    var image = item.GetComponent<Image>();
    image.sprite = GetCircleSprite();
    image.color = color;
    image.raycastTarget = raycastTarget;
    if (raycastTarget)
    {
      var outline = item.AddComponent<Outline>();
      outline.effectColor = new Color(1f, 1f, 1f, 0.72f);
      outline.effectDistance = new Vector2(2f, -2f);
    }
    return rect;
  }

  static Sprite GetCircleSprite()
  {
    if (circleSprite != null) return circleSprite;
    const int size = 64;
    circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var pixels = new Color32[size * size];
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
        float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
        byte alpha = (byte)(Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 12f) * 255f);
        pixels[y * size + x] = new Color32(255, 255, 255, alpha);
      }
    }
    circleTexture.SetPixels32(pixels);
    circleTexture.Apply(false, true);
    circleSprite = Sprite.Create(circleTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    return circleSprite;
  }

  void OnDestroy()
  {
    Input.simulateMouseWithTouches = previousMouseTouchSimulation;
    if (inputControl != null) inputControl.ClearTouchInput();
    if (circleSprite != null) Destroy(circleSprite);
    if (circleTexture != null) Destroy(circleTexture);
    circleSprite = null;
    circleTexture = null;
  }
}

public sealed class AndroidTouchJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
{
  InputControl inputControl;
  RectTransform pad;
  RectTransform knob;
  int activePointer = int.MinValue;

  public void Configure(InputControl input, RectTransform knobTransform)
  {
    inputControl = input;
    pad = (RectTransform)transform;
    knob = knobTransform;
  }

  public void OnPointerDown(PointerEventData eventData)
  {
    if (activePointer != int.MinValue) return;
    activePointer = eventData.pointerId;
    OnDrag(eventData);
  }

  public void OnDrag(PointerEventData eventData)
  {
    if (eventData.pointerId != activePointer) return;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
    float radius = Mathf.Min(pad.rect.width, pad.rect.height) * 0.35f;
    Vector2 value = Vector2.ClampMagnitude(local / radius, 1f);
    knob.anchoredPosition = value * radius;
    if (inputControl != null) inputControl.SetTouchMove(value);
  }

  public void OnPointerUp(PointerEventData eventData)
  {
    Release(eventData.pointerId);
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    Release(eventData.pointerId);
  }
  void OnDisable()
  {
    activePointer = int.MinValue;
    if (knob != null) knob.anchoredPosition = Vector2.zero;
    if (inputControl != null) inputControl.SetTouchMove(Vector2.zero);
  }

  void Release(int pointerId)
  {
    if (pointerId != activePointer) return;
    activePointer = int.MinValue;
    knob.anchoredPosition = Vector2.zero;
    if (inputControl != null) inputControl.SetTouchMove(Vector2.zero);
  }
}

public sealed class AndroidTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
  readonly HashSet<int> pointers = new HashSet<int>();
  InputControl inputControl;
  string action;

  public void Configure(InputControl input, string actionName)
  {
    inputControl = input;
    action = actionName;
  }

  public void OnPointerDown(PointerEventData eventData)
  {
    if (pointers.Add(eventData.pointerId) && pointers.Count == 1 && inputControl != null)
      inputControl.SetTouchButton(action, true);
  }

  public void OnPointerUp(PointerEventData eventData)
  {
    Release(eventData.pointerId);
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    Release(eventData.pointerId);
  }

  void OnDisable()
  {
    ReleaseAll();
  }

  void OnDestroy()
  {
    ReleaseAll();
  }

  void Release(int pointerId)
  {
    if (!pointers.Remove(pointerId) || pointers.Count != 0 || inputControl == null) return;
    inputControl.SetTouchButton(action, false);
  }

  void ReleaseAll()
  {
    if (pointers.Count == 0) return;
    pointers.Clear();
    if (inputControl != null) inputControl.SetTouchButton(action, false);
  }
}
