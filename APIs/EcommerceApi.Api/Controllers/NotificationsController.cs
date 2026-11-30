using Microsoft.AspNetCore.Mvc;
using EcommerceApi.Application.Interfaces;

namespace EcommerceApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications([FromQuery] int take = 50)
        {
            var notifications = await _notificationService.GetUserNotificationsAsync(take);
            return Ok(new { success = true, data = notifications });
        }

        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            await _notificationService.MarkAsReadAsync(id);
            return Ok(new { success = true });
        }

        [HttpPut("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            await _notificationService.MarkAllAsReadAsync();
            return Ok(new { success = true });
        }

        // Test endpoint to trigger a notification
        [HttpPost("test")]
        public async Task<IActionResult> TestNotification([FromBody] TestNotificationRequest? request)
        {
            await _notificationService.NotifyAsync(request?.Title ?? "", request?.Message ?? "",
                request?.Type ?? "info");
            return Ok(new { success = true });
        }
    }

    public class TestNotificationRequest
    {
        public string? Title { get; set; }
        public string? Message { get; set; }
        public string? Type { get; set; }
    }
}
