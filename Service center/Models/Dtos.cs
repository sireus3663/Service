using System;
using System.Collections.Generic;

namespace Service_center.Client.Models;

// Данные учётной записи пользователя
public class UserDto
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role {  get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } 
}

// Устройство улиента, принимание в ремонт
public class DeviceDto
{
    public int Id { get; set; }
    public int UserId {  get; set; }
    public string DeviceType { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
}

// Котегория каталога услуг и запчастей
public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

// Позиция каталога: услуги или запчасть
public class CatalogItemDto
{
    public int Id { get; set; }
    public string Article { get; set; } = string.Empty;
    public string ItemType {  get; set; } = string.Empty;  
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string LeadTime { get; set; } = string.Empty;
    public int? StockQty { get; set; }
    public string PhotoUrl {  get; set; } = string.Empty;
    public decimal? AvgRating { get; set; }
    public List<string> CompatibleModels { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
}

// Отзыв клиента о позиции котолога или заявке
public class ReviewDto
{
    public int Id { get; set; }
    public int? OrderId { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int ItemId { get; set; }
    public string ItemName {  get; set; } = string.Empty;
    public int? MasterId { get; set; }
    public string MasterName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// Строка состава заявки: оказанная услуга, или списання запчасть
public class OrderItemDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}

// Запись истории смены статуса заявки
public class OrderStatusHistoryDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}

// Заявка на ремонт с составом и историей статусов
public class OrderDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int DeviceId { get; set; }
    public string DeviceTitle { get; set; } = string.Empty;
    public int? MasterId { get; set; }
    public string MasterName { get; set; } = string.Empty;
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string Malfunction { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public decimal TotalCost { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public List<OrderStatusHistoryDto> History { get; set; } = new();
}

//Статус заявки из справочника статусов.
public class StatusDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}