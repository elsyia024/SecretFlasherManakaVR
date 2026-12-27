using System;
using System.Collections.Generic;
using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class PlayerSkinningPreRenderRefresher
{
	private const int CacheRefreshFrameInterval = 120;

	private const int MissingPlayerRetryFrameInterval = 30;

	private readonly List<SkinnedMeshRenderer> playerSkinnedRenderers = new List<SkinnedMeshRenderer>();

	private Animator? playerAnimator;

	private Transform? playerRoot;

	private int nextCacheRefreshFrame;

	private int lastRefreshFrame = -1;

	public void RefreshBeforeManualRender()
	{
		int frameCount = Time.frameCount;
		if (lastRefreshFrame != frameCount)
		{
			lastRefreshFrame = frameCount;
			EnsureCached(frameCount);
			EnableForceMatrixRecalculation();
			if (playerAnimator != null && playerAnimator.isActiveAndEnabled)
			{
				playerAnimator.Update(0f);
			}
		}
	}

	public void Reset()
	{
		playerSkinnedRenderers.Clear();
		playerAnimator = null;
		playerRoot = null;
		nextCacheRefreshFrame = 0;
		lastRefreshFrame = -1;
	}

	private void EnsureCached(int frame)
	{
		Transform cachedPlayerRoot = PlayerHeadPoseController.CachedPlayerRoot;
		if (frame >= nextCacheRefreshFrame || !(playerRoot == cachedPlayerRoot) || !(playerAnimator != null) || playerSkinnedRenderers.Count <= 0)
		{
			playerRoot = cachedPlayerRoot;
			if (playerRoot == null)
			{
				playerSkinnedRenderers.Clear();
				playerAnimator = null;
				nextCacheRefreshFrame = frame + 30;
			}
			else
			{
				nextCacheRefreshFrame = frame + 120;
				playerAnimator = FindPlayerAnimator(playerRoot);
				CachePlayerSkinnedRenderers(playerRoot);
			}
		}
	}

	private void EnableForceMatrixRecalculation()
	{
		for (int num = playerSkinnedRenderers.Count - 1; num >= 0; num--)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = playerSkinnedRenderers[num];
			if (skinnedMeshRenderer == null)
			{
				playerSkinnedRenderers.RemoveAt(num);
			}
			else
			{
				try
				{
					if (!skinnedMeshRenderer.forceMatrixRecalculationPerRender)
					{
						skinnedMeshRenderer.forceMatrixRecalculationPerRender = true;
					}
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private void CachePlayerSkinnedRenderers(Transform root)
	{
		playerSkinnedRenderers.Clear();
		SkinnedMeshRenderer[] array = root.GetComponentsInChildren<SkinnedMeshRenderer>();
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in array)
		{
			if (!(skinnedMeshRenderer == null))
			{
				playerSkinnedRenderers.Add(skinnedMeshRenderer);
			}
		}
	}

	private Animator? FindPlayerAnimator(Transform root)
	{
		Animator[] array = root.GetComponentsInChildren<Animator>();
		Animator animator = null;
		foreach (Animator animator2 in array)
		{
			if (!(animator2 == null))
			{
				if (animator == null)
				{
					animator = animator2;
				}
				if (animator2.isActiveAndEnabled)
				{
					return animator2;
				}
			}
		}
		return animator;
	}
}
