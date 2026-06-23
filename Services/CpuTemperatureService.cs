using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Management;
using System.Text;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class CpuTemperatureService : IDisposable
{
    private static readonly object InstancesLock = new();
    private static readonly List<WeakReference<CpuTemperatureService>> Instances = new();

    private readonly AppSettingsService _settings;
    private readonly SensorDriverGuard _driverGuard;
    private readonly LogService _log;
    private readonly object _sync = new();
    private bool _disposed;
    private bool _advancedWarningLogged;

    public CpuTemperatureService(AppSettingsService settings, SensorDriverGuard driverGuard, LogService log)
    {
        _settings = settings;
        _driverGuard = driverGuard;
        _log = log;

        lock (InstancesLock)
        {
            Instances.Add(new WeakReference<CpuTemperatureService>(this));
        }
    }

    public static void ShutdownAll()
    {
        lock (InstancesLock)
        {
            foreach (var reference in Instances.ToList())
            {
                if (reference.TryGetTarget(out var service))
                {
                    service.Dispose();
                }
            }

            Instances.Clear();
        }
    }

    public CpuTemperatureResult Read()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return CpuTemperatureResult.Unavailable();
            }

            if (_driverGuard.DetectAndTryCleanupDriverFiles())
            {
                _settings.DisableCpuTemperatureMode("Uygulama klasöründe runtime driver dosyası algılandı.");
                return CpuTemperatureResult.Unavailable();
            }

            return _settings.Current.CpuTemperatureMode switch
            {
                CpuTemperatureMode.Off => CpuTemperatureResult.Off(),
                CpuTemperatureMode.Safe => ReadSafeSources(),
                CpuTemperatureMode.Advanced => ReadAdvancedSources(),
                _ => CpuTemperatureResult.Unavailable()
            };
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _driverGuard.DetectAndTryCleanupDriverFiles();
            _driverGuard.WriteDriverLog("CPU sıcaklığı servisi kapatıldı.");
        }
    }

    private CpuTemperatureResult ReadSafeSources()
    {
        var acpi = TryReadAcpiWmiTemperature();
        if (acpi.HasValue)
        {
            return CpuTemperatureResult.FromValue(acpi.Value, "WMI/ACPI");
        }

        var hwInfo = TryReadHwInfoSharedMemoryTemperature();
        if (hwInfo.HasValue)
        {
            return CpuTemperatureResult.FromValue(hwInfo.Value, "HWiNFO Shared Memory");
        }

        return CpuTemperatureResult.Unavailable();
    }

    private CpuTemperatureResult ReadAdvancedSources()
    {
        if (!_advancedWarningLogged)
        {
            _advancedWarningLogged = true;
            _driverGuard.WriteDriverLog("Gelişmiş CPU sensör modu seçildi. Düşük seviye driver kullanan okuyucu bu sürümde yüklenmiyor.");
        }

        var safeResult = ReadSafeSources();
        return safeResult.IsAvailable ? safeResult : CpuTemperatureResult.Unavailable();
    }

    private double? TryReadAcpiWmiTemperature()
    {
        try
        {
            var values = new List<double>();
            using var searcher = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");

            foreach (ManagementObject item in searcher.Get())
            {
                if (item["CurrentTemperature"] is null)
                {
                    continue;
                }

                var rawKelvinTenths = Convert.ToDouble(item["CurrentTemperature"], CultureInfo.InvariantCulture);
                var celsius = rawKelvinTenths / 10.0 - 273.15;
                if (celsius is > 0 and < 130)
                {
                    values.Add(celsius);
                }
            }

            return values.Count == 0 ? null : values.Max();
        }
        catch (Exception exception)
        {
            _driverGuard.WriteDriverLog($"WMI/ACPI CPU sıcaklığı okunamadı: {exception.Message}");
            return null;
        }
    }

    private double? TryReadHwInfoSharedMemoryTemperature()
    {
        try
        {
            using var mappedFile = MemoryMappedFile.OpenExisting("Global\\HWiNFO_SENS_SM2", MemoryMappedFileRights.Read);
            using var accessor = mappedFile.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);

            if (accessor.Capacity < 64 || accessor.Capacity > int.MaxValue)
            {
                return null;
            }

            var buffer = new byte[(int)accessor.Capacity];
            accessor.ReadArray(0, buffer, 0, buffer.Length);

            var header = HwInfoHeader.TryRead(buffer);
            if (header is null || !header.Value.IsSane(buffer.Length))
            {
                return null;
            }

            var sensorNames = ReadHwInfoSensorNames(buffer, header.Value);
            var candidates = ReadHwInfoTemperatureReadings(buffer, header.Value, sensorNames)
                .OrderBy(candidate => candidate.Rank)
                .ThenByDescending(candidate => candidate.Value)
                .ToList();

            return candidates.Count == 0 ? null : candidates[0].Value;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (Exception exception)
        {
            _driverGuard.WriteDriverLog($"HWiNFO Shared Memory okunamadı: {exception.Message}");
            return null;
        }
    }

    private static Dictionary<uint, string> ReadHwInfoSensorNames(byte[] buffer, HwInfoHeader header)
    {
        var sensors = new Dictionary<uint, string>();

        for (uint i = 0; i < header.SensorCount; i++)
        {
            var offset = checked((int)(header.SensorOffset + i * header.SensorElementSize));
            if (offset + 264 > buffer.Length)
            {
                break;
            }

            var name = ReadNullTerminatedString(buffer, offset + 8, 128);
            if (!string.IsNullOrWhiteSpace(name))
            {
                sensors[i] = name;
            }
        }

        return sensors;
    }

    private static IEnumerable<HwInfoTemperatureCandidate> ReadHwInfoTemperatureReadings(byte[] buffer, HwInfoHeader header, Dictionary<uint, string> sensorNames)
    {
        for (uint i = 0; i < header.ReadingCount; i++)
        {
            var offset = checked((int)(header.ReadingOffset + i * header.ReadingElementSize));
            if (offset + 300 > buffer.Length)
            {
                break;
            }

            var readingType = BitConverter.ToUInt32(buffer, offset);
            if (readingType != 1)
            {
                continue;
            }

            var sensorIndex = BitConverter.ToUInt32(buffer, offset + 4);
            var label = ReadNullTerminatedString(buffer, offset + 12, 128);
            var unit = ReadNullTerminatedString(buffer, offset + 268, 16);
            var valueOffset = offset + 284;

            if (valueOffset + sizeof(double) > buffer.Length)
            {
                continue;
            }

            var value = BitConverter.ToDouble(buffer, valueOffset);
            sensorNames.TryGetValue(sensorIndex, out var sensorName);
            var combinedName = $"{sensorName} {label}";

            if (!IsCpuTemperatureName(combinedName) || !IsCelsiusUnit(unit) || value is <= 0 or >= 130)
            {
                continue;
            }

            yield return new HwInfoTemperatureCandidate(value, RankCpuTemperatureName(combinedName));
        }
    }

    private static bool IsCpuTemperatureName(string name)
    {
        var lower = name.ToLowerInvariant();
        return (lower.Contains("cpu") || lower.Contains("core") || lower.Contains("package") || lower.Contains("tctl") || lower.Contains("tdie"))
            && !lower.Contains("gpu")
            && !lower.Contains("ssd")
            && !lower.Contains("drive");
    }

    private static bool IsCelsiusUnit(string unit)
    {
        return unit.Contains("c", StringComparison.OrdinalIgnoreCase) || unit.Contains("°", StringComparison.OrdinalIgnoreCase);
    }

    private static int RankCpuTemperatureName(string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("package"))
        {
            return 0;
        }

        if (lower.Contains("tctl") || lower.Contains("tdie"))
        {
            return 1;
        }

        if (lower.Contains("core max") || lower.Contains("max"))
        {
            return 2;
        }

        if (lower.Contains("core"))
        {
            return 3;
        }

        return lower.Contains("cpu") ? 4 : 9;
    }

    private static string ReadNullTerminatedString(byte[] buffer, int offset, int length)
    {
        var end = offset;
        var max = Math.Min(offset + length, buffer.Length);
        while (end < max && buffer[end] != 0)
        {
            end++;
        }

        return Encoding.Default.GetString(buffer, offset, end - offset).Trim();
    }

    private readonly record struct HwInfoTemperatureCandidate(double Value, int Rank);

    private readonly record struct HwInfoHeader(
        uint SensorOffset,
        uint SensorElementSize,
        uint SensorCount,
        uint ReadingOffset,
        uint ReadingElementSize,
        uint ReadingCount)
    {
        public static HwInfoHeader? TryRead(byte[] buffer)
        {
            if (buffer.Length < 44)
            {
                return null;
            }

            return new HwInfoHeader(
                BitConverter.ToUInt32(buffer, 20),
                BitConverter.ToUInt32(buffer, 24),
                BitConverter.ToUInt32(buffer, 28),
                BitConverter.ToUInt32(buffer, 32),
                BitConverter.ToUInt32(buffer, 36),
                BitConverter.ToUInt32(buffer, 40));
        }

        public bool IsSane(int length)
        {
            return SensorOffset < length
                && ReadingOffset < length
                && SensorElementSize >= 264
                && ReadingElementSize >= 292
                && SensorCount < 4096
                && ReadingCount < 16384;
        }
    }
}

public sealed class CpuTemperatureResult
{
    public bool IsAvailable { get; init; }
    public bool IsOff { get; init; }
    public double? Celsius { get; init; }
    public string Source { get; init; } = "";

    public static CpuTemperatureResult FromValue(double celsius, string source)
    {
        return new CpuTemperatureResult
        {
            IsAvailable = true,
            Celsius = celsius,
            Source = source
        };
    }

    public static CpuTemperatureResult Unavailable()
    {
        return new CpuTemperatureResult();
    }

    public static CpuTemperatureResult Off()
    {
        return new CpuTemperatureResult { IsOff = true };
    }
}


