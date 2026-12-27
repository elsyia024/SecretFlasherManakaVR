using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3UiPointerDispatcher
{
	private const float CustomMissionPhoneScrollStep = 60f;

	private const float ChildSliderStepNormalized = 0.005f;

	private const float ChildSliderInitialRepeatSeconds = 0.33f;

	private const float ChildSliderMinimumRepeatSeconds = 0.06f;

	private const float ChildSliderRepeatAcceleration = 0.75f;

	private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();

	private static Slider? lockedChildSlider;

	private static bool childSliderInputActive;

	private static float nextChildSliderInputTime;

	private static float childSliderRepeatSeconds = 0.33f;

	private static float childSliderDirectionSign;

	private GameObject? hoveredObject;

	private GameObject? hoveredEnterHandler;

	private GameObject? pressedObject;

	private GameObject? rawPressedObject;

	private RaycastResult pressRaycast;

	private bool eligibleForClick;

	public void Tick(Quest3VirtualInputState state)
	{
		if (!state.IsCursorMode)
		{
			ReleaseHover();
			ResetChildSliderLock();
			TryDispatchChildScrollRectScroll(state, Vector2.zero);
			return;
		}
		if (!state.UiContext.ShouldDriveChildSlider || Mathf.Abs(state.ChildSliderDelta) <= 0.001f)
		{
			ResetChildSliderLock();
		}
		try
		{
			Vector2 screenPoint = Vector2.zero;
			if (!Quest3CursorRay.TryCreate(state, out var ray) || !VrUiBridge.TryRaycastCapturedScreen(ray.Origin, ray.Direction, out screenPoint))
			{
				EventSystem current = EventSystem.current;
				if (current != null)
				{
					DispatchHover(null, CreateEventData(current, screenPoint));
				}
				else
				{
					ReleaseHover();
				}
				if (state.IsMouseButtonUpFrame(0))
				{
					DispatchPointerUp(null, screenPoint);
				}
				return;
			}
			EventSystem current2 = EventSystem.current;
			if (!(current2 == null))
			{
				PointerEventData eventData = CreateEventData(current2, screenPoint);
				RaycastResult raycastResult = Raycast(current2, eventData);
				GameObject gameObject = raycastResult.gameObject;
				SafeSetCurrentRaycast(eventData, raycastResult);
				DispatchHover(gameObject, eventData);
				TryDriveChildSlider(state, gameObject);
				if (!TryDispatchChildScrollRectScroll(state, screenPoint) && !TryDispatchCustomMissionPhoneScroll(state, gameObject, eventData))
				{
					DispatchScroll(gameObject, eventData, state.MouseScrollDelta);
				}
				if (state.IsMouseButtonDownFrame(0))
				{
					DispatchPointerDown(gameObject, eventData, raycastResult);
				}
				if (state.IsMouseButtonUpFrame(0))
				{
					DispatchPointerUp(gameObject, eventData);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public void Shutdown()
	{
		ReleaseHover();
		ResetChildSliderLock();
		pressedObject = null;
		rawPressedObject = null;
		eligibleForClick = false;
		raycastResults.Clear();
	}

	private static PointerEventData CreateEventData(EventSystem eventSystem, Vector2 screenPoint)
	{
		return new PointerEventData(eventSystem)
		{
			pointerId = -1,
			position = screenPoint,
			delta = Vector2.zero,
			button = PointerEventData.InputButton.Left,
			clickCount = 1,
			clickTime = Time.unscaledTime,
			useDragThreshold = true
		};
	}

	private static void SafeSetCurrentRaycast(PointerEventData eventData, RaycastResult raycast)
	{
		try
		{
			eventData.pointerCurrentRaycast = raycast;
		}
		catch
		{
		}
	}

	private RaycastResult Raycast(EventSystem eventSystem, PointerEventData eventData)
	{
		raycastResults.Clear();
		eventSystem.RaycastAll(eventData, raycastResults);
		for (int i = 0; i < raycastResults.Count; i++)
		{
			RaycastResult raycastResult = raycastResults[i];
			if (raycastResult.gameObject != null && raycastResult.gameObject.activeInHierarchy)
			{
				return raycastResult;
			}
		}
		return null;
	}

	private void DispatchHover(GameObject? currentObject, PointerEventData eventData)
	{
		GameObject gameObject = ((currentObject == null) ? null : ExecuteEvents.GetEventHandler<IPointerEnterHandler>(currentObject));
		if (!(hoveredObject == currentObject) || !(hoveredEnterHandler == gameObject))
		{
			if (hoveredEnterHandler != null)
			{
				ExecuteEvents.Execute(hoveredEnterHandler, eventData, ExecuteEvents.pointerExitHandler);
			}
			hoveredObject = currentObject;
			hoveredEnterHandler = gameObject;
			if (hoveredEnterHandler != null)
			{
				ExecuteEvents.Execute(hoveredEnterHandler, eventData, ExecuteEvents.pointerEnterHandler);
			}
		}
	}

	private void ReleaseHover()
	{
		if (hoveredEnterHandler == null)
		{
			hoveredObject = null;
			return;
		}
		EventSystem current = EventSystem.current;
		if (current != null)
		{
			PointerEventData eventData = CreateEventData(current, Vector2.zero);
			ExecuteEvents.Execute(hoveredEnterHandler, eventData, ExecuteEvents.pointerExitHandler);
		}
		hoveredObject = null;
		hoveredEnterHandler = null;
	}

	private static void DispatchScroll(GameObject? currentObject, PointerEventData eventData, Vector2 scrollDelta)
	{
		if (!(currentObject == null) && !(scrollDelta.sqrMagnitude <= 0.0001f))
		{
			eventData.scrollDelta = scrollDelta;
			ExecuteEvents.ExecuteHierarchy(currentObject, eventData, ExecuteEvents.scrollHandler);
		}
	}

	private static bool TryDispatchChildScrollRectScroll(Quest3VirtualInputState state, Vector2 screenPoint)
	{
		if (!state.UiContext.ShouldScrollChildScrollRect || state.MouseScrollDelta.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		GameObject menuPanelObject = state.UiContext.MenuPanelObject;
		if (menuPanelObject == null)
		{
			return false;
		}
		ScrollRect scrollRect = FindActiveChildScrollRect(menuPanelObject);
		if (scrollRect == null || scrollRect.gameObject == null)
		{
			return false;
		}
		EventSystem current = EventSystem.current;
		if (current == null)
		{
			return false;
		}
		PointerEventData pointerEventData = CreateEventData(current, screenPoint);
		pointerEventData.scrollDelta = state.MouseScrollDelta;
		ExecuteEvents.Execute(scrollRect.gameObject, pointerEventData, ExecuteEvents.scrollHandler);
		return true;
	}

	private static bool TryDispatchCustomMissionPhoneScroll(Quest3VirtualInputState state, GameObject? currentObject, PointerEventData eventData)
	{
		if (!state.IsCursorMode || currentObject == null || !IsInsideCustomMissionPhone(currentObject))
		{
			return false;
		}
		Vector2 scrollDelta;
		switch (state.CursorStickDirection)
		{
		case Quest3StickDirection.Up:
			scrollDelta = new Vector2(0f, 60f);
			break;
		case Quest3StickDirection.Down:
			scrollDelta = new Vector2(0f, -60f);
			break;
		default:
			return false;
		}
		eventData.scrollDelta = scrollDelta;
		return ExecuteEvents.ExecuteHierarchy(currentObject, eventData, ExecuteEvents.scrollHandler) != null;
	}

	private static bool IsInsideCustomMissionPhone(GameObject gameObject)
	{
		Transform transform = gameObject.transform;
		while (transform != null)
		{
			GameObject gameObject2 = transform.gameObject;
			if (gameObject2 != null && string.Equals(gameObject2.name ?? string.Empty, "MyPhoneGUI", StringComparison.Ordinal))
			{
				return true;
			}
			transform = transform.parent;
		}
		return false;
	}

	private static bool TryDriveChildSlider(Quest3VirtualInputState state, GameObject? currentObject)
	{
		if (!state.UiContext.ShouldDriveChildSlider || !(Mathf.Abs(state.ChildSliderDelta) > 0.001f))
		{
			ResetChildSliderLock();
			return false;
		}
		float a = Mathf.Sign(state.ChildSliderDelta);
		if (!childSliderInputActive)
		{
			GameObject menuPanelObject = state.UiContext.MenuPanelObject;
			if (menuPanelObject == null)
			{
				ResetChildSliderLock();
				return false;
			}
			lockedChildSlider = FindFirstSliderNearRaycastObject(menuPanelObject, currentObject);
			if (lockedChildSlider == null)
			{
				lockedChildSlider = FindFirstChildSlider(menuPanelObject);
			}
			childSliderInputActive = true;
			childSliderDirectionSign = a;
			childSliderRepeatSeconds = 0.33f;
			nextChildSliderInputTime = 0f;
		}
		if (lockedChildSlider == null)
		{
			return false;
		}
		if (!IsUsableSlider(lockedChildSlider))
		{
			ClearLockedChildSliderOnly();
			return false;
		}
		if (!Mathf.Approximately(a, childSliderDirectionSign))
		{
			childSliderDirectionSign = a;
			childSliderRepeatSeconds = 0.33f;
			nextChildSliderInputTime = 0f;
		}
		if (Time.unscaledTime < nextChildSliderInputTime)
		{
			return true;
		}
		if (!TryDriveSlider(lockedChildSlider, state.ChildSliderDelta))
		{
			ClearLockedChildSliderOnly();
			return false;
		}
		nextChildSliderInputTime = Time.unscaledTime + childSliderRepeatSeconds;
		childSliderRepeatSeconds = Mathf.Max(0.06f, childSliderRepeatSeconds * 0.75f);
		return true;
	}

	private static bool TryDriveSlider(Slider? slider, float direction)
	{
		if (!IsUsableSlider(slider))
		{
			return false;
		}
		float num = slider.maxValue - slider.minValue;
		if (num <= 0.0001f)
		{
			return false;
		}
		float num2 = (slider.wholeNumbers ? Mathf.Max(1f, num * 0.005f) : (num * 0.005f));
		slider.value = Mathf.Clamp(slider.value + direction * num2, slider.minValue, slider.maxValue);
		return true;
	}

	private static Slider? FindFirstSliderNearRaycastObject(GameObject root, GameObject? currentObject)
	{
		if (currentObject == null || root.transform == null || currentObject.transform == null)
		{
			return null;
		}
		Transform transform = root.transform;
		Transform transform2 = currentObject.transform;
		if (transform2 != transform && !transform2.IsChildOf(transform))
		{
			return null;
		}
		while (transform2 != null && transform2 != transform)
		{
			Slider component = transform2.GetComponent<Slider>();
			if (IsUsableSlider(component))
			{
				return component;
			}
			component = FindFirstChildSlider(transform2.gameObject);
			if (component != null)
			{
				return component;
			}
			transform2 = transform2.parent;
		}
		return null;
	}

	private static Slider? FindFirstChildSlider(GameObject root)
	{
		Il2CppArrayBase<Slider> componentsInChildren = root.GetComponentsInChildren<Slider>(includeInactive: true);
		if (componentsInChildren == null)
		{
			return null;
		}
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Slider slider = componentsInChildren[i];
			if (IsUsableSlider(slider))
			{
				return slider;
			}
		}
		return null;
	}

	private static bool IsUsableSlider(Slider? slider)
	{
		if (slider != null && slider.gameObject != null && slider.gameObject.activeInHierarchy && slider.enabled)
		{
			return slider.interactable;
		}
		return false;
	}

	private static void ResetChildSliderLock()
	{
		lockedChildSlider = null;
		childSliderInputActive = false;
		nextChildSliderInputTime = 0f;
		childSliderRepeatSeconds = 0.33f;
		childSliderDirectionSign = 0f;
	}

	private static void ClearLockedChildSliderOnly()
	{
		lockedChildSlider = null;
		nextChildSliderInputTime = 0f;
		childSliderRepeatSeconds = 0.33f;
		childSliderDirectionSign = 0f;
	}

	private static ScrollRect? FindActiveChildScrollRect(GameObject root)
	{
		Il2CppArrayBase<ScrollRect> componentsInChildren = root.GetComponentsInChildren<ScrollRect>(includeInactive: true);
		if (componentsInChildren == null)
		{
			return null;
		}
		ScrollRect scrollRect = null;
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ScrollRect scrollRect2 = componentsInChildren[i];
			if (!(scrollRect2 == null))
			{
				if (scrollRect == null)
				{
					scrollRect = scrollRect2;
				}
				if (scrollRect2.gameObject != null && scrollRect2.gameObject.activeInHierarchy && scrollRect2.enabled)
				{
					return scrollRect2;
				}
			}
		}
		return scrollRect;
	}

	private void DispatchPointerDown(GameObject? currentObject, PointerEventData eventData, RaycastResult raycast)
	{
		pressedObject = null;
		rawPressedObject = currentObject;
		pressRaycast = raycast;
		eligibleForClick = currentObject != null;
		if (!(currentObject == null))
		{
			SafePreparePressEvent(eventData, currentObject, raycast);
			GameObject gameObject = ExecuteEvents.ExecuteHierarchy(currentObject, eventData, ExecuteEvents.pointerDownHandler);
			if (gameObject == null)
			{
				gameObject = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentObject);
			}
			pressedObject = gameObject;
			SafeSetPointerPress(eventData, pressedObject);
		}
	}

	private void DispatchPointerUp(GameObject? currentObject, Vector2 screenPoint)
	{
		EventSystem current = EventSystem.current;
		if (current == null)
		{
			ClearPress();
			return;
		}
		PointerEventData eventData = CreateEventData(current, screenPoint);
		DispatchPointerUp(currentObject, eventData);
	}

	private void DispatchPointerUp(GameObject? currentObject, PointerEventData eventData)
	{
		if (pressedObject != null)
		{
			SafeSetPointerPress(eventData, pressedObject);
			ExecuteEvents.Execute(pressedObject, eventData, ExecuteEvents.pointerUpHandler);
		}
		GameObject gameObject = ((currentObject == null) ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentObject));
		if (eligibleForClick && pressedObject != null && pressedObject == gameObject)
		{
			ExecuteEvents.Execute(pressedObject, eventData, ExecuteEvents.pointerClickHandler);
		}
		ClearPress();
	}

	private void SafePreparePressEvent(PointerEventData eventData, GameObject currentObject, RaycastResult raycast)
	{
		try
		{
			eventData.eligibleForClick = true;
			eventData.pressPosition = eventData.position;
			eventData.pointerPressRaycast = raycast;
			eventData.rawPointerPress = currentObject;
		}
		catch (Exception)
		{
		}
	}

	private void SafeSetPointerPress(PointerEventData eventData, GameObject? target)
	{
		try
		{
			eventData.pointerPress = target;
		}
		catch (Exception)
		{
		}
	}

	private void ClearPress()
	{
		pressedObject = null;
		rawPressedObject = null;
		eligibleForClick = false;
		pressRaycast = null;
	}
}
