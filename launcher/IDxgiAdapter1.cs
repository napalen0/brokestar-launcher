using System.Runtime.InteropServices;

namespace Foxhound
{
	[ComImport]
	[Guid("29038f61-3839-4626-91fd-086879011a05")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	internal interface IDxgiAdapter1
	{
		void SetPrivateData();

		void SetPrivateDataInterface();

		void GetPrivateData();

		void GetParent();

		void EnumOutputs();

		void GetDesc();

		void CheckInterfaceSupport();

		[PreserveSig]
		int GetDesc1(out DxgiAdapterDesc1 desc);
	}
}
