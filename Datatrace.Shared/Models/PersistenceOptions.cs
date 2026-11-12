namespace Datatrace.Shared.Models
{
    /// <summary>
    /// Mapea la sección PersistenceSettings de appsettings.json (Patrón Options).
    /// </summary>
    public class PersistenceOptions
    {
        // Puede tomar los valores "Disconnected" o "Connected"
        public string DefaultMode { get; set; } = "Disconnected";
    }
}