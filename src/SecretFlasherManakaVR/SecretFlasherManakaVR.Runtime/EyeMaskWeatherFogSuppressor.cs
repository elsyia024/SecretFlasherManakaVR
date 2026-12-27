using System;
using System.Collections.Generic;
using ExposureUnnoticed2.Object3D.ScenePlops.ConbiniBoxFog;
using ExposureUnnoticed2.Object3D.ScenePlops.WallFog;
using ExposureUnnoticed2.Scripts.InGame;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class EyeMaskWeatherFogSuppressor
{
	private sealed class SceneFogPathSet
	{
		public readonly string SceneName;

		public readonly string[] WallFogPaths;

		public readonly string[] BoxFogPaths;

		public SceneFogPathSet(string sceneName, string[] wallFogPaths, string[] boxFogPaths)
		{
			SceneName = sceneName;
			WallFogPaths = wallFogPaths;
			BoxFogPaths = boxFogPaths;
		}
	}

	private const float ActiveVisibilityThreshold = 0.05f;

	private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");

	private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");

	private static readonly string[] EmptyPaths = new string[0];

	private static readonly SceneFogPathSet[] SceneFogPaths = new SceneFogPathSet[5]
	{
		new SceneFogPathSet("Mall", EmptyPaths, new string[17]
		{
			"Level/Environment/BoxFogs/Floor1/BoxFog", "Level/Environment/BoxFogs/Floor1/BoxFog (1)", "Level/Environment/BoxFogs/Floor1/BoxFog (2)", "Level/Environment/BoxFogs/Floor2/BoxFog (12)", "Level/Environment/BoxFogs/Soto/BoxFog (11)", "Level/Environment/BoxFogs/Soto/BoxFog (12)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntrancePlops/BoxFog (9)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntrancePlops/BoxFog (10)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (12)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (13)",
			"Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (21)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (22)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (23)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (24)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (25)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (26)", "Level/Environment/ObjectCullerGeometory/ObjectCullerTarget/EntranceRoute/BoxFog (27)"
		}),
		new SceneFogPathSet("Konbini", EmptyPaths, new string[1] { "Level/ConbiniBoxFog" }),
		new SceneFogPathSet("Night_Demo 1", new string[2] { "Level/Environment/WallFog", "Level/Environment/WallFog (1)" }, new string[1] { "Level/Environment/Convini/ConbiniBoxFog" }),
		new SceneFogPathSet("StationFront", new string[2] { "Level/Environment/WallFog", "Level/Environment/WallFog (1)" }, EmptyPaths),
		new SceneFogPathSet("MyPark", new string[4] { "Level/Environment/WallFOg/WallFog", "Level/Environment/WallFOg/WallFog (1)", "Level/Environment/WallFOg/WallFog (2)", "Level/Environment/WallFOg/WallFog (3)" }, EmptyPaths)
	};

	private readonly HashSet<int> suppressedMaterialPropertyIds = new HashSet<int>();

	private readonly HashSet<int> suppressedRendererIds = new HashSet<int>();

	private readonly System.Collections.Generic.List<Action> restoreActions = new System.Collections.Generic.List<Action>();

	private readonly System.Collections.Generic.List<WallFogController> wallFogControllers = new System.Collections.Generic.List<WallFogController>();

	private readonly System.Collections.Generic.List<BoxFogController> boxFogControllers = new System.Collections.Generic.List<BoxFogController>();

	private bool suppressing;

	private int cachedSceneHandle = -1;

	public void Tick()
	{
		RefreshSceneCacheIfNeeded();
		if (!IsEyeMaskVisibilityActive())
		{
			Restore();
			return;
		}
		suppressing = true;
		SuppressWallFogs();
		SuppressBoxFogs();
	}

	public void Shutdown()
	{
		Restore();
		wallFogControllers.Clear();
		boxFogControllers.Clear();
		cachedSceneHandle = -1;
	}

	private static bool IsEyeMaskVisibilityActive()
	{
		VisibilityFogController instance = VisibilityFogController.Instance;
		if (instance == null)
		{
			return false;
		}
		if (instance.IsBadVisibility)
		{
			return true;
		}
		if (instance.visibilityLevel != null)
		{
			return instance.visibilityLevel.Current > 0.05f;
		}
		return false;
	}

	private void RefreshSceneCacheIfNeeded()
	{
		Scene activeScene = SceneManager.GetActiveScene();
		if (activeScene.handle == cachedSceneHandle)
		{
			return;
		}
		Restore();
		wallFogControllers.Clear();
		boxFogControllers.Clear();
		cachedSceneHandle = activeScene.handle;
		SceneFogPathSet sceneFogPathSet = FindPathSet(activeScene.name);
		if (sceneFogPathSet == null)
		{
			return;
		}
		for (int i = 0; i < sceneFogPathSet.WallFogPaths.Length; i++)
		{
			WallFogController wallFogController = FindComponentAtPath<WallFogController>(activeScene, sceneFogPathSet.WallFogPaths[i]);
			if (wallFogController != null)
			{
				wallFogControllers.Add(wallFogController);
			}
		}
		for (int j = 0; j < sceneFogPathSet.BoxFogPaths.Length; j++)
		{
			BoxFogController boxFogController = FindComponentAtPath<BoxFogController>(activeScene, sceneFogPathSet.BoxFogPaths[j]);
			if (boxFogController != null)
			{
				boxFogControllers.Add(boxFogController);
			}
		}
	}

	private static SceneFogPathSet FindPathSet(string sceneName)
	{
		for (int i = 0; i < SceneFogPaths.Length; i++)
		{
			if (SceneFogPaths[i].SceneName == sceneName)
			{
				return SceneFogPaths[i];
			}
		}
		return null;
	}

	private static T FindComponentAtPath<T>(Scene scene, string path) where T : Component
	{
		Transform transform = FindTransformAtPath(scene, path);
		if (!(transform == null))
		{
			return transform.GetComponent<T>();
		}
		return null;
	}

	private static Transform FindTransformAtPath(Scene scene, string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return null;
		}
		int num = path.IndexOf('/');
		string text = ((num < 0) ? path : path.Substring(0, num));
		string text2 = ((num < 0) ? string.Empty : path.Substring(num + 1));
		GameObject[] array = scene.GetRootGameObjects();
		foreach (GameObject gameObject in array)
		{
			if (!(gameObject == null) && !(gameObject.name != text))
			{
				if (text2.Length == 0)
				{
					return gameObject.transform;
				}
				Transform transform = gameObject.transform.Find(text2);
				if (transform != null)
				{
					return transform;
				}
			}
		}
		return null;
	}

	private void Restore()
	{
		if (suppressing || restoreActions.Count != 0)
		{
			for (int num = restoreActions.Count - 1; num >= 0; num--)
			{
				restoreActions[num]();
			}
			restoreActions.Clear();
			suppressedMaterialPropertyIds.Clear();
			suppressedRendererIds.Clear();
			suppressing = false;
		}
	}

	private void SuppressWallFogs()
	{
		for (int i = 0; i < wallFogControllers.Count; i++)
		{
			WallFogController wallFogController = wallFogControllers[i];
			if (!(wallFogController == null))
			{
				SuppressMaterials(wallFogController.childMaterialList, WallFogController.Color1);
				SuppressRenderers(wallFogController.GetComponentsInChildren<Renderer>(includeInactive: true));
			}
		}
	}

	private void SuppressBoxFogs()
	{
		for (int i = 0; i < boxFogControllers.Count; i++)
		{
			BoxFogController boxFogController = boxFogControllers[i];
			if (!(boxFogController == null))
			{
				SuppressMaterial(boxFogController.material, ColorPropertyId);
				SuppressMaterial(boxFogController.material, BaseColorPropertyId);
				SuppressRenderers(boxFogController.GetComponentsInChildren<Renderer>(includeInactive: true));
			}
		}
	}

	private void SuppressMaterials(Il2CppSystem.Collections.Generic.List<Material> materials, int propertyId)
	{
		if (materials != null)
		{
			for (int i = 0; i < materials.Count; i++)
			{
				SuppressMaterial(materials[i], propertyId);
			}
		}
	}

	private void SuppressMaterial(Material material, int propertyId)
	{
		Material material2 = material;
		if (material2 == null || propertyId == 0 || !material2.HasProperty(propertyId))
		{
			return;
		}
		int item = material2.GetInstanceID() ^ propertyId;
		if (suppressedMaterialPropertyIds.Add(item))
		{
			Color original = material2.GetColor(propertyId);
			restoreActions.Add(delegate
			{
				if (material2 != null)
				{
					material2.SetColor(propertyId, original);
				}
			});
		}
		Color color = material2.GetColor(propertyId);
		color.a = 0f;
		material2.SetColor(propertyId, color);
	}

	private void SuppressRenderers(Renderer[] renderers)
	{
		if (renderers == null)
		{
			return;
		}
		foreach (Renderer renderer in renderers)
		{
			if (renderer == null)
			{
				continue;
			}
			int instanceID = renderer.GetInstanceID();
			if (suppressedRendererIds.Add(instanceID))
			{
				bool originalEnabled = renderer.enabled;
				restoreActions.Add(delegate
				{
					if (renderer != null)
					{
						renderer.enabled = originalEnabled;
					}
				});
			}
			renderer.enabled = false;
		}
	}
}
