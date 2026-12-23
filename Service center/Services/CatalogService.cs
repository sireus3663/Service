using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Service_center.Client.Models;

namespace Service_center.Client.Services;

public class CatalogService
{
    private readonly ApiClient _api;

    public CatalogService(ApiClient api)
    {
        _api = api;
    }

    public async Task<List<Category>> GetCategories()
    {
        var categories = await _api.GetAsync<List<Category>>("catalog/categories");
        return categories ?? new List<Category>();
    }

    public async Task<Category?> CreateCategory(string name, string description = "")
    {
        var body = new
        {
            Name = name,
            Description = description
        };
        return await _api.PostAsync<Category>("catalog/categories", body);
    }

    public async Task<Category?> UpdateCategory(int categoryId, string? name = null, string? description = null)
    {
        var body = new
        {
            Name = name,
            Description = description
        };
        return await _api.PutAsync<Category>($"catalog/categories/{categoryId}", body);
    }

    public async Task DeleteCategory(int categoryId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"catalog/categories/{categoryId}");
    }

    public async Task<List<CatalogItem>> GetCatalog(
        string? search = null,
        int? categoryId = null,
        string? itemType = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool? inStock = null,
        string? sortBy = null)
    {
        var query = BuildCatalogQuery(search, categoryId, itemType, minPrice, maxPrice, inStock, sortBy);
        var items = await _api.GetAsync<List<CatalogItem>>("catalog" + query);
        return items ?? new List<CatalogItem>();
    }

    public async Task<CatalogItem?> GetCatalogItem(int itemId)
    {
        return await _api.GetAsync<CatalogItem>($"catalog/{itemId}");
    }

    public async Task<CatalogItem?> CreateCatalogItem(
        string name,
        string itemType,
        int categoryId,
        decimal price,
        string description = "",
        string leadTime = "",
        int stockQty = 0,
        string compatibleModels = "")
    {
        var body = new
        {
            Name = name,
            ItemType = itemType,
            CategoryId = categoryId,
            Description = description,
            Price = price,
            LeadTime = leadTime,
            StockQty = stockQty
        };
        return await _api.PostAsync<CatalogItem>("catalog", body);
    }

    public async Task<CatalogItem?> UpdateCatalogItem(
        int itemId,
        string? name = null,
        string? itemType = null,
        int? categoryId = null,
        string? description = null,
        decimal? price = null,
        string? leadTime = null,
        int? stockQty = null)
    {
        var body = new
        {
            Name = name,
            ItemType = itemType,
            CategoryId = categoryId,
            Description = description,
            Price = price,
            LeadTime = leadTime,
            StockQty = stockQty
        };
        return await _api.PutAsync<CatalogItem>($"catalog/{itemId}", body);
    }

    public async Task<CatalogItem?> UpdateItemStock(int itemId, int stockQty)
    {
        var body = new
        {
            StockQty = stockQty
        };
        return await _api.PatchAsync<CatalogItem>($"catalog/{itemId}/stock", body);
    }

    public async Task DeleteCatalogItem(int itemId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"catalog/{itemId}");
    }

    public async Task<List<CatalogPhoto>> GetItemPhotos(int itemId)
    {
        var photos = await _api.GetAsync<List<CatalogPhoto>>($"catalog/{itemId}/photos");
        return photos ?? new List<CatalogPhoto>();
    }

    public async Task<CatalogPhoto?> UploadItemPhoto(int itemId, string filePath)
    {
        return await _api.PostFileAsync<CatalogPhoto>($"catalog/{itemId}/photos", filePath);
    }

    public async Task DeleteItemPhoto(int itemId, int photoId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"catalog/{itemId}/photos/{photoId}");
    }

    public async Task<List<Review>> GetReviews(int itemId)
    {
        var reviews = await _api.GetAsync<List<Review>>($"catalog/{itemId}/reviews");
        return reviews ?? new List<Review>();
    }

    public async Task<Review?> CreateReview(
        int itemId,
        int rating,
        string reviewText,
        int? orderId = null,
        int? masterId = null)
    {
        var body = new
        {
            Rating = rating,
            ReviewText = reviewText,
            OrderId = orderId,
            MasterId = masterId
        };
        return await _api.PostAsync<Review>($"catalog/{itemId}/reviews", body);
    }

    public async Task<List<Review>> GetUserReviews(int userId)
    {
        var reviews = await _api.GetAsync<List<Review>>($"catalog/reviews/user/{userId}");
        return reviews ?? new List<Review>();
    }

    public async Task<List<Review>> GetMyReviews()
    {
        var reviews = await _api.GetAsync<List<Review>>("catalog/reviews/my");
        return reviews ?? new List<Review>();
    }

    public async Task<Review?> UpdateReview(int reviewId, int? rating = null, string? reviewText = null)
    {
        var body = new
        {
            Rating = rating,
            ReviewText = reviewText
        };
        return await _api.PutAsync<Review>($"catalog/reviews/{reviewId}", body);
    }

    public async Task DeleteReview(int reviewId)
    {
        await _api.DeleteAsync<Dictionary<string, string>>($"catalog/reviews/{reviewId}");
    }

    private string BuildCatalogQuery(
        string? search,
        int? categoryId,
        string? itemType,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStock,
        string? sortBy)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
            parts.Add("search=" + Uri.EscapeDataString(search));
        if (categoryId != null)
            parts.Add($"category_id={categoryId}");
        if (!string.IsNullOrWhiteSpace(itemType))
            parts.Add("item_type=" + Uri.EscapeDataString(itemType));
        if (minPrice != null)
            parts.Add("min_price=" + minPrice.Value.ToString(CultureInfo.InvariantCulture));
        if (maxPrice != null)
            parts.Add("max_price=" + maxPrice.Value.ToString(CultureInfo.InvariantCulture));
        if (inStock != null)
            parts.Add("in_stock=" + (inStock.Value ? "true" : "false"));
        if (!string.IsNullOrWhiteSpace(sortBy))
            parts.Add("sort_by=" + Uri.EscapeDataString(sortBy));
        if (parts.Count == 0)
            return "";
        return "?" + string.Join("&", parts);
    }
}
