using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

[Table("guide_fts")]
public class GuideDocument
{
	[Key]
	[Column("file_name")]
	public string FileName { get; set; } = string.Empty;

	[Column("key_tag")]
	public string KeyTag { get; set; } = string.Empty;

	[Column("category")]
	public string Category { get; set; } = string.Empty;

	[Column("title")]
	public string Title { get; set; } = string.Empty;

	[Column("content")]
	public string Content { get; set; } = string.Empty;
}