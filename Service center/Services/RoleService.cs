using System.Collections.Generic;
using System.Threading.Tasks;
using Service_center.Client.Models;

namespace Service_center.Client.Services;

public class RoleService
{
    private readonly ApiClient _api;

    public RoleService(ApiClient api)
    {
        _api = api;
    }

    public async Task<List<Master>> GetMasters()
    {
        var masters = await _api.GetAsync<List<Master>>("role/masters");
        return masters ?? new List<Master>();
    }

    public async Task<Master?> GetMaster(int userId)
    {
        return await _api.GetAsync<Master>($"role/masters/{userId}");
    }

    public async Task<List<Specialization>> GetMasterSpecializations(int userId)
    {
        var items = await _api.GetAsync<List<Specialization>>($"role/masters/{userId}/specializations");
        return items ?? new List<Specialization>();
    }

    public async Task<List<Specialization>> GetSpecializations()
    {
        var items = await _api.GetAsync<List<Specialization>>("role/specializations");
        return items ?? new List<Specialization>();
    }

    public async Task<Master?> MakeMaster(int userId)
    {
        var body = new
        {
            UserId = userId
        };
        return await _api.PostAsync<Master>("role/masters", body);
    }

    public async Task RemoveMaster(int userId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"role/masters/{userId}");
    }

    public async Task<List<Specialization>> AddMasterSpecialization(int userId, int specializationId)
    {
        var body = new
        {
            SpecializationId = specializationId
        };
        var items = await _api.PostAsync<List<Specialization>>($"role/masters/{userId}/specializations", body);
        return items ?? new List<Specialization>();
    }

    public async Task<List<Specialization>> RemoveMasterSpecialization(int userId, int specializationId)
    {
        var items = await _api.DeleteAsync<List<Specialization>>($"role/masters/{userId}/specializations/{specializationId}");
        return items ?? new List<Specialization>();
    }

    public async Task<Specialization?> CreateSpecialization(string name)
    {
        var body = new
        {
            Name = name
        };
        return await _api.PostAsync<Specialization>("role/specializations", body);
    }

    public async Task<Specialization?> UpdateSpecialization(int specializationId, string name)
    {
        var body = new
        {
            Name = name
        };
        return await _api.PatchAsync<Specialization>($"role/specializations/{specializationId}", body);
    }

    public async Task DeleteSpecialization(int specializationId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"role/specializations/{specializationId}");
    }
}
