using System;
using SecretFlasherManakaVR.Runtime;
using UnityEngine;

namespace SecretFlasherManakaVR.InputMapping;

internal sealed class Quest3CursorRayRenderer
{
	private GameObject? rayObject;

	private LineRenderer? line;

	private bool creationFailed;

	public void Tick(Quest3VirtualInputState state)
	{
		if (!Quest3CursorRay.TryCreate(state, out var ray))
		{
			SetVisible(visible: false);
			return;
		}
		EnsureCreated();
		if (!(line == null))
		{
			line.SetPosition(0, ray.Origin);
			Vector2 screenPoint;
			Vector3 hitPoint;
			Vector3 position = (VrUiBridge.TryRaycastCapturedScreen(ray.Origin, ray.Direction, out screenPoint, out hitPoint) ? hitPoint : ray.End);
			line.SetPosition(1, position);
			SetVisible(visible: true);
		}
	}

	public void Shutdown()
	{
		if (rayObject != null)
		{
			UnityEngine.Object.Destroy(rayObject);
			rayObject = null;
			line = null;
		}
	}

	private void EnsureCreated()
	{
		if (line != null || creationFailed)
		{
			return;
		}
		try
		{
			rayObject = new GameObject("SecretFlasherManakaVR.Quest3CursorRay");
			UnityEngine.Object.DontDestroyOnLoad(rayObject);
			rayObject.hideFlags = HideFlags.DontSave;
			rayObject.layer = 30;
			line = rayObject.AddComponent<LineRenderer>();
			line.positionCount = 2;
			line.useWorldSpace = true;
			line.startWidth = 0.01f;
			line.endWidth = 0.0025f;
			line.material = CreateRayMaterial();
			line.startColor = new Color(0.2f, 0.85f, 1f, 0.95f);
			line.endColor = new Color(0.2f, 0.85f, 1f, 0.15f);
			line.sortingOrder = 1000;
			SetVisible(visible: false);
		}
		catch (Exception)
		{
			creationFailed = true;
		}
	}

	private void SetVisible(bool visible)
	{
		if (line != null && line.enabled != visible)
		{
			line.enabled = visible;
		}
	}

	private static Material CreateRayMaterial()
	{
		Shader shader = Shader.Find("Hidden/Internal-Colored");
		if (shader == null)
		{
			shader = Shader.Find("Sprites/Default");
		}
		if (shader == null)
		{
			shader = Shader.Find("Unlit/Color");
		}
		Material material = new Material(shader);
		material.name = "SecretFlasherManakaVR Cursor Ray Material";
		material.renderQueue = 5000;
		if (material.HasProperty("_ZTest"))
		{
			material.SetInt("_ZTest", 8);
		}
		if (material.HasProperty("_ZWrite"))
		{
			material.SetInt("_ZWrite", 0);
		}
		if (material.HasProperty("_SrcBlend"))
		{
			material.SetInt("_SrcBlend", 5);
		}
		if (material.HasProperty("_DstBlend"))
		{
			material.SetInt("_DstBlend", 10);
		}
		return material;
	}
}
