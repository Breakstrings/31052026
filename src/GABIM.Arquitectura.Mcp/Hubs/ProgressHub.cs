using Microsoft.AspNetCore.SignalR;

namespace GABIM.Arquitectura.Mcp.Hubs
{
    public class ProgressHub : Hub
    {
        public async Task SendProgress(string message, int percentage)
        {
            await Clients.All.SendAsync("ReceiveProgress", message, percentage);
        }
    }
}
