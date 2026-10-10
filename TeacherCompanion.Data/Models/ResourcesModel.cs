using Avalonia.Media.Imaging;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using TeacherCompanion.Models;

namespace TeacherCompanion.Models
{
    [Table("SchoolBooks")]
    public class SchoolBookModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        // e.g., "3AP", "4AP", "5AP", or "Custom"
        [Required]
        public string GradeLevel { get; set; } = string.Empty;

        // Absolute or relative local path to the PDF file
        [Required]
        public string FilePath { get; set; } = string.Empty;

        // True for bundled official books, false for user-imported books
        public bool IsBundled { get; set; } = false;

        // To remember the teacher's last read position
        public int LastPageRead { get; set; } = 1;

        public DateTime DateAdded { get; set; } = DateTime.UtcNow;
	}

	[Table("LessonResources")]
	public class LessonResource
	{
		[Key]
		[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
		public int Id { get; set; }

		[Required]
		public ResourceType Type { get; set; }

		/// <summary>
		/// Relative path stored in DB (e.g., "Assets/LessonResources/file.png" or "Media/file.png")
		/// </summary>
		[Required]
		[MaxLength(500)]
		public string ResourcePath { get; set; } = string.Empty;

		[MaxLength(100)]
		public string? Title { get; set; }

		/// <summary>
		/// Nullable flag marking built-in/shipped app assets.
		/// True = App Installation Directory (Program Files - Read-Only)
		/// False or null = User Data Directory (AppData - Read-Write)
		/// </summary>
		public bool? IsBuiltIn { get; set; }

		// Foreign Key tracking back directly to the Session Primary Key ID
		[Required]
		public int SessionModelId { get; set; }

		// Inverse navigation property back to Session Parent
		[ForeignKey(nameof(SessionModelId))]
		[JsonIgnore]
		public virtual SessionModel? Session { get; set; }

		/// <summary>
		/// Ignored by EF Core. Dynamically resolves the absolute system path based on IsBuiltIn.
		/// </summary>
		[NotMapped]
		public string FullPath
		{
			get
			{
				if (string.IsNullOrWhiteSpace(ResourcePath))
					return string.Empty;

				if (IsBuiltIn == true)
				{
					// Look in installed application directory
					return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ResourcePath);
				}

				// Look in AppData for user-imported assets
				string appDataDir = Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherMate"
				);

				return Path.Combine(appDataDir, ResourcePath);
			}
		}

		/// <summary>
		/// Ignored by EF Core. Decodes bitmap via a memory stream to prevent locking the file on disk.
		/// </summary>
		[NotMapped]
		public Bitmap? ImageBitmap
		{
			get
			{
				if (!string.IsNullOrEmpty(FullPath) && File.Exists(FullPath))
				{
					try
					{
						// Safely open read stream to avoid locking bitmap file on disk
						using var stream = File.OpenRead(FullPath);
						return new Bitmap(stream);
					}
					catch
					{
						return null;
					}
				}
				return null;
			}
		}
	}
}
