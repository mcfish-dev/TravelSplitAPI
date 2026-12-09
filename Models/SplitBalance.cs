namespace TravelSplitAPI.Models
{
    public class SplitBalance
    {
        public int ParticipantId { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Balance { get; set; }
    }
}