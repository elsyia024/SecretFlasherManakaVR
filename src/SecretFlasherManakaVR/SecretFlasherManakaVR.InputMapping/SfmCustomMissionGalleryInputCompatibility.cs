using System;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SecretFlasherManakaVR.InputMapping;

internal static class SfmCustomMissionGalleryInputCompatibility
{
	private static bool locked;

	private static Vector3 lockedMousePosition;

	private static bool loggedFailure;

	public static Vector3 StabilizeVirtualMousePosition(Quest3VirtualInputState state, Vector3 candidate)
	{
		try
		{
			if (state == null || !state.IsCursorMode)
			{
				ClearLock();
				return candidate;
			}
			if (state.IsMouseButtonDownFrame(0))
			{
				if (IsGalleryImageOuterAt(candidate))
				{
					locked = true;
					lockedMousePosition = candidate;
					return lockedMousePosition;
				}
				ClearLock();
				return candidate;
			}
			if (TryUseLockedPosition(state, out var mousePosition))
			{
				return mousePosition;
			}
			return candidate;
		}
		catch (Exception ex)
		{
			ClearLock();
			if (!loggedFailure)
			{
				loggedFailure = true;
				Plugin.Logger.LogWarning("[SFMVR Gallery] gallery click compatibility failed: " + ex.GetType().Name);
			}
			return candidate;
		}
	}

	public static bool TryUseLockedPosition(Quest3VirtualInputState state, out Vector3 mousePosition)
	{
		mousePosition = Vector3.zero;
		if (!locked)
		{
			return false;
		}
		if (state != null && (state.IsMouseButtonDown(0) || state.IsMouseButtonUpFrame(0)))
		{
			mousePosition = lockedMousePosition;
			if (state.IsMouseButtonUpFrame(0))
			{
				ClearLock();
			}
			return true;
		}
		ClearLock();
		return false;
	}

	private static bool IsGalleryImageOuterAt(Vector3 mousePosition)
	{
		EventSystem current = EventSystem.current;
		if (current == null)
		{
			return false;
		}
		PointerEventData pointerEventData = new PointerEventData(current);
		pointerEventData.position = new Vector2(mousePosition.x, mousePosition.y);
		List<RaycastResult> list = new List<RaycastResult>();
		current.RaycastAll(pointerEventData, list);
		for (int i = 0; i < list.Count; i++)
		{
			if (IsGalleryImageOuter(list[i].gameObject))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsGalleryImageOuter(GameObject gameObject)
	{
		if (gameObject == null || !gameObject.activeInHierarchy || !string.Equals(gameObject.name ?? string.Empty, "ImageOuter", StringComparison.Ordinal))
		{
			return false;
		}
		Transform transform = gameObject.transform;
		if (transform == null || transform.parent == null || !string.Equals(transform.parent.gameObject.name ?? string.Empty, "Pictures", StringComparison.Ordinal))
		{
			return false;
		}
		Transform parent = transform.parent;
		while (parent != null)
		{
			GameObject gameObject2 = parent.gameObject;
			if (gameObject2 != null && string.Equals(gameObject2.name ?? string.Empty, "GalleryApp", StringComparison.Ordinal))
			{
				return true;
			}
			parent = parent.parent;
		}
		return false;
	}

	private static void ClearLock()
	{
		locked = false;
		lockedMousePosition = Vector3.zero;
	}
}
