namespace NoSQlICTinventory.Models;

public class ServiceModeOptions
{
    public bool UseMockData { get; set; }
    public bool UseMySql { get; set; } = false;
    public bool UseFirestore { get; set; } = true;
    public bool MySqlPrimary { get; set; } = false;
}




