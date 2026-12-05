namespace Dr.NutrizioNino.Api.Models;

public partial class Food : ISyncTracked
{
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
}
