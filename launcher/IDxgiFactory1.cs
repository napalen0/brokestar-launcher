using System.Runtime.InteropServices;

namespace Foxhound
{
	[ComImport]
	[Guid("770aae78-f26f-4dba-a829-253c83d1b387")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	internal interface IDxgiFactory1
	{
		void SetPrivateData();

		void SetPrivateDataInterface();

		void GetPrivateData();

		void GetParent();

		void EnumAdapters();

		void MakeWindowAssociation();

		void GetWindowAssociation();

		void CreateSwapChain();

		void CreateSoftwareAdapter();

		[PreserveSig]
		int EnumAdapters1(uint index, out IDxgiAdapter1 adapter);
	}
}
