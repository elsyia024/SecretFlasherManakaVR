using System;
using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class EyeMaskFinalComposite
{
	private Material overlayMaterial;

	public void Apply(RenderTexture leftEye, RenderTexture rightEye, Texture eyeMaskTexture)
	{
		if (!(eyeMaskTexture == null))
		{
			EnsureMaterial();
			if (!(overlayMaterial == null))
			{
				overlayMaterial.mainTexture = eyeMaskTexture;
				Draw(leftEye);
				Draw(rightEye);
			}
		}
	}

	public void Shutdown()
	{
		if (overlayMaterial != null)
		{
			UnityEngine.Object.Destroy(overlayMaterial);
			overlayMaterial = null;
		}
	}

	private void EnsureMaterial()
	{
		if (!(overlayMaterial != null))
		{
			Shader shader = Shader.Find("Unlit/Transparent");
			if (shader == null)
			{
				shader = Shader.Find("Sprites/Default");
			}
			if (shader == null)
			{
				throw new InvalidOperationException("No compatible shader found for VR eye mask final composite.");
			}
			overlayMaterial = new Material(shader);
			overlayMaterial.name = "SecretFlasherManakaVR Eye Mask Final Composite";
			overlayMaterial.renderQueue = 5000;
			overlayMaterial.SetInt("_Cull", 0);
		}
	}

	private void Draw(RenderTexture target)
	{
		if (target == null || !target.IsCreated())
		{
			return;
		}
		RenderTexture active = RenderTexture.active;
		try
		{
			RenderTexture.active = target;
			GL.PushMatrix();
			GL.LoadOrtho();
			overlayMaterial.SetPass(0);
			GL.Begin(7);
			GL.TexCoord2(0f, 0f);
			GL.Vertex3(0f, 0f, 0f);
			GL.TexCoord2(1f, 0f);
			GL.Vertex3(1f, 0f, 0f);
			GL.TexCoord2(1f, 1f);
			GL.Vertex3(1f, 1f, 0f);
			GL.TexCoord2(0f, 1f);
			GL.Vertex3(0f, 1f, 0f);
			GL.End();
			GL.PopMatrix();
		}
		finally
		{
			RenderTexture.active = active;
		}
	}
}
