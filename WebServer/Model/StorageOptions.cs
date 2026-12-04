using System.ComponentModel.DataAnnotations;

namespace WebServer.Model
{
    public sealed class StorageOptions
    {
        public const string SECTION_NAME = "Storage";

        [Required(AllowEmptyStrings = false)]
        public string AvatarDir { get; set; } = string.Empty;
    }
}