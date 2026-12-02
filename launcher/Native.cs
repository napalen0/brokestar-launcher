using System;
using System.Runtime.InteropServices;

namespace Foxhound
{
	internal static class Native
	{
		[DllImport("user32.dll")]
		public static extern bool SetProcessDPIAware();

		[DllImport("user32.dll")]
		public static extern bool SetForegroundWindow(IntPtr h);

		[DllImport("dxgi.dll")]
		public static extern int CreateDXGIFactory1([In] ref Guid iid, out IDxgiFactory1 factory);
	}
}
