using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Service_center.Client.Models;

namespace Service_center.Client.Services;

public class OrderService
{
    private readonly ApiClient _api;

    public OrderService(ApiClient api)
    {
        _api = api;
    }

    public async Task<List<Order>> GetOrders(int? statusId = null, int? masterId = null, int? userId = null, string? search = null, string? sortBy = null)
    {
        var query = BuildQuery(statusId, masterId, userId, search, sortBy);
        var orders = await _api.GetAsync<List<Order>>("orders" + query);
        return orders ?? new List<Order>();
    }

    public async Task<List<Status>> GetStatuses()
    {
        var statuses = await _api.GetAsync<List<Status>>("orders/statuses");
        return statuses ?? new List<Status>();
    }

    public async Task<Status?> CreateStatus(string name, int sortOrder = 0)
    {
        var body = new
        {
            Name = name,
            SortOrder = sortOrder
        };
        return await _api.PostAsync<Status>("orders/statuses", body);
    }

    public async Task<Status?> UpdateStatus(int statusId, string? name = null, int? sortOrder = null)
    {
        var body = new
        {
            Name = name,
            SortOrder = sortOrder
        };
        return await _api.PutAsync<Status>($"orders/statuses/{statusId}", body);
    }

    public async Task DeleteStatus(int statusId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"orders/statuses/{statusId}");
    }

    public async Task<Order?> GetOrder(int orderId)
    {
        return await _api.GetAsync<Order>($"orders/{orderId}");
    }

    public async Task<Order?> TrackOrder(string orderNumber)
    {
        return await _api.GetAsync<Order>($"orders/track/{Uri.EscapeDataString(orderNumber)}");
    }

    public async Task<List<Order>> GetMyOrders(int userId)
    {
        var orders = await _api.GetAsync<List<Order>>($"me/orders?user_id={userId}");
        return orders ?? new List<Order>();
    }

    public async Task<Order?> CreateOrder(int deviceId, string malfunction, int? catalogItemId = null, int quantity = 1)
    {
        var body = new
        {
            DeviceId = deviceId,
            Malfunction = malfunction,
            CatalogItemId = catalogItemId,
            Quantity = quantity
        };
        return await _api.PostAsync<Order>("orders", body);
    }

    public async Task<Order?> UpdateOrderStatus(int orderId, int statusId, int? masterId = null)
    {
        var body = new
        {
            StatusId = statusId,
            MasterId = masterId
        };
        return await _api.PatchAsync<Order>($"orders/{orderId}/status", body);
    }

    public async Task<Order?> AddService(int orderId, int catalogItemId, int quantity = 1)
    {
        var body = new
        {
            CatalogItemId = catalogItemId,
            Quantity = quantity
        };
        return await _api.PostAsync<Order>($"orders/{orderId}/services", body);
    }

    public async Task<Order?> AddPart(int orderId, int catalogItemId, int quantity = 1)
    {
        var body = new
        {
            CatalogItemId = catalogItemId,
            Quantity = quantity
        };
        return await _api.PostAsync<Order>($"orders/{orderId}/parts", body);
    }

    public async Task<Order?> DeleteOrderItem(int orderId, int orderItemId)
    {
        return await _api.DeleteAsync<Order>($"orders/{orderId}/items/{orderItemId}");
    }

    public async Task DeleteOrder(int orderId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"orders/{orderId}");
    }

    private string BuildQuery(int? statusId, int? masterId, int? userId, string? search, string? sortBy)
    {
        var parts = new List<string>();
        if (statusId != null)
            parts.Add($"status_id={statusId}");
        if (masterId != null)
            parts.Add($"master_id={masterId}");
        if (userId != null)
            parts.Add($"user_id={userId}");
        if (!string.IsNullOrWhiteSpace(search))
            parts.Add("search=" + Uri.EscapeDataString(search));
        if (!string.IsNullOrWhiteSpace(sortBy))
            parts.Add("sort_by=" + Uri.EscapeDataString(sortBy));
        if (parts.Count == 0)
            return "";
        return "?" + string.Join("&", parts);
    }
}
