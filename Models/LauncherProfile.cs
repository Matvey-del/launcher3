namespace DoomsLauncher.Models
{
    public class LauncherProfile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string MinecraftVersion { get; set; }
        public string LoaderVersion { get; set; }
        public string FabricVersionId { get; set; }
        public string GameDirectory { get; set; }
        public string JavaPath { get; set; }
        public int RamMb { get; set; }
        public bool IsFabric { get; set; }
    }
}
