using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

public class TuyaDeviceSettingsStorage
{
    private readonly string _filePath;

    private Dictionary<string, TuyaDeviceSettings> _devices = new Dictionary<string, TuyaDeviceSettings>();

    public TuyaDeviceSettingsStorage(string filePath)
    {
        _filePath = filePath;
    }

    public void Load()
    {
        if (!File.Exists(_filePath))
            return;

        string json = File.ReadAllText(_filePath);

        _devices = JsonConvert.DeserializeObject<Dictionary<string, TuyaDeviceSettings>>(json) ?? new Dictionary<string, TuyaDeviceSettings>();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath));

        string json = JsonConvert.SerializeObject(_devices, Formatting.Indented);
        string tempPath = _filePath + ".tmp";

        File.WriteAllText(tempPath, json);

        if (File.Exists(_filePath))
            File.Replace(tempPath, _filePath, _filePath + ".bak");
        else
            File.Move(tempPath, _filePath);
    }

    public string GetLocalKey(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return string.Empty;

        if (_devices.TryGetValue(deviceId, out var device))
            return device.LocalKey ?? string.Empty;

        return string.Empty;
    }

    public void SaveDevice(string deviceId, string localKey)
    {
        if (string.IsNullOrWhiteSpace(deviceId) || string.IsNullOrWhiteSpace(localKey))
            return;

        _devices[deviceId] = new TuyaDeviceSettings
        {
            DeviceId = deviceId,
            LocalKey = localKey,
            LastConnected = DateTime.Now
        };

        Save();
    }
}