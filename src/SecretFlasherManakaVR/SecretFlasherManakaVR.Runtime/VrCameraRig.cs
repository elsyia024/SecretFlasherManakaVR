using System;
using SecretFlasherManakaVR.OpenVR;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class VrCameraRig
{
	private const string RigName = "SecretFlasherManakaVR Camera Rig";

	private GameObject root;

	private Camera leftEye;

	private Camera rightEye;

	private Camera leftUiOverlay;

	private Camera rightUiOverlay;

	private RenderTexture leftTexture;

	private RenderTexture rightTexture;

	private D3D11SharedTexture leftSharedTexture;

	private D3D11SharedTexture rightSharedTexture;

	private int textureWidth;

	private int textureHeight;

	private int antiAliasing;

	private bool leftSharedTextureFailed;

	private bool rightSharedTextureFailed;

	public Camera LeftEyeCamera => leftEye;

	public Camera RightEyeCamera => rightEye;

	public RenderTexture LeftTexture => leftTexture;

	public RenderTexture RightTexture => rightTexture;

	public IntPtr LeftSubmitTexturePtr => GetSubmitPointer(leftTexture, leftSharedTexture);

	public IntPtr RightSubmitTexturePtr => GetSubmitPointer(rightTexture, rightSharedTexture);

	public OpenVRTextureSubmitType LeftSubmitTextureType => GetSubmitType(leftSharedTexture);

	public OpenVRTextureSubmitType RightSubmitTextureType => GetSubmitType(rightSharedTexture);

	public Vector3 HeadPosition
	{
		get
		{
			if (leftEye != null && rightEye != null)
			{
				return (leftEye.transform.position + rightEye.transform.position) * 0.5f;
			}
			if (!(leftEye == null))
			{
				return leftEye.transform.position;
			}
			return Vector3.zero;
		}
	}

	public Quaternion HeadRotation
	{
		get
		{
			if (!(leftEye == null))
			{
				return leftEye.transform.rotation;
			}
			return Quaternion.identity;
		}
	}

	public VrCameraRig(IVrRuntimeLogger logger)
	{
	}

	public bool IsOurCamera(Camera camera)
	{
		if (camera != null)
		{
			if (!(camera == leftEye) && !(camera == rightEye) && !(camera == leftUiOverlay))
			{
				return camera == rightUiOverlay;
			}
			return true;
		}
		return false;
	}

	public void EnsureCreated()
	{
		if (!(root != null))
		{
			root = new GameObject("SecretFlasherManakaVR Camera Rig");
			UnityEngine.Object.DontDestroyOnLoad(root);
			root.hideFlags = HideFlags.HideAndDontSave;
			leftEye = CreateEyeCamera("Left Eye");
			rightEye = CreateEyeCamera("Right Eye");
			leftUiOverlay = CreateEyeCamera("Left UI Overlay");
			rightUiOverlay = CreateEyeCamera("Right UI Overlay");
		}
	}

	public void EnsureRenderTextures(int width, int height, int aa)
	{
		EnsureCreated();
		width = Mathf.Clamp(width, 256, 8192);
		height = Mathf.Clamp(height, 256, 8192);
		aa = Mathf.Clamp(aa, 1, 8);
		if (!(leftTexture != null) || !(rightTexture != null) || textureWidth != width || textureHeight != height || antiAliasing != aa)
		{
			ReleaseRenderTextures();
			textureWidth = width;
			textureHeight = height;
			antiAliasing = aa;
			leftTexture = CreateRenderTexture("SecretFlasherManakaVR Left Eye", width, height, aa);
			rightTexture = CreateRenderTexture("SecretFlasherManakaVR Right Eye", width, height, aa);
			leftEye.targetTexture = leftTexture;
			rightEye.targetTexture = rightTexture;
			if (leftUiOverlay != null)
			{
				leftUiOverlay.targetTexture = leftTexture;
			}
			if (rightUiOverlay != null)
			{
				rightUiOverlay.targetTexture = rightTexture;
			}
		}
	}

	public void CopyFromSource(Camera source)
	{
		if (!(source == null))
		{
			CopyCamera(source, leftEye);
			CopyCamera(source, rightEye);
		}
	}

	public void ApplyPose(Vector3 headPosition, Quaternion headRotation, float ipdMeters, float ipdScale, float worldScale)
	{
		Vector3 vector = Vector3.right * (ipdMeters * 0.5f * ipdScale * worldScale);
		leftEye.transform.SetPositionAndRotation(headPosition + headRotation * -vector, headRotation);
		rightEye.transform.SetPositionAndRotation(headPosition + headRotation * vector, headRotation);
	}

	public void ApplyProjection(RuntimeEye eye, Matrix4x4 projection)
	{
		if (eye == RuntimeEye.Left)
		{
			leftEye.projectionMatrix = projection;
		}
		else
		{
			rightEye.projectionMatrix = projection;
		}
	}

	public void ApplyCullingFromSourceProjection(Camera source)
	{
		if (!(source == null))
		{
			if (leftEye != null)
			{
				leftEye.cullingMatrix = source.projectionMatrix * leftEye.worldToCameraMatrix;
			}
			if (rightEye != null)
			{
				rightEye.cullingMatrix = source.projectionMatrix * rightEye.worldToCameraMatrix;
			}
		}
	}

	public void ResetCullingMatrices()
	{
		if (leftEye != null)
		{
			leftEye.ResetCullingMatrix();
		}
		if (rightEye != null)
		{
			rightEye.ResetCullingMatrix();
		}
	}

	public void Render(int uiOverlayLayerMask)
	{
		VrRuntimeState.BeginVrEyeRender(leftEye, rightEye, leftUiOverlay, rightUiOverlay);
		try
		{
			PlayerNeckVisibilityController.BeginVrEyeRender();
			RenderLeftEyeOnly(uiOverlayLayerMask);
			RenderRightEyeOnly(uiOverlayLayerMask);
		}
		finally
		{
			PlayerNeckVisibilityController.EndVrEyeRender();
			VrRuntimeState.EndVrEyeRender();
		}
	}

	public void RenderLeftEye(int uiOverlayLayerMask)
	{
		VrRuntimeState.BeginVrEyeRender(leftEye, leftUiOverlay);
		try
		{
			PlayerNeckVisibilityController.BeginVrEyeRender();
			RenderLeftEyeOnly(uiOverlayLayerMask);
		}
		finally
		{
			PlayerNeckVisibilityController.EndVrEyeRender();
			VrRuntimeState.EndVrEyeRender();
		}
	}

	public void RenderRightEye(int uiOverlayLayerMask)
	{
		VrRuntimeState.BeginVrEyeRender(rightEye, rightUiOverlay);
		try
		{
			PlayerNeckVisibilityController.BeginVrEyeRender();
			RenderRightEyeOnly(uiOverlayLayerMask);
		}
		finally
		{
			PlayerNeckVisibilityController.EndVrEyeRender();
			VrRuntimeState.EndVrEyeRender();
		}
	}

	private void RenderLeftEyeOnly(int uiOverlayLayerMask)
	{
		RenderEye(leftEye, leftUiOverlay, leftTexture, uiOverlayLayerMask);
	}

	private void RenderRightEyeOnly(int uiOverlayLayerMask)
	{
		RenderEye(rightEye, rightUiOverlay, rightTexture, uiOverlayLayerMask);
	}

	private void RenderEye(Camera eyeCamera, Camera overlayCamera, RenderTexture targetTexture, int uiOverlayLayerMask)
	{
		if (!(eyeCamera == null) && !(targetTexture == null))
		{
			if (!targetTexture.IsCreated())
			{
				targetTexture.Create();
			}
			eyeCamera.Render();
			RenderUiOverlay(eyeCamera, overlayCamera, targetTexture, uiOverlayLayerMask);
		}
	}

	public void Shutdown()
	{
		ReleaseRenderTextures();
		if (root != null)
		{
			UnityEngine.Object.Destroy(root);
			root = null;
		}
		leftEye = null;
		rightEye = null;
		leftUiOverlay = null;
		rightUiOverlay = null;
	}

	private Camera CreateEyeCamera(string name)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.hideFlags = HideFlags.HideAndDontSave;
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		Camera camera = gameObject.AddComponent<Camera>();
		camera.enabled = false;
		camera.stereoTargetEye = StereoTargetEyeMask.None;
		return camera;
	}

	private RenderTexture CreateRenderTexture(string name, int width, int height, int aa)
	{
		RenderTextureDescriptor desc = new RenderTextureDescriptor(width, height);
		desc.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
		desc.depthBufferBits = 24;
		desc.msaaSamples = aa;
		desc.useMipMap = false;
		desc.autoGenerateMips = false;
		desc.dimension = TextureDimension.Tex2D;
		desc.volumeDepth = 1;
		RenderTexture renderTexture = new RenderTexture(desc);
		renderTexture.name = name;
		renderTexture.Create();
		return renderTexture;
	}

	private void ReleaseRenderTextures()
	{
		if (leftEye != null)
		{
			leftEye.targetTexture = null;
		}
		if (rightEye != null)
		{
			rightEye.targetTexture = null;
		}
		if (leftUiOverlay != null)
		{
			leftUiOverlay.targetTexture = null;
		}
		if (rightUiOverlay != null)
		{
			rightUiOverlay.targetTexture = null;
		}
		ReleaseTexture(leftTexture);
		ReleaseTexture(rightTexture);
		ReleaseSharedTextures();
		leftTexture = null;
		rightTexture = null;
		leftSharedTextureFailed = false;
		rightSharedTextureFailed = false;
	}

	private void ReleaseTexture(RenderTexture texture)
	{
		if (!(texture == null))
		{
			texture.Release();
			UnityEngine.Object.Destroy(texture);
		}
	}

	private void CopyCamera(Camera source, Camera target)
	{
		if (!(target == null))
		{
			target.fieldOfView = source.fieldOfView;
			target.nearClipPlane = source.nearClipPlane;
			target.farClipPlane = source.farClipPlane;
			target.cullingMask = source.cullingMask;
			target.clearFlags = source.clearFlags;
			target.backgroundColor = source.backgroundColor;
			target.orthographic = source.orthographic;
			target.orthographicSize = source.orthographicSize;
			target.depth = source.depth;
			target.allowHDR = source.allowHDR;
			target.allowMSAA = source.allowMSAA;
			target.useOcclusionCulling = source.useOcclusionCulling;
			target.ResetCullingMatrix();
		}
	}

	private void RenderUiOverlay(Camera eyeCamera, Camera overlayCamera, RenderTexture targetTexture, int layerMask)
	{
		if (!(eyeCamera == null) && !(overlayCamera == null) && !(targetTexture == null) && layerMask != 0)
		{
			overlayCamera.transform.SetPositionAndRotation(eyeCamera.transform.position, eyeCamera.transform.rotation);
			overlayCamera.targetTexture = targetTexture;
			overlayCamera.clearFlags = CameraClearFlags.Depth;
			overlayCamera.backgroundColor = Color.clear;
			overlayCamera.cullingMask = layerMask;
			overlayCamera.fieldOfView = eyeCamera.fieldOfView;
			overlayCamera.nearClipPlane = eyeCamera.nearClipPlane;
			overlayCamera.farClipPlane = eyeCamera.farClipPlane;
			overlayCamera.orthographic = eyeCamera.orthographic;
			overlayCamera.orthographicSize = eyeCamera.orthographicSize;
			overlayCamera.allowHDR = eyeCamera.allowHDR;
			overlayCamera.allowMSAA = eyeCamera.allowMSAA;
			overlayCamera.useOcclusionCulling = false;
			overlayCamera.projectionMatrix = eyeCamera.projectionMatrix;
			overlayCamera.cullingMatrix = eyeCamera.projectionMatrix * overlayCamera.worldToCameraMatrix;
			overlayCamera.Render();
		}
	}

	private void PrepareSharedSubmitTextures()
	{
		PrepareSharedSubmitTexture(leftTexture, ref leftSharedTexture, ref leftSharedTextureFailed);
		PrepareSharedSubmitTexture(rightTexture, ref rightSharedTexture, ref rightSharedTextureFailed);
	}

	private void PrepareSharedSubmitTexture(RenderTexture source, ref D3D11SharedTexture sharedTexture, ref bool failed)
	{
		if (!(source == null) && source.IsCreated())
		{
			if (sharedTexture == null && !failed && !D3D11SharedTexture.TryCreate(source, out sharedTexture, out string error))
			{
				failed = true;
			}
			else if (sharedTexture != null && !sharedTexture.CopyFromSource(out error))
			{
				sharedTexture.Dispose();
				sharedTexture = null;
				failed = true;
			}
		}
	}

	private void ReleaseSharedTextures()
	{
		if (leftSharedTexture != null)
		{
			leftSharedTexture.Dispose();
			leftSharedTexture = null;
		}
		if (rightSharedTexture != null)
		{
			rightSharedTexture.Dispose();
			rightSharedTexture = null;
		}
	}

	private static IntPtr GetNativePointer(RenderTexture texture)
	{
		if (!(texture == null))
		{
			return texture.GetNativeTexturePtr();
		}
		return IntPtr.Zero;
	}

	private static IntPtr GetSubmitPointer(RenderTexture texture, D3D11SharedTexture sharedTexture)
	{
		return sharedTexture?.NativePointer ?? GetNativePointer(texture);
	}

	private static OpenVRTextureSubmitType GetSubmitType(D3D11SharedTexture sharedTexture)
	{
		return OpenVRTextureSubmitType.DirectX;
	}
}
