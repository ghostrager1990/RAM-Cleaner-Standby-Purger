using System;
using System.Runtime.InteropServices;

namespace RamCleaner.Core
{
    public readonly record struct FlushResult(bool Succeeded, long FreedBytes);

    public static class MemoryManager
    {
        public static bool EnablePrivilege(string privilegeName)
        {
            IntPtr processHandle = NativeMethods.GetCurrentProcess();
            if (!NativeMethods.OpenProcessToken(processHandle,
                NativeMethods.TOKEN_ADJUST_PRIVILEGES | NativeMethods.TOKEN_QUERY, out IntPtr tokenHandle))
            {
                return false;
            }

            try
            {
                if (!NativeMethods.LookupPrivilegeValue(null, privilegeName, out NativeMethods.LUID luid))
                    return false;

                var privileges = new NativeMethods.TOKEN_PRIVILEGES
                {
                    PrivilegeCount = 1,
                    Luid = luid,
                    Attributes = NativeMethods.SE_PRIVILEGE_ENABLED
                };

                return NativeMethods.AdjustTokenPrivileges(tokenHandle, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero)
                    && Marshal.GetLastWin32Error() == NativeMethods.ERROR_SUCCESS;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (tokenHandle != IntPtr.Zero)
                {
                    NativeMethods.CloseHandle(tokenHandle);
                }
            }
        }

        public static ulong GetAvailablePhysicalBytes()
        {
            var memStatus = NativeMethods.MEMORYSTATUSEX.Create();
            return NativeMethods.GlobalMemoryStatusEx(ref memStatus)
                ? memStatus.ullAvailPhys
                : 0;
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes <= 0) return "0 MB";

            double mb = bytes / (1024.0 * 1024.0);
            if (mb >= 1024.0)
            {
                return $"{mb / 1024.0:0.00} GB";
            }

            return $"{mb:0} MB";
        }

        public static bool FlushCommand(NativeMethods.SYSTEM_MEMORY_LIST_COMMAND command)
        {
            try
            {
                EnablePrivilege(NativeMethods.SE_PROFILE_SINGLE_PROCESS_NAME);
                EnablePrivilege(NativeMethods.SE_INCREASE_QUOTA_NAME);

                GCHandle handle = GCHandle.Alloc((int)command, GCHandleType.Pinned);
                try
                {
                    int result = NativeMethods.NtSetSystemInformation(
                        NativeMethods.SYSTEM_INFORMATION_CLASS.SystemMemoryListInformation,
                        handle.AddrOfPinnedObject(),
                        Marshal.SizeOf<int>());

                    return result == 0; // STATUS_SUCCESS
                }
                finally
                {
                    handle.Free();
                }
            }
            catch
            {
                return false;
            }
        }

        private static FlushResult ExecuteWithStats(Func<bool> action)
        {
            ulong before = GetAvailablePhysicalBytes();
            bool succeeded = action();
            ulong after = GetAvailablePhysicalBytes();

            long freed = (before > 0 && after > before)
                ? (long)(after - before)
                : 0;

            return new FlushResult(succeeded, freed);
        }

        public static bool FlushWorkingSets() => FlushCommand(NativeMethods.SYSTEM_MEMORY_LIST_COMMAND.MemoryEmptyWorkingSets);
        public static bool FlushModifiedPageList() => FlushCommand(NativeMethods.SYSTEM_MEMORY_LIST_COMMAND.MemoryFlushModifiedList);
        public static bool FlushPriority0StandbyList() => FlushCommand(NativeMethods.SYSTEM_MEMORY_LIST_COMMAND.MemoryPurgeLowPriorityStandbyList);
        public static bool FlushStandbyList() => FlushCommand(NativeMethods.SYSTEM_MEMORY_LIST_COMMAND.MemoryPurgeStandbyList);

        public static bool FlushAll()
        {
            bool r1 = FlushWorkingSets();
            bool r2 = FlushModifiedPageList();
            bool r3 = FlushPriority0StandbyList();
            bool r4 = FlushStandbyList();
            return r1 && r2 && r3 && r4;
        }

        public static FlushResult FlushWorkingSetsWithStats() => ExecuteWithStats(FlushWorkingSets);
        public static FlushResult FlushModifiedPageListWithStats() => ExecuteWithStats(FlushModifiedPageList);
        public static FlushResult FlushPriority0StandbyListWithStats() => ExecuteWithStats(FlushPriority0StandbyList);
        public static FlushResult FlushStandbyListWithStats() => ExecuteWithStats(FlushStandbyList);
        public static FlushResult FlushAllWithStats() => ExecuteWithStats(FlushAll);
    }
}
