using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Service_center.Client.Models;

// Данные учётной записи пользователя
public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// Регистрация и вход
public class AuthResponse
{
    public int UserId { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

// Смена пароля
public class TokenResponse
{
    public string Token { get; set; } = string.Empty;
}

// Смена имени пользователя
public class ChangeNameResponse
{
    public string FullName { get; set; } = string.Empty;
}

// Устройство клиента, принятое в ремонт
public class Device
{
    public int Id { get; set; }
    public string DeviceType { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// Специализация мастера
public class Specialization
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Мастер и его специальности
public class Master
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<Specialization> Specializations { get; set; } = new();
}

// Категория каталога услуг и запчастей
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ItemsCount { get; set; }
}

// Фото позиции каталога
public class CatalogPhoto
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
}

// Позиция каталога: услуга или запчасть
public class CatalogItem
{
    public int Id { get; set; }
    public string ItemType { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string LeadTime { get; set; } = string.Empty;
    public int? StockQty { get; set; }
    public string CompatibleModels { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
    public List<CatalogPhoto> Photos { get; set; } = new();
    public decimal? AverageRating { get; set; }
    public List<Review> Reviews { get; set; } = new();
}

// Отзыв клиента о позиции каталога или заявке
public class Review
{
    public int Id { get; set; }
    public int? OrderId { get; set; }
    public int UserId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int CatalogItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int? MasterId { get; set; }
    public string MasterName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string ReviewText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// Строка состава заявки: оказанная услуга или списанная запчасть
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int CatalogItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty;
    public int Quantity { get; set; }
    [JsonPropertyName("price_at_order")]
    public decimal Price { get; set; }
    public decimal Sum { get; set; }
}

// Запись истории и статуса заявки
public class OrderStatusHistory
{
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}

// Заявка на ремонт с составом и историей статусов
public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int DeviceId { get; set; }
    public string DeviceType { get; set; } = string.Empty;
    public string DeviceModel { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public int? MasterId { get; set; }
    public string MasterName { get; set; } = string.Empty;
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string Malfunction { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public decimal TotalCost { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderStatusHistory> History { get; set; } = new();
}

// Статус заявки из справочника статусов
public class Status
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
