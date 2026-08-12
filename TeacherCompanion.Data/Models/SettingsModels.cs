// File: SettingsModels.cs

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TeacherCompanion.Models
{
    #region Enums

    public enum AvatarType
    {
        Avatar1,
        Avatar2,
        Avatar3,
        Avatar4,
        Avatar5,
        Avatar6
    }

    public enum AppLanguage
    {
        English,
        French,
        Arabic
    }

    public enum AppTheme
    {
        System,
        Light,
        Dark
    }

    public enum ColorStyle
    {
        Blue,
        Teal,
        Purple,
        Green,
        Orange
    }

    public enum AppResolution
    {
        Res_1280x720,
        Res_1366x768,
        Res_1600x900,
        Res_1920x1080,
        Res_2560x1440
    }

    public enum AutoLockDuration
    {
        Never,
        Minutes_1,
        Minutes_5,
        Minutes_15,
        Minutes_30,
        Minutes_60
    }

    public enum BackupFrequency
    {
        Disabled,
        Daily,
        Weekly,
        Monthly
    }

    public enum ResourceType
    {
        TeachingCard,
        Worksheet,
        Image,
        Audio
    }

    #endregion

    #region Configuration Settings Models

    public class AccountSettingsModel
    {
        [Key]
        public int Id { get; set; }

        public AvatarType Avatar { get; set; } = AvatarType.Avatar1;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Wilaya { get; set; } = string.Empty;
        public string SelectedGrade { get; set; } = string.Empty;
        public string EncryptedApiToken { get; set; } = string.Empty;

        /// <summary>
        /// Stores the assigned schools list as a serialized JSON string in SQLite.
        /// </summary>
        public string SchoolsJson { get; set; } = "[]";

        /// <summary>
        /// UI Proxy property for binding lists of schools in Avalonia.
        /// </summary>
        [NotMapped]
        public List<string> Schools
        {
            get => string.IsNullOrWhiteSpace(SchoolsJson)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(SchoolsJson) ?? new List<string>();
            set => SchoolsJson = JsonSerializer.Serialize(value ?? new List<string>());
        }
    }

    public class GeneralSettingsModel
    {
        [Key]
        public int Id { get; set; }

        public AppLanguage Language { get; set; } = AppLanguage.English;
        public AppTheme Theme { get; set; } = AppTheme.System;
        public ColorStyle ColorStyle { get; set; } = ColorStyle.Blue;
        public int MasterAudioVolume { get; set; } = 80;
        public AppResolution Resolution { get; set; } = AppResolution.Res_1920x1080;
    }

    public class SecuritySettingsModel
    {
        [Key]
        public int Id { get; set; }

        public string EncryptedPassword { get; set; } = string.Empty;
        public AutoLockDuration AutoLockDuration { get; set; } = AutoLockDuration.Minutes_15;
    }

    public class AcademicYearSetting
    {
        [Key]
        public int Id { get; set; }

        public DateTime SchoolStartDate { get; set; } = DateTime.Today;
        public DateTime SchoolEndDate { get; set; } = DateTime.Today.AddYears(1);
        public bool IsActive { get; set; } = true;

        public List<VacationPeriod> VacationPeriods { get; set; } = new();
    }

    public class VacationPeriod
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; } = "New Break";
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime EndDate { get; set; } = DateTime.Today;

        public int AcademicYearSettingId { get; set; }

        [NotMapped]
        public DateTimeOffset? UiStartDate
        {
            get => new DateTimeOffset(StartDate);
            set => StartDate = value?.DateTime ?? DateTime.Today;
        }

        [NotMapped]
        public DateTimeOffset? UiEndDate
        {
            get => new DateTimeOffset(EndDate);
            set => EndDate = value?.DateTime ?? DateTime.Today;
        }
    }

    public class StorageSettingsModel
    {
        [Key]
        public int Id { get; set; }

        public string PdfOutputDirectory { get; set; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TeacherCompanion", "Worksheets");

        public string LocalAiModelsDirectory { get; set; } =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models");

        public string DatabaseBackupDirectory { get; set; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TeacherCompanion", "Backups");

        public BackupFrequency AutoBackupFrequency { get; set; } = BackupFrequency.Weekly;
        public DateTime? LastBackupDate { get; set; }
    }

    #endregion

    #region Data Management Domain Models

    public class Classroom
    {
        public int Id { get; set; }

        public int Grade { get; set; }

        // A - F class name
        public string Name { get; set; } = string.Empty;

        [NotMapped]
        public bool IsPlaceholder { get; set; }

        [NotMapped]
        public int PupilCount { get; set; }

        [NotMapped]
        public bool IsSelected { get; set; }

        // Navigation property
        public ICollection<PupilModel> Pupils { get; set; } = new HashSet<PupilModel>();
    }

    public partial class PupilModel : ObservableObject
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Gender { get; set; } = "";
        public DateTime BirthDate { get; set; }
        public int ClassId { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        [property: NotMapped]
        private string _attendanceStatus = "Unmarked";

        [NotMapped]
        public string StatusColor => AttendanceStatus switch
        {
            "Present" => "#10B981", // Emerald Green
            "Absent" => "#F43F5E",  // Rose Red
            _ => "#475569"          // Slate Gray (Unmarked)
        };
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

    public partial class SessionModel
    {
        [Key]
        public int Id { get; set; }

        public string SessionTypeName { get; set; } = string.Empty;
        public string SectionTitle { get; set; } = string.Empty;

        // Foreign Key tracking back to Section Parent
        public int SectionModelId { get; set; }

        // Inverse navigation property back to Section Parent
        [ForeignKey(nameof(SectionModelId))]
        [JsonIgnore]
        public virtual SectionModel? Section { get; set; }
    }

    public class SectionModel
    {
        [Key]
        public int Id { get; set; }

        public string SectionTitle { get; set; } = string.Empty;

        // Foreign Key tracking back to Sequence Parent
        public int SequenceModelId { get; set; }

        // Inverse navigation property back to Sequence Parent
        [ForeignKey(nameof(SequenceModelId))]
        [JsonIgnore]
        public virtual SequenceModel? Sequence { get; set; }

        // Navigation property to child Sessions
        public virtual ObservableCollection<SessionModel> Sessions { get; set; } = new();
    }

    public class SequenceModel
    {
        [Key]
        public int Id { get; set; }

        // Allows filtering syllabus data by grade/level (e.g., "3AP", "4AP", "5AP")
        [Required]
        public string Level { get; set; } = "3AP";

        public int SequenceIndex { get; set; }
        public string SequenceTitle { get; set; } = string.Empty;

        // Navigation property to child Sections
        public virtual ObservableCollection<SectionModel> Sections { get; set; } = new();

        public string SequenceIdText => $"Sequence {SequenceIndex + 1:D2}";
    }

    #endregion
}