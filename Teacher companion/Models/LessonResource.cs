using Avalonia.Media.Imaging;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Text.Json.Serialization;

namespace Teacher_companion.Models
{
	public enum ResourceType
	{
		TeachingCard,
		Worksheet,
		Image,
		Audio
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
		/// Stores relative path in DB (e.g. "Assets/Audios/3AP_Seq1_Song.mp3")
		/// </summary>
		[Required]
		[MaxLength(500)]
		public string ResourcePath { get; set; } = string.Empty;

		[MaxLength(100)]
		public string? Title { get; set; }

		// Foreign Key tracking back directly to the Session Primary Key ID
		[Required]
		public int SessionModelId { get; set; }

		// Inverse navigation property back to Session Parent
		[ForeignKey(nameof(SessionModelId))]
		[JsonIgnore]
		public virtual SessionModel? Session { get; set; }

		/// <summary>
		/// Ignored by EF Core / Database. Dynamically resolves the absolute system path.
		/// </summary>
		[NotMapped]
		public string FullPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ResourcePath);

		/// <summary>
		/// Ignored by EF Core / Database. Decodes the image bitmap dynamically for UI thumbnail rendering.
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
						return new Bitmap(FullPath);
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