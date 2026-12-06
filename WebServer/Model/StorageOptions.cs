using System.ComponentModel.DataAnnotations;

namespace WebServer.Model
{
    public sealed class StorageOptions
    {
        public const string SECTION_NAME = "Storage";

        public string DatabaseType { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string AvatarDir { get; set; } = string.Empty;
    }
}