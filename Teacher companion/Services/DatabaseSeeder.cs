using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Models;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public class DatabaseSeeder
	{
		private readonly AppDbContext _context;
		private readonly IPathService _pathService;

		public DatabaseSeeder(AppDbContext context, IPathService pathService)
		{
			_context = context;
			_pathService = pathService;
		}

		public async Task SeedAllAsync()
		{
			await SeedCurriculumAsync();
			await SeedClassroomsAsync();
			await SeedBuiltInResourcesAsync();
			await SeedBuiltInBooksAsync();
			await SeedAcademicYearAsync();
		}

		public async Task SeedClassroomsAsync()
		{
			if (await _context.Set<Classroom>().AnyAsync())
			{
				return;
			}

			var classrooms = new List<Classroom>();
			int[] grades = { 3, 4, 5 };
			string[] classNames = { "A", "B" };

			foreach (var grade in grades)
			{
				foreach (var name in classNames)
				{
					classrooms.Add(new Classroom
					{
						Grade = grade,
						Name = name
					});
				}
			}

			await _context.Set<Classroom>().AddRangeAsync(classrooms);
			await _context.SaveChangesAsync();
		}

		public async Task SeedCurriculumAsync()
		{
			if (await _context.Set<SequenceModel>().AnyAsync())
			{
				return;
			}

			var sequences = new List<SequenceModel>();

			// ==========================================
			// 3AP CURRICULUM
			// ==========================================
			sequences.Add(new SequenceModel
			{
				Level = "3AP",
				SequenceIndex = 0,
				SequenceTitle = "Family & Freinds",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Family",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Family" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Family" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Family" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Family" }
						}
					},
					new SectionModel
					{
						SectionTitle = "Freinds",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Freinds" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Freinds" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Freinds" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Freinds" }
						}
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "3AP",
				SequenceIndex = 1,
				SequenceTitle = "School",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "School objects",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "School objects" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "School objects" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "School objects" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "School objects" }
						}
					},
					new SectionModel
					{
						SectionTitle = "School Subjects",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "School Subjects" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "School Subjects" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "School Subjects" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "School Subjects" }
						}
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "3AP",
				SequenceIndex = 2,
				SequenceTitle = "Home",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Describing a house",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Describing a house" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Describing a house" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Describing a house" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Describing a house" }
						}
					},
					new SectionModel
					{
						SectionTitle = "Locating rooms in a house",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Locating rooms in a house" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Locating rooms in a house" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Locating rooms in a house" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Locating rooms in a house" }
						}
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "3AP",
				SequenceIndex = 3,
				SequenceTitle = "Playtime",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Toys",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Toys" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Toys" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Toys" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Toys" }
						}
					},
					new SectionModel
					{
						SectionTitle = "Favourite toys",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Favourite toys" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Favourite toys" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Favourite toys" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Favourite toys" }
						}
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "3AP",
				SequenceIndex = 4,
				SequenceTitle = "Pets",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Pets",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Pets" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Pets" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Pets" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Pets" }
						}
					},
					new SectionModel
					{
						SectionTitle = "Pet's body parts",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Pet's body parts" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Pet's body parts" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Pet's body parts" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Pet's body parts" }
						}
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "3AP",
				SequenceIndex = 5,
				SequenceTitle = "Birthday",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Party invitation",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Party invitation" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Party invitation" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Party invitation" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Party invitation" }
						}
					},
					new SectionModel
					{
						SectionTitle = "Party celebration",
						Sessions = new ObservableCollection<SessionModel>
						{
							new SessionModel { SessionTypeName = "I listen & repeat", SectionTitle = "Party celebration" },
							new SessionModel { SessionTypeName = "I read & discover", SectionTitle = "Party celebration" },
							new SessionModel { SessionTypeName = "I read & write", SectionTitle = "Party celebration" },
							new SessionModel { SessionTypeName = "I play roles", SectionTitle = "Party celebration" }
						}
					}
				}
			});

			// ==========================================
			// 4AP CURRICULUM
			// ==========================================
			var sessions4AP = new List<string> { "I listen & repeat", "I read & discover", "I read & enjoy", "I read & write", "I play roles" };

			sequences.Add(new SequenceModel
			{
				Level = "4AP",
				SequenceIndex = 0,
				SequenceTitle = "Family & Freinds",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Family",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Family" }))
					},
					new SectionModel
					{
						SectionTitle = "Freinds",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Freinds" }))
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "4AP",
				SequenceIndex = 1,
				SequenceTitle = "School",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "School facilities",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "School facilities" }))
					},
					new SectionModel
					{
						SectionTitle = "Mapping",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Mapping" }))
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "4AP",
				SequenceIndex = 2,
				SequenceTitle = "Funtime & Games",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Funtime",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Funtime" }))
					},
					new SectionModel
					{
						SectionTitle = "Games",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Games" }))
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "4AP",
				SequenceIndex = 3,
				SequenceTitle = "Food & Health",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Food",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Food" }))
					},
					new SectionModel
					{
						SectionTitle = "Health",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Health" }))
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "4AP",
				SequenceIndex = 4,
				SequenceTitle = "Animals",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Farm",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Farm" }))
					},
					new SectionModel
					{
						SectionTitle = "Zoo",
						Sessions = new ObservableCollection<SessionModel>(sessions4AP.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Zoo" }))
					}
				}
			});

			// ==========================================
			// 5AP CURRICULUM
			// ==========================================
			var sessions5APJobHob = new List<string> { "I Get ready", "I listen & ineract", "I listen & discover", "I read & understand", "I read & discover", "I learn & enjoy", "I learn to write", "I write" };
			var sessions5APJobHob2 = new List<string> { "I listen & ineract", "I listen & discover", "I read & understand", "I read & discover", "I learn & enjoy", "I learn to write", "I write", "I check my progress" };

			sequences.Add(new SequenceModel
			{
				Level = "5AP",
				SequenceIndex = 0,
				SequenceTitle = "Jobs and occupations & Hobbies",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Jobs and occupations",
						Sessions = new ObservableCollection<SessionModel>(sessions5APJobHob.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Jobs and occupations" }))
					},
					new SectionModel
					{
						SectionTitle = "Hobbies",
						Sessions = new ObservableCollection<SessionModel>(sessions5APJobHob2.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Hobbies" }))
					}
				}
			});

			var sessions5APGen = new List<string> { "I get ready", "I listen & interact", "I listen & discover", "I read & understand", "I read & discover", "I learn & enjoy", "I learn to write", "I write" };
			var sessions5APGen2 = new List<string> { "I listen & interact", "I listen & discover", "I read & understand", "I read & discover", "I learn & enjoy", "I learn to write", "I write", "I check my progress" };

			sequences.Add(new SequenceModel
			{
				Level = "5AP",
				SequenceIndex = 1,
				SequenceTitle = "Hometown ameneties & Directions",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Hometown ameneties",
						Sessions = new ObservableCollection<SessionModel>(sessions5APGen.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Hometown ameneties" }))
					},
					new SectionModel
					{
						SectionTitle = "Directions",
						Sessions = new ObservableCollection<SessionModel>(sessions5APGen2.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Directions" }))
					}
				}
			});

			sequences.Add(new SequenceModel
			{
				Level = "5AP",
				SequenceIndex = 2,
				SequenceTitle = "Holidays & Travelling",
				Sections = new ObservableCollection<SectionModel>
				{
					new SectionModel
					{
						SectionTitle = "Hollidays",
						Sessions = new ObservableCollection<SessionModel>(sessions5APGen.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Hollidays" }))
					},
					new SectionModel
					{
						SectionTitle = "Travelling",
						Sessions = new ObservableCollection<SessionModel>(sessions5APGen2.Select(s => new SessionModel { SessionTypeName = s, SectionTitle = "Travelling" }))
					}
				}
			});

			await _context.Set<SequenceModel>().AddRangeAsync(sequences);
			await _context.SaveChangesAsync();
		}

		public async Task SeedBuiltInResourcesAsync()
		{
			string sourceDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Resources");
			if (!Directory.Exists(sourceDir)) return;

			using var transaction = await _context.Database.BeginTransactionAsync();

			try
			{
				var allFiles = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);

				foreach (var sourceFilePath in allFiles)
				{
					string relativePathFromSource = Path.GetRelativePath(sourceDir, sourceFilePath);
					var pathParts = relativePathFromSource.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

					if (pathParts.Length < 5) continue;

					string level = pathParts[0];           // e.g., "3AP"
					string sequenceFolder = pathParts[1];   // e.g., "Family & Freinds"
					string sectionTitle = pathParts[2];     // e.g., "Family"
					string sessionTypeName = pathParts[3];  // e.g., "I listen & repeat"
					string fileName = pathParts[4];         // e.g., "audio.mp3"
					string resourceTitle = Path.GetFileNameWithoutExtension(fileName)!;

					// 1. Fetch the sequence and explicitly include its sections and sessions
					var seq = await _context.Sequences
						.Include(s => s.Sections)
							.ThenInclude(sec => sec.Sessions)
						.FirstOrDefaultAsync(s => s.Level == level && s.SequenceTitle == sequenceFolder);

					if (seq == null)
					{
						Console.WriteLine($"-> Sequence NOT FOUND: {sequenceFolder}");
						continue;
					}

					// 2. Now seq.Sections won't be null
					var sec = seq.Sections?.FirstOrDefault(s => s.SectionTitle == sectionTitle);
					if (sec == null)
					{
						Console.WriteLine($"-> Section NOT FOUND: '{sectionTitle}' (Check for spelling or trailing spaces)");
						continue;
					}

					// 3. Check if the Session exists
					var targetSession = sec.Sessions?.FirstOrDefault(s => s.SessionTypeName == sessionTypeName);
					if (targetSession == null)
					{
						Console.WriteLine($"-> Session NOT FOUND: '{sessionTypeName}'");
						continue;
					}

					string extension = Path.GetExtension(sourceFilePath).ToLowerInvariant();
					ResourceType resourceType = extension switch
					{
						".mp3" or ".wav" or ".m4a" => ResourceType.Audio,
						".png" or ".jpg" or ".jpeg" or ".webp" => ResourceType.Image,
						_ => ResourceType.TeachingCard
					};

					bool existsInDb = await _context.LessonResources
						.AnyAsync(r => r.SessionModelId == targetSession.Id && r.Title == resourceTitle && r.Type == resourceType);

					if (existsInDb) continue;

					string uniqueFileName = $"{Guid.NewGuid():N}_{fileName}";
					string destinationFullPath = Path.Combine(_pathService.ResourcesDir, uniqueFileName);

					Directory.CreateDirectory(_pathService.ResourcesDir);
					if (!File.Exists(destinationFullPath))
					{
						File.Copy(sourceFilePath, destinationFullPath, true);
					}

					string relativePath = Path.GetRelativePath(_pathService.AppDataDir, destinationFullPath);

					var lessonResource = new LessonResource
					{
						SessionModelId = targetSession.Id,
						Title = resourceTitle,
						Type = resourceType,
						ResourcePath = relativePath,
						IsBuiltIn = false
					};

					await _context.LessonResources.AddAsync(lessonResource);
				}

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
			}
			catch
			{
				await transaction.RollbackAsync();
				throw;
			}
		}

		public async Task SeedBuiltInBooksAsync()
		{
			string sourceDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Books");
			if (!Directory.Exists(sourceDir)) return;

			try
			{
				var allFiles = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);

				foreach (var sourceFilePath in allFiles)
				{
					string relativePathFromSource = Path.GetRelativePath(sourceDir, sourceFilePath);
					var pathParts = relativePathFromSource.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

					if (pathParts.Length < 2) continue;

					string gradeLevel = pathParts[0];
					string fileName = pathParts[1];
					string bookTitle = Path.GetFileNameWithoutExtension(fileName)!;

					bool bookExists = await _context.Set<SchoolBookModel>()
						.AnyAsync(b => b.GradeLevel == gradeLevel && b.Title == bookTitle);

					if (bookExists) continue;

					// Use PathService directly to get the proper internal destination path (matching ViewModel expectations)
					string destinationFullPath = _pathService.GetInternalAssetPath(AssetCategory.Book, fileName);
					string? destinationDir = Path.GetDirectoryName(destinationFullPath);

					if (!string.IsNullOrEmpty(destinationDir) && !Directory.Exists(destinationDir))
					{
						Directory.CreateDirectory(destinationDir);
					}

					if (!File.Exists(destinationFullPath))
					{
						File.Copy(sourceFilePath, destinationFullPath, true);
					}

					// Store the absolute/managed path directly just like imported books do, 
					// ensuring the ViewModel finds it immediately without relative path mismatch issues.
					var bookRecord = new SchoolBookModel
					{
						GradeLevel = gradeLevel,
						Title = bookTitle,
						FilePath = destinationFullPath,
						IsBundled = true,
						LastPageRead = 1,
						DateAdded = DateTime.UtcNow
					};

					await _context.Set<SchoolBookModel>().AddAsync(bookRecord);
				}

				await _context.SaveChangesAsync();
			}
			catch
			{
				throw;
			}
		}

		public async Task SeedAcademicYearAsync()
		{
			if (await _context.Set<AcademicYearSetting>().AnyAsync())
			{
				return;
			}

			var academicYear = new AcademicYearSetting
			{
				SchoolStartDate = new DateTime(2026, 9, 21),
				SchoolEndDate = new DateTime(2027, 5, 30),
				IsActive = true,
				VacationPeriods = new List<VacationPeriod>
				{
					new VacationPeriod
					{
						Name = "Autumn Break",
						StartDate = new DateTime(2026, 10, 29),
						EndDate = new DateTime(2026, 11, 3)
					},
					new VacationPeriod
					{
						Name = "Winter Break",
						StartDate = new DateTime(2026, 12, 17),
						EndDate = new DateTime(2027, 1, 3)
					},
					new VacationPeriod
					{
						Name = "Spring Break",
						StartDate = new DateTime(2027, 3, 25),
						EndDate = new DateTime(2027, 4, 11)
					}
				}
			};

			await _context.Set<AcademicYearSetting>().AddAsync(academicYear);
			await _context.SaveChangesAsync();
		}
	}
}