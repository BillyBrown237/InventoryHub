using Microsoft.AspNetCore.SignalR;

public class ChatMessage
{
    public required string Content { get; set; }
    public DateTime Timestamp { get; set; }
    public required string User {get; set;}
}

namespace backend.Hubs
{

    
    public class ChatHub : Hub
    {
        public async Task SendMessage(ChatMessage message)
        {
            message.Timestamp = DateTime.UtcNow;
            await Clients.All.SendAsync("ReceiveMessage", message);
        }
    }
}

