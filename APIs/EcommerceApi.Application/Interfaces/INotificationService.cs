using System.Collections.Generic;
using System.Threading.Tasks;
using EcommerceApi.Domain.Entities;

namespace EcommerceApi.Application.Interfaces
{
    public interface INotificationService
    {
        Task NotifyAsync(string title, string message, string type = "info", string? relatedEntityId = null, string? relatedEntityType = null);
        Task<List<Notification>> GetUserNotificationsAsync(int take = 50);
        Task MarkAsReadAsync(int id);
        Task MarkAllAsReadAsync();
    }
}
