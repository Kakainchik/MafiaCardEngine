namespace WebServer.Model.User
{
    public class GuestEntity
    {
        public long Id { get; set; }
        public string Username { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
    }
}