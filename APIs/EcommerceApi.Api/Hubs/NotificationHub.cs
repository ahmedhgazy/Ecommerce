using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace EcommerceApi.Api.Hubs
{
    public class NotificationHub : Hub
    {
        // Methods called by the client (if any)
        
        public async Task MarkAsRead(int notificationId)
        {
           
        }
    }
}
