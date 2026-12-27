using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SecretFlasherManakaVR.Runtime;

internal sealed class D3D11SharedTexture : IDisposable
{
	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int QueryInterfaceDelegate(IntPtr self, ref Guid interfaceGuid, out IntPtr result);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate uint ReleaseDelegate(IntPtr self);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate void GetDescriptionDelegate(IntPtr self, out D3D11Texture2DDescription description);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate void GetDeviceDelegate(IntPtr self, out IntPtr device);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int CreateTexture2DDelegate(IntPtr self, ref D3D11Texture2DDescription description, IntPtr initialData, out IntPtr texture);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate void GetImmediateContextDelegate(IntPtr self, out IntPtr context);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate void CopyResourceDelegate(IntPtr self, IntPtr destination, IntPtr source);

	private struct D3D11Texture2DDescription
	{
		public uint Width;

		public uint Height;

		public uint MipLevels;

		public uint ArraySize;

		public uint Format;

		public DxgiSampleDescription SampleDesc;

		public uint Usage;

		public uint BindFlags;

		public uint CpuAccessFlags;

		public uint MiscFlags;
	}

	private struct DxgiSampleDescription
	{
		public uint Count;

		public uint Quality;
	}

	private const uint D3D11UsageDefault = 0u;

	private const uint D3D11BindShaderResource = 8u;

	private const uint D3D11BindRenderTarget = 32u;

	private static readonly Guid Texture2DGuid = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");

	private IntPtr sourceTexture;

	private IntPtr device;

	private IntPtr immediateContext;

	private IntPtr sharedTexture;

	private IntPtr sharedHandle;

	public IntPtr NativePointer => sharedTexture;

	public IntPtr SharedHandle => sharedHandle;

	public bool HasSharedHandle => sharedHandle != IntPtr.Zero;

	private D3D11SharedTexture(IntPtr sourceTexture, IntPtr device, IntPtr immediateContext, IntPtr sharedTexture, IntPtr sharedHandle)
	{
		this.sourceTexture = sourceTexture;
		this.device = device;
		this.immediateContext = immediateContext;
		this.sharedTexture = sharedTexture;
		this.sharedHandle = sharedHandle;
	}

	public static bool TryCreate(RenderTexture source, out D3D11SharedTexture texture, out string error)
	{
		texture = null;
		error = string.Empty;
		if (source == null)
		{
			error = "source RenderTexture is null";
			return false;
		}
		IntPtr nativeTexturePtr = source.GetNativeTexturePtr();
		if (nativeTexturePtr == IntPtr.Zero)
		{
			error = "source native texture pointer is null";
			return false;
		}
		IntPtr result = IntPtr.Zero;
		IntPtr zero = IntPtr.Zero;
		IntPtr context = IntPtr.Zero;
		IntPtr texture2 = IntPtr.Zero;
		IntPtr zero2 = IntPtr.Zero;
		try
		{
			int num = QueryInterface(nativeTexturePtr, Texture2DGuid, out result);
			if (num < 0 || result == IntPtr.Zero)
			{
				error = "QueryInterface(ID3D11Texture2D) failed: 0x" + num.ToString("X8");
				return false;
			}
			D3D11Texture2DDescription description = GetTexture2DDescription(result);
			description.Usage = 0u;
			description.Format = ToSubmitFormat(description.Format);
			description.BindFlags |= 40u;
			description.CpuAccessFlags = 0u;
			description.MiscFlags = 0u;
			GetDevice(result, out zero);
			if (zero == IntPtr.Zero)
			{
				error = "ID3D11Texture2D.GetDevice returned null";
				return false;
			}
			GetImmediateContext(zero, out context);
			if (context == IntPtr.Zero)
			{
				error = "ID3D11Device.GetImmediateContext returned null";
				return false;
			}
			num = CreateTexture2D(zero, ref description, IntPtr.Zero, out texture2);
			if (num < 0 || texture2 == IntPtr.Zero)
			{
				error = "ID3D11Device.CreateTexture2D(shared) failed: 0x" + num.ToString("X8");
				return false;
			}
			texture = new D3D11SharedTexture(result, zero, context, texture2, zero2);
			result = IntPtr.Zero;
			zero = IntPtr.Zero;
			context = IntPtr.Zero;
			texture2 = IntPtr.Zero;
			return true;
		}
		catch (Exception ex)
		{
			error = "Failed to create D3D11 shared texture: " + ex.Message;
			return false;
		}
		finally
		{
			ReleaseIfNeeded(texture2);
			ReleaseIfNeeded(context);
			ReleaseIfNeeded(zero);
			ReleaseIfNeeded(result);
		}
	}

	public bool CopyFromSource(out string error)
	{
		error = string.Empty;
		if (sourceTexture == IntPtr.Zero || sharedTexture == IntPtr.Zero || immediateContext == IntPtr.Zero)
		{
			error = "shared texture is not initialized";
			return false;
		}
		try
		{
			CopyResource(immediateContext, sharedTexture, sourceTexture);
			return true;
		}
		catch (Exception ex)
		{
			error = "ID3D11DeviceContext.CopyResource failed: " + ex.Message;
			return false;
		}
	}

	public void Dispose()
	{
		ReleaseIfNeeded(sharedTexture);
		ReleaseIfNeeded(immediateContext);
		ReleaseIfNeeded(device);
		ReleaseIfNeeded(sourceTexture);
		sharedTexture = IntPtr.Zero;
		immediateContext = IntPtr.Zero;
		device = IntPtr.Zero;
		sourceTexture = IntPtr.Zero;
		sharedHandle = IntPtr.Zero;
	}

	private static int QueryInterface(IntPtr comObject, Guid interfaceGuid, out IntPtr result)
	{
		return Marshal.GetDelegateForFunctionPointer<QueryInterfaceDelegate>(ReadVTableFunction(comObject, 0))(comObject, ref interfaceGuid, out result);
	}

	private static uint Release(IntPtr comObject)
	{
		return Marshal.GetDelegateForFunctionPointer<ReleaseDelegate>(ReadVTableFunction(comObject, 2))(comObject);
	}

	private static void ReleaseIfNeeded(IntPtr comObject)
	{
		if (comObject != IntPtr.Zero)
		{
			Release(comObject);
		}
	}

	private static D3D11Texture2DDescription GetTexture2DDescription(IntPtr texture2D)
	{
		Marshal.GetDelegateForFunctionPointer<GetDescriptionDelegate>(ReadVTableFunction(texture2D, 10))(texture2D, out var description);
		return description;
	}

	private static void GetDevice(IntPtr texture2D, out IntPtr device)
	{
		Marshal.GetDelegateForFunctionPointer<GetDeviceDelegate>(ReadVTableFunction(texture2D, 3))(texture2D, out device);
	}

	private static int CreateTexture2D(IntPtr device, ref D3D11Texture2DDescription description, IntPtr initialData, out IntPtr texture)
	{
		return Marshal.GetDelegateForFunctionPointer<CreateTexture2DDelegate>(ReadVTableFunction(device, 5))(device, ref description, initialData, out texture);
	}

	private static void GetImmediateContext(IntPtr device, out IntPtr context)
	{
		Marshal.GetDelegateForFunctionPointer<GetImmediateContextDelegate>(ReadVTableFunction(device, 40))(device, out context);
	}

	private static void CopyResource(IntPtr context, IntPtr destination, IntPtr source)
	{
		Marshal.GetDelegateForFunctionPointer<CopyResourceDelegate>(ReadVTableFunction(context, 47))(context, destination, source);
	}

	private static uint ToSubmitFormat(uint sourceFormat)
	{
		return sourceFormat switch
		{
			27u => 28u, 
			90u => 87u, 
			_ => sourceFormat, 
		};
	}

	private static IntPtr ReadVTableFunction(IntPtr comObject, int slot)
	{
		return Marshal.ReadIntPtr(Marshal.ReadIntPtr(comObject), slot * IntPtr.Size);
	}
}
