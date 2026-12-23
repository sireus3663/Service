using System.Collections.Generic;
using System.Threading.Tasks;
using Service_center.Client.Models;

namespace Service_center.Client.Services;

public class DeviceService
{
    private readonly ApiClient _api;

    public DeviceService(ApiClient api)
    {
        _api = api;
    }

    public async Task<List<Device>> GetDevices()
    {
        var devices = await _api.GetAsync<List<Device>>("device");
        return devices ?? new List<Device>();
    }

    public async Task<List<Device>> GetUserDevices(int userId)
    {
        var devices = await _api.GetAsync<List<Device>>($"device/user/{userId}");
        return devices ?? new List<Device>();
    }

    public async Task<Device?> CreateDevice(string deviceType, string model, string serialNumber)
    {
        var body = new
        {
            DeviceType = deviceType,
            Model = model,
            SerialNumber = serialNumber
        };
        return await _api.PostAsync<Device>("device", body);
    }

    public async Task<Device?> UpdateDevice(int deviceId, string? deviceType = null, string? model = null, string? serialNumber = null)
    {
        var body = new
        {
            DeviceType = deviceType,
            Model = model,
            SerialNumber = serialNumber
        };
        return await _api.PatchAsync<Device>($"device/{deviceId}", body);
    }

    public async Task DeleteDevice(int deviceId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"device/{deviceId}");
    }
}
