using SQLite;

namespace av_hostel.Models;

[Table("SchemaInfo")]
public class SchemaInfo
{
    [PrimaryKey]
    public int Id { get; set; } = 1;
    public int Version { get; set; }
}
