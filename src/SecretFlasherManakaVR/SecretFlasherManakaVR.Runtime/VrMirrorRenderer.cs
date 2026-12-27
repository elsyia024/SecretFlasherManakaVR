using System;
using System.Collections.Generic;
using AkilliMum.Standard.Mirror;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class VrMirrorRenderer
{
	private sealed class MirrorEntry
	{
		public MirrorManager Manager { get; }

		public Renderer FirstRenderer { get; }

		public int LastLeftRenderFrame { get; private set; }

		public int LastRightRenderFrame { get; private set; }

		public int ConsecutiveRenderFailures { get; private set; }

		public bool RenderDisabled { get; private set; }

		public bool IsValid
		{
			get
			{
				if (Manager != null && Manager.gameObject != null)
				{
					return Manager.gameObject.activeInHierarchy;
				}
				return false;
			}
		}

		public MirrorEntry(MirrorManager manager, Renderer firstRenderer)
		{
			Manager = manager;
			FirstRenderer = firstRenderer;
			LastLeftRenderFrame = -1;
			LastRightRenderFrame = -1;
		}

		public int GetLastRenderFrame(RuntimeEye eye)
		{
			if (eye != 0)
			{
				return LastRightRenderFrame;
			}
			return LastLeftRenderFrame;
		}

		public void SetLastRenderFrame(RuntimeEye eye, int frame)
		{
			if (eye == RuntimeEye.Left)
			{
				LastLeftRenderFrame = frame;
			}
			else
			{
				LastRightRenderFrame = frame;
			}
		}

		public void MarkRenderSuccess()
		{
			ConsecutiveRenderFailures = 0;
		}

		public bool MarkRenderFailure(int maxConsecutiveFailures)
		{
			if (RenderDisabled)
			{
				return false;
			}
			ConsecutiveRenderFailures++;
			if (ConsecutiveRenderFailures < maxConsecutiveFailures)
			{
				return false;
			}
			RenderDisabled = true;
			return true;
		}
	}

	private readonly IVrRuntimeLogger logger;

	private readonly List<MirrorEntry> entries = new List<MirrorEntry>();

	private readonly HashSet<int> skippedReflectiveObjectWarnings = new HashSet<int>();

	private const int MaxConsecutiveRenderFailures = 3;

	private int nextEntryIndex;

	private bool needsSceneMirrorScan = true;

	public VrMirrorRenderer(IVrRuntimeLogger logger)
	{
		this.logger = logger ?? NullVrRuntimeLogger.Instance;
	}

	public void Tick(VrRuntimeSettings settings, Camera eyeCamera, Vector3 headPosition, RuntimeEye eye)
	{
		if (settings == null || !settings.EnableVrMirrorRenderer || eyeCamera == null)
		{
			return;
		}
		if (needsSceneMirrorScan)
		{
			ScanMirrors();
			needsSceneMirrorScan = false;
		}
		RemoveInvalidEntries();
		if (entries.Count == 0)
		{
			return;
		}
		int num = 0;
		int num2 = Mathf.Clamp(settings.VrMirrorMaxUpdatesPerFrame, 1, 4);
		int num3 = 0;
		while (num3 < entries.Count && num < num2)
		{
			if (nextEntryIndex >= entries.Count)
			{
				nextEntryIndex = 0;
			}
			MirrorEntry entry = entries[nextEntryIndex++];
			num3++;
			if (ShouldUpdate(entry, settings, headPosition, eye))
			{
				RenderMirror(entry, eyeCamera, eye);
				num++;
			}
		}
	}

	public void OnSceneChanged()
	{
		entries.Clear();
		skippedReflectiveObjectWarnings.Clear();
		nextEntryIndex = 0;
		needsSceneMirrorScan = true;
	}

	public void Shutdown()
	{
		OnSceneChanged();
	}

	private void ScanMirrors()
	{
		MirrorManager[] array = UnityEngine.Object.FindObjectsOfType<MirrorManager>();
		foreach (MirrorManager mirrorManager in array)
		{
			if (IsUsableMirrorManager(mirrorManager) && FindEntry(mirrorManager) == null)
			{
				MirrorEntry mirrorEntry = CreateEntry(mirrorManager);
				if (mirrorEntry != null)
				{
					entries.Add(mirrorEntry);
					logger.Info("VR mirror renderer attached to original MirrorManager " + ReflectionBlocker.GetPath(mirrorManager.gameObject) + ". The original render path will run from VRMod's controlled mirror pass.");
				}
			}
		}
	}

	private MirrorEntry CreateEntry(MirrorManager manager)
	{
		List<Renderer> list = CollectReflectiveRenderers(manager);
		if (list.Count == 0)
		{
			LogSkippedEmptyReflectiveObjects(manager);
			return null;
		}
		return new MirrorEntry(manager, list[0]);
	}

	private List<Renderer> CollectReflectiveRenderers(MirrorManager manager)
	{
		List<Renderer> list = new List<Renderer>();
		try
		{
			Il2CppReferenceArray<GameObject> reflectiveObjects = manager.ReflectiveObjects;
			if (reflectiveObjects != null)
			{
				for (int i = 0; i < reflectiveObjects.Length; i++)
				{
					AddRenderers(reflectiveObjects[i], list);
				}
			}
		}
		catch (Exception ex)
		{
			logger.Warning("Failed to read MirrorManager.ReflectiveObjects: " + ex.Message);
		}
		return list;
	}

	private static void AddRenderers(GameObject rootObject, List<Renderer> renderers)
	{
		if (rootObject == null)
		{
			return;
		}
		Renderer[] array = rootObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in array)
		{
			if (renderer != null && !renderers.Contains(renderer))
			{
				renderers.Add(renderer);
			}
		}
	}

	private void RenderMirror(MirrorEntry entry, Camera eyeCamera, RuntimeEye eye)
	{
		VrRuntimeState.BeginVrMirrorRender(null);
		try
		{
			entry.Manager.RenderReflective(eyeCamera);
			entry.MarkRenderSuccess();
			entry.SetLastRenderFrame(eye, Time.frameCount);
		}
		catch (Exception ex)
		{
			if (entry.MarkRenderFailure(3))
			{
				logger.Warning("Disabling VR mirror renderer for " + ReflectionBlocker.GetPath(entry.Manager.gameObject) + " after " + entry.ConsecutiveRenderFailures + " consecutive original RenderReflective failures: " + CompactException(ex));
			}
		}
		finally
		{
			VrRuntimeState.EndVrMirrorRender();
		}
	}

	private void LogSkippedEmptyReflectiveObjects(MirrorManager manager)
	{
		int instanceID = manager.GetInstanceID();
		if (skippedReflectiveObjectWarnings.Add(instanceID))
		{
			logger.Info("Skipping VR mirror renderer for " + ReflectionBlocker.GetPath(manager.gameObject) + " because MirrorManager.ReflectiveObjects is empty or has no renderers.");
		}
	}

	private bool ShouldUpdate(MirrorEntry entry, VrRuntimeSettings settings, Vector3 headPosition, RuntimeEye eye)
	{
		if (!entry.IsValid || entry.RenderDisabled)
		{
			return false;
		}
		if (settings.VrMirrorMaxDistance > 0f && entry.FirstRenderer != null && Vector3.Distance(headPosition, entry.FirstRenderer.bounds.center) > settings.VrMirrorMaxDistance)
		{
			return false;
		}
		int num = Mathf.Max(1, settings.VrMirrorUpdateIntervalFrames);
		int lastRenderFrame = entry.GetLastRenderFrame(eye);
		if (lastRenderFrame >= 0)
		{
			return Time.frameCount - lastRenderFrame >= num;
		}
		return true;
	}

	private void RemoveInvalidEntries()
	{
		for (int num = entries.Count - 1; num >= 0; num--)
		{
			if (!entries[num].IsValid)
			{
				entries.RemoveAt(num);
			}
		}
	}

	private MirrorEntry FindEntry(MirrorManager manager)
	{
		for (int i = 0; i < entries.Count; i++)
		{
			if (entries[i].Manager == manager)
			{
				return entries[i];
			}
		}
		return null;
	}

	private static string CompactException(Exception ex)
	{
		if (ex == null)
		{
			return "unknown exception";
		}
		string text = ex.Message ?? string.Empty;
		int num = text.IndexOfAny(new char[2] { '\r', '\n' });
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		if (text.Length == 0)
		{
			return ex.GetType().Name;
		}
		return ex.GetType().Name + ": " + text;
	}

	private static bool IsUsableMirrorManager(MirrorManager manager)
	{
		try
		{
			return manager != null && manager.gameObject != null && manager.gameObject.activeInHierarchy;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
