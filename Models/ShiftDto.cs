namespace fyp2.Models;

public class ShiftDto
{
    public int ProviderId { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public string Days { get; set; } = "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";
    public string? Label { get; set; }
}
