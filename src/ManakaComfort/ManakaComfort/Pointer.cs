using System;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using SecretFlasherManakaVR.InputMapping;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ManakaComfort;

[HarmonyPatch(typeof(SecretFlasherManakaVR.InputMapping.Quest3UiPointerDispatcher), "Tick")]
internal static class Pointer
{
	private static List<RaycastResult> hits;

	private static PointerEventData ev;

	private static EventSystem system;

	private static RaycastResult emptyHit;

	private static GameObject hover;

	private static GameObject press;

	private static GameObject drag;

	private static GameObject click;

	private static bool held;

	private static bool dragged;

	private static bool mustRelease;

	private static bool warned;

	private static Vector2 origin;

	private static void Release(bool allowClick, GameObject current)
	{
		if (ev != null)
		{
			if (press != null)
			{
				ExecuteEvents.Execute(press, ev, ExecuteEvents.pointerUpHandler);
			}
			if (dragged && drag != null)
			{
				ExecuteEvents.Execute(drag, ev, ExecuteEvents.endDragHandler);
			}
			if (allowClick && !dragged && click != null && current != null && click == ExecuteEvents.GetEventHandler<IPointerClickHandler>(current))
			{
				ExecuteEvents.Execute(click, ev, ExecuteEvents.pointerClickHandler);
			}
			ev.pointerPress = null;
			ev.pointerDrag = null;
			ev.dragging = false;
			ev.eligibleForClick = false;
		}
		press = (drag = (click = null));
		dragged = false;
	}

	internal static void Cancel()
	{
		Release(allowClick: false, null);
		if (hover != null && ev != null)
		{
			ExecuteEvents.Execute(hover, ev, ExecuteEvents.pointerExitHandler);
		}
		hover = null;
		held = false;
		mustRelease = true;
	}

	private static bool Prefix(SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState state)
	{
		try
		{
			Tick(state);
		}
		catch (Exception data)
		{
			if (!warned)
			{
				warned = true;
				Comfort.Logger.LogWarning(data);
			}
			try
			{
				Cancel();
			}
			catch
			{
				ev = null;
				held = false;
				mustRelease = true;
			}
		}
		return false;
	}

	private static void Tick(SecretFlasherManakaVR.InputMapping.Quest3VirtualInputState state)
	{
		EventSystem current = EventSystem.current;
		if (!state.IsCursorMode || current == null || !Router.Fresh)
		{
			if (held || hover != null)
			{
				Cancel();
			}
			return;
		}
		if (current != system || ev == null)
		{
			Cancel();
			system = current;
			ev = new PointerEventData(current)
			{
				pointerId = -31,
				button = PointerEventData.InputButton.Left
			};
			hits = new List<RaycastResult>();
			emptyHit = new RaycastResult();
		}
		bool flag = Router.PointerHeld;
		if (!state.Snapshot.IsFresh || !(Comfort.LeftHand.Value ? state.Snapshot.Left : state.Snapshot.Right).HasPose)
		{
			Cancel();
			return;
		}
		if (mustRelease)
		{
			if (!flag)
			{
				mustRelease = false;
			}
			flag = false;
		}
		GameObject gameObject = null;
		RaycastResult raycastResult = emptyHit;
		if (state.HasVirtualMousePosition)
		{
			Vector2 vector = new Vector2(state.VirtualMousePosition.x, state.VirtualMousePosition.y);
			ev.delta = vector - ev.position;
			ev.position = vector;
			hits.Clear();
			current.RaycastAll(ev, hits);
			for (int i = 0; i < hits.Count; i++)
			{
				RaycastResult raycastResult2 = hits[i];
				GameObject gameObject2 = raycastResult2.gameObject;
				if (!(gameObject2 == null) && gameObject2.activeInHierarchy)
				{
					GameObject menuPanelObject = state.UiContext.MenuPanelObject;
					if (!(menuPanelObject != null) || !(gameObject2 != menuPanelObject) || gameObject2.transform.IsChildOf(menuPanelObject.transform))
					{
						gameObject = gameObject2;
						raycastResult = raycastResult2;
						break;
					}
				}
			}
		}
		ev.pointerCurrentRaycast = raycastResult;
		GameObject gameObject3 = ((gameObject == null) ? null : ExecuteEvents.GetEventHandler<IPointerEnterHandler>(gameObject));
		if (gameObject3 != hover)
		{
			if (hover != null)
			{
				ExecuteEvents.Execute(hover, ev, ExecuteEvents.pointerExitHandler);
			}
			hover = gameObject3;
			ev.pointerEnter = gameObject3;
			if (gameObject3 != null)
			{
				ExecuteEvents.Execute(gameObject3, ev, ExecuteEvents.pointerEnterHandler);
			}
		}
		if (gameObject != null && state.MouseScrollDelta.y != 0f)
		{
			ev.scrollDelta = state.MouseScrollDelta;
			ExecuteEvents.ExecuteHierarchy(gameObject, ev, ExecuteEvents.scrollHandler);
		}
		if (flag && !held && gameObject != null)
		{
			origin = ev.position;
			ev.pressPosition = origin;
			ev.pointerPressRaycast = raycastResult;
			ev.clickCount = 1;
			ev.clickTime = Time.unscaledTime;
			ev.eligibleForClick = true;
			click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(gameObject);
			press = ExecuteEvents.ExecuteHierarchy(gameObject, ev, ExecuteEvents.pointerDownHandler);
			if (press == null)
			{
				press = click;
			}
			ev.pointerPress = press;
			ev.rawPointerPress = gameObject;
			drag = ExecuteEvents.GetEventHandler<IDragHandler>(gameObject);
			ev.pointerDrag = drag;
			if (drag != null)
			{
				ExecuteEvents.Execute(drag, ev, ExecuteEvents.initializePotentialDrag);
			}
		}
		if (flag && held && drag != null && state.HasVirtualMousePosition)
		{
			float num = Mathf.Clamp((float)Screen.height * 0.035f, 22f, 72f);
			if (!dragged && (ev.position - origin).sqrMagnitude >= num * num)
			{
				dragged = true;
				ev.dragging = true;
				ev.eligibleForClick = false;
				ExecuteEvents.Execute(drag, ev, ExecuteEvents.beginDragHandler);
			}
			if (dragged)
			{
				ExecuteEvents.Execute(drag, ev, ExecuteEvents.dragHandler);
			}
		}
		if (!flag && held)
		{
			Release(allowClick: true, gameObject);
		}
		held = flag;
	}
}
