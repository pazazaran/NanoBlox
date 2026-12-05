using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace NanoBlox.Core
{
    public static class WifiOptimizer
    {
        private const uint WlanClientVersionVista = 2;
        private const uint WlanIntfOpcodeMediaStreamingMode = 3;
        private const int WlanInterfaceStateConnected = 1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_INTERFACE_INFO
        {
            public Guid InterfaceGuid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string strInterfaceDescription;
            public int isState;
        }

        [DllImport("wlanapi.dll", SetLastError = true)]
        private static extern uint WlanOpenHandle(
            uint dwClientVersion,
            IntPtr pReserved,
            out uint pdwNegotiatedVersion,
            out IntPtr phClientHandle);

        [DllImport("wlanapi.dll", SetLastError = true)]
        private static extern uint WlanCloseHandle(
            IntPtr hClientHandle,
            IntPtr pReserved);

        [DllImport("wlanapi.dll", SetLastError = true)]
        private static extern uint WlanEnumInterfaces(
            IntPtr hClientHandle,
            IntPtr pReserved,
            out IntPtr ppInterfaceList);

        [DllImport("wlanapi.dll", SetLastError = true)]
        private static extern void WlanFreeMemory(IntPtr pMemory);

        [DllImport("wlanapi.dll", SetLastError = true)]
        private static extern uint WlanSetInterface(
            IntPtr hClientHandle,
            ref Guid pInterfaceGuid,
            uint OpCode,
            uint dwDataSize,
            IntPtr pData,
            IntPtr pReserved);

        public static string DetectConnectedWifiName()
        {
            IntPtr clientHandle = IntPtr.Zero;
            IntPtr ifaceListPtr = IntPtr.Zero;
            try
            {
                uint negotiated;
                if (WlanOpenHandle(WlanClientVersionVista, IntPtr.Zero, out negotiated, out clientHandle) != 0)
                {
                    return string.Empty;
                }

                if (WlanEnumInterfaces(clientHandle, IntPtr.Zero, out ifaceListPtr) != 0 || ifaceListPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }

                int count = Marshal.ReadInt32(ifaceListPtr, 0);
                int structSize = Marshal.SizeOf(typeof(WLAN_INTERFACE_INFO));
                long baseAddr = ifaceListPtr.ToInt64() + 8L;

                for (int i = 0; i < count; i++)
                {
                    IntPtr itemPtr = new IntPtr(baseAddr + (long)i * structSize);
                    WLAN_INTERFACE_INFO info = (WLAN_INTERFACE_INFO)Marshal.PtrToStructure(itemPtr, typeof(WLAN_INTERFACE_INFO));
                    if (info.isState == WlanInterfaceStateConnected && !string.IsNullOrEmpty(info.strInterfaceDescription))
                    {
                        return info.strInterfaceDescription.Trim();
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (ifaceListPtr != IntPtr.Zero)
                {
                    try { WlanFreeMemory(ifaceListPtr); } catch { }
                }
                if (clientHandle != IntPtr.Zero)
                {
                    try { WlanCloseHandle(clientHandle, IntPtr.Zero); } catch { }
                }
            }

            return string.Empty;
        }

        internal static List<Guid> EnableStreamingModeOnHandle(IntPtr clientHandle)
        {
            List<Guid> modified = new List<Guid>();
            if (clientHandle == IntPtr.Zero)
            {
                return modified;
            }

            IntPtr ifaceListPtr = IntPtr.Zero;
            IntPtr boolPtr = IntPtr.Zero;
            try
            {
                if (WlanEnumInterfaces(clientHandle, IntPtr.Zero, out ifaceListPtr) != 0 || ifaceListPtr == IntPtr.Zero)
                {
                    return modified;
                }

                int count = Marshal.ReadInt32(ifaceListPtr, 0);
                if (count <= 0)
                {
                    return modified;
                }

                boolPtr = Marshal.AllocHGlobal(4);
                Marshal.WriteInt32(boolPtr, 1);

                int structSize = Marshal.SizeOf(typeof(WLAN_INTERFACE_INFO));
                long baseAddr = ifaceListPtr.ToInt64() + 8L;

                for (int i = 0; i < count; i++)
                {
                    IntPtr itemPtr = new IntPtr(baseAddr + (long)i * structSize);
                    WLAN_INTERFACE_INFO info = (WLAN_INTERFACE_INFO)Marshal.PtrToStructure(itemPtr, typeof(WLAN_INTERFACE_INFO));
                    if (info.isState == WlanInterfaceStateConnected)
                    {
                        Guid guid = info.InterfaceGuid;
                        if (WlanSetInterface(clientHandle, ref guid, WlanIntfOpcodeMediaStreamingMode, 4u, boolPtr, IntPtr.Zero) == 0)
                        {
                            modified.Add(guid);
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (boolPtr != IntPtr.Zero)
                {
                    try { Marshal.FreeHGlobal(boolPtr); } catch { }
                }
                if (ifaceListPtr != IntPtr.Zero)
                {
                    try { WlanFreeMemory(ifaceListPtr); } catch { }
                }
            }

            return modified;
        }

        internal static void DisableStreamingModeAndClose(IntPtr clientHandle, List<Guid> guids)
        {
            if (clientHandle == IntPtr.Zero)
            {
                return;
            }

            IntPtr boolPtr = IntPtr.Zero;
            try
            {
                if (guids != null && guids.Count > 0)
                {
                    boolPtr = Marshal.AllocHGlobal(4);
                    Marshal.WriteInt32(boolPtr, 0);
                    for (int i = 0; i < guids.Count; i++)
                    {
                        Guid guid = guids[i];
                        try
                        {
                            WlanSetInterface(clientHandle, ref guid, WlanIntfOpcodeMediaStreamingMode, 4u, boolPtr, IntPtr.Zero);
                        }
                        catch
                        {
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (boolPtr != IntPtr.Zero)
                {
                    try { Marshal.FreeHGlobal(boolPtr); } catch { }
                }
                try { WlanCloseHandle(clientHandle, IntPtr.Zero); } catch { }
            }
        }

        internal static IntPtr TryOpenHandle()
        {
            try
            {
                uint negotiated;
                IntPtr handle;
                if (WlanOpenHandle(WlanClientVersionVista, IntPtr.Zero, out negotiated, out handle) == 0)
                {
                    return handle;
                }
            }
            catch
            {
            }
            return IntPtr.Zero;
        }
    }

    public sealed class WifiSessionGuard : IDisposable
    {
        private IntPtr _clientHandle;
        private List<Guid> _modifiedGuids;
        private bool _disposed;

        private WifiSessionGuard(IntPtr handle, List<Guid> guids)
        {
            _clientHandle = handle;
            _modifiedGuids = guids != null ? guids : new List<Guid>();
        }

        public bool IsActive
        {
            get { return _clientHandle != IntPtr.Zero && _modifiedGuids.Count > 0; }
        }

        public static WifiSessionGuard Acquire()
        {
            IntPtr handle = WifiOptimizer.TryOpenHandle();
            if (handle == IntPtr.Zero)
            {
                return new WifiSessionGuard(IntPtr.Zero, null);
            }

            List<Guid> guids = WifiOptimizer.EnableStreamingModeOnHandle(handle);
            if (guids.Count == 0)
            {
                WifiOptimizer.DisableStreamingModeAndClose(handle, null);
                return new WifiSessionGuard(IntPtr.Zero, null);
            }

            return new WifiSessionGuard(handle, guids);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            WifiOptimizer.DisableStreamingModeAndClose(_clientHandle, _modifiedGuids);
            _clientHandle = IntPtr.Zero;
        }
    }
}
