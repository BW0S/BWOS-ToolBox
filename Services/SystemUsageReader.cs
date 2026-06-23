using System.IO;
using System.Runtime.InteropServices;

namespace BWOSToolbox.Services;

public sealed class SystemUsageReader
{
    private ulong _previousIdle;
    private ulong _previousKernel;
    private ulong _previousUser;
    private bool _hasPreviousCpuSample;

    public double ReadCpuUsagePercent()
    {
        if (!GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
        {
            return 0;
        }

        var idle = ToUInt64(idleTime);
        var kernel = ToUInt64(kernelTime);
        var user = ToUInt64(userTime);

        if (!_hasPreviousCpuSample)
        {
            _previousIdle = idle;
            _previousKernel = kernel;
            _previousUser = user;
            _hasPreviousCpuSample = true;
            return 0;
        }

        var idleDiff = idle - _previousIdle;
        var kernelDiff = kernel - _previousKernel;
        var userDiff = user - _previousUser;
        var total = kernelDiff + userDiff;

        _previousIdle = idle;
        _previousKernel = kernel;
        _previousUser = user;

        if (total == 0)
        {
            return 0;
        }

        var usage = (total - idleDiff) * 100.0 / total;
        return Math.Clamp(usage, 0, 100);
    }

    public MemoryUsage ReadMemoryUsage()
    {
        var memoryStatus = new MemoryStatusEx();
        if (!GlobalMemoryStatusEx(memoryStatus))
        {
            return new MemoryUsage(0, 0);
        }

        var total = memoryStatus.TotalPhys;
        var used = total - memoryStatus.AvailPhys;
        return new MemoryUsage(total, used);
    }

    public IReadOnlyList<DiskUsage> ReadDiskUsages()
    {
        var result = new List<DiskUsage>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.TotalSize <= 0)
                {
                    continue;
                }

                var total = (ulong)drive.TotalSize;
                var free = (ulong)drive.AvailableFreeSpace;
                result.Add(new DiskUsage(drive.Name.TrimEnd('\\'), total, total - free, free));
            }
            catch
            {
                // Inaccessible, empty, or transient drives are skipped.
            }
        }

        return result;
    }

    private static ulong ToUInt64(FileTime fileTime)
    {
        return ((ulong)fileTime.HighDateTime << 32) | fileTime.LowDateTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatusEx lpBuffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint LowDateTime;
        public uint HighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private sealed class MemoryStatusEx
    {
        public uint Length = (uint)Marshal.SizeOf<MemoryStatusEx>();
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }
}

public readonly record struct MemoryUsage(ulong TotalBytes, ulong UsedBytes)
{
    public double UsedPercent => TotalBytes == 0 ? 0 : UsedBytes * 100.0 / TotalBytes;
}

public readonly record struct DiskUsage(string Name, ulong TotalBytes, ulong UsedBytes, ulong FreeBytes)
{
    public double UsedPercent => TotalBytes == 0 ? 0 : UsedBytes * 100.0 / TotalBytes;
}

