using System.Globalization;
using System.Management;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class CpuTemperatureService : IDisposable
{
    private static readonly object InstancesLock = new();
    private static readonly List<WeakReference<CpuTemperatureService>> Instances = new();

    private readonly AppSettingsService _settings;
    private readonly SensorDriverGuard _driverGuard;
    private readonly SemaphoreSlim _readGate = new(1, 1);
    private bool _disposed;

    public CpuTemperatureService(
        AppSettingsService settings,
        SensorDriverGuard driverGuard,
        LogService log)
    {
        _settings = settings;
        _driverGuard = driverGuard;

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

    public async Task<CpuTemperatureResult> ReadAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed || !await _readGate.WaitAsync(0, cancellationToken))
        {
            return CpuTemperatureResult.Unavailable();
        }

        var worker = Task.Run(ReadCurrentMode);
        var timeout = Task.Delay(TimeSpan.FromMilliseconds(1400), cancellationToken);
        var completed = await Task.WhenAny(worker, timeout);

        if (completed != worker)
        {
            _ = worker.ContinueWith(
                _ => _readGate.Release(),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
            _driverGuard.WriteDebug("CPU sıcaklığı okuması zaman aşımına uğradı.");
            return CpuTemperatureResult.Unavailable();
        }

        try
        {
            return await worker;
        }
        finally
        {
            _readGate.Release();
        }
    }

    public void Dispose()
    {
        _disposed = true;
    }

    private CpuTemperatureResult ReadCurrentMode()
    {
        if (_disposed)
        {
            return CpuTemperatureResult.Unavailable();
        }

        return _settings.Current.CpuTemperatureMode switch
        {
            CpuTemperatureMode.Off => CpuTemperatureResult.Off(),
            CpuTemperatureMode.Safe => ReadSafeSources(),
            CpuTemperatureMode.Advanced => ReadAdvancedSources(),
            CpuTemperatureMode.Automatic => ReadAutomaticSources(),
            _ => CpuTemperatureResult.Unavailable()
        };
    }

    private CpuTemperatureResult ReadAutomaticSources()
    {
        var safe = ReadSafeSources();
        if (safe.IsAvailable || !_settings.Current.AdvancedSensorConsent)
        {
            return safe;
        }

        return ReadAdvancedOnlySources();
    }

    private CpuTemperatureResult ReadAdvancedSources()
    {
        var advanced = ReadAdvancedOnlySources();
        return advanced.IsAvailable ? advanced : ReadSafeSources();
    }

    private CpuTemperatureResult ReadSafeSources()
    {
        var value = TryReadAcpiWmiTemperature();
        return value.HasValue
            ? CpuTemperatureResult.FromValue(value.Value, "WMI/ACPI")
            : CpuTemperatureResult.Unavailable();
    }

    private CpuTemperatureResult ReadAdvancedOnlySources()
    {
        var performanceValue = TryReadThermalZonePerformanceTemperature();
        if (performanceValue.HasValue)
        {
            return CpuTemperatureResult.FromValue(performanceValue.Value, "Windows Thermal Zone");
        }

        var probeValue = TryReadCimTemperatureProbe();
        return probeValue.HasValue
            ? CpuTemperatureResult.FromValue(probeValue.Value, "Windows Temperature Probe")
            : CpuTemperatureResult.Unavailable();
    }

    private double? TryReadAcpiWmiTemperature()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\WMI",
                "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
            return ReadMaximum(searcher, "CurrentTemperature", ConvertTenthsKelvin);
        }
        catch (Exception exception)
        {
            _driverGuard.WriteDebug($"WMI/ACPI okunamadı: {exception.Message}");
            return null;
        }
    }

    private double? TryReadThermalZonePerformanceTemperature()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                "SELECT Temperature, HighPrecisionTemperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation");

            var values = new List<double>();
            foreach (ManagementObject item in searcher.Get())
            {
                AddConvertedValue(values, item["HighPrecisionTemperature"], ConvertTenthsKelvin);
                AddConvertedValue(values, item["Temperature"], ConvertKelvin);
            }

            return values.Count == 0 ? null : values.Max();
        }
        catch (Exception exception)
        {
            _driverGuard.WriteDebug($"Windows Thermal Zone okunamadı: {exception.Message}");
            return null;
        }
    }

    private double? TryReadCimTemperatureProbe()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                "SELECT CurrentReading FROM Win32_TemperatureProbe");

            var values = new List<double>();
            foreach (ManagementObject item in searcher.Get())
            {
                if (item["CurrentReading"] is null)
                {
                    continue;
                }

                var raw = Convert.ToDouble(item["CurrentReading"], CultureInfo.InvariantCulture);
                var candidates = new[]
                {
                    raw / 10.0,
                    raw - 273.15,
                    raw / 10.0 - 273.15
                };
                var valid = candidates
                    .Where(IsValidTemperature)
                    .Select(value => (double?)value)
                    .FirstOrDefault();
                if (valid.HasValue)
                {
                    values.Add(valid.Value);
                }
            }

            return values.Count == 0 ? null : values.Max();
        }
        catch (Exception exception)
        {
            _driverGuard.WriteDebug($"Windows Temperature Probe okunamadı: {exception.Message}");
            return null;
        }
    }

    private static double? ReadMaximum(
        ManagementObjectSearcher searcher,
        string propertyName,
        Func<double, double> converter)
    {
        var values = new List<double>();
        foreach (ManagementObject item in searcher.Get())
        {
            AddConvertedValue(values, item[propertyName], converter);
        }

        return values.Count == 0 ? null : values.Max();
    }

    private static void AddConvertedValue(
        ICollection<double> values,
        object? rawValue,
        Func<double, double> converter)
    {
        if (rawValue is null)
        {
            return;
        }

        var raw = Convert.ToDouble(rawValue, CultureInfo.InvariantCulture);
        var celsius = converter(raw);
        if (IsValidTemperature(celsius))
        {
            values.Add(celsius);
        }
    }

    private static double ConvertTenthsKelvin(double value)
    {
        return value / 10.0 - 273.15;
    }

    private static double ConvertKelvin(double value)
    {
        return value - 273.15;
    }

    private static bool IsValidTemperature(double value)
    {
        return !double.IsNaN(value)
            && !double.IsInfinity(value)
            && value >= 0
            && value <= 120;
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
