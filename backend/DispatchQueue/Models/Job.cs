namespace DispatchQueue.Models
{
    public class Job
    {
        public string Id { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string? OwnerId { get; set; }

        public Dispatcher? Owner { get; set; }
    }
}
