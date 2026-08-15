using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;

namespace TeacherCompanion.Services
{
    public interface IActivityDataService
    {
        // Media Queries (Images & Audio)
        Task<List<MediaSupportModel>> GetMediaForSectionAsync(int sectionId, MediaType? type = null);
        Task<MediaSupportModel?> GetRandomMediaForSectionAsync(int sectionId, MediaType type);
        Task<(MediaSupportModel? Target, MediaSupportModel? Distractor)> GetTwoRandomImagesForSectionAsync(int sectionId);

        // Word Dictionary Queries
        Task<List<WordDictionaryModel>> GetWordsForSectionAsync(int sectionId);
        Task<List<WordDictionaryModel>> GetWordsForLevelAsync(string level);
        Task<WordDictionaryModel?> GetRandomWordForSectionAsync(int sectionId);
        Task<List<WordDictionaryModel>> GetRandomWordsForSectionAsync(int sectionId, int count);
    }

    public class ActivityDataService : IActivityDataService
    {
        private static readonly Random _random = new();

        #region --- MEDIA QUERIES (Images & Audio) ---

        /// <summary>
        /// Fetches all media assets linked to a specific Section using a short-lived DbContext.
        /// </summary>
        public async Task<List<MediaSupportModel>> GetMediaForSectionAsync(int sectionId, MediaType? type = null)
        {
            await using var db = new AppDbContext();

            var query = db.MediaSupports
                          .AsNoTracking()
                          .Where(m => m.SectionModelId == sectionId);

            if (type.HasValue)
            {
                query = query.Where(m => m.Type == type.Value);
            }

            return await query.ToListAsync();
        }

        /// <summary>
        /// Gets a single random image or audio file linked to the selected Section.
        /// </summary>
        public async Task<MediaSupportModel?> GetRandomMediaForSectionAsync(int sectionId, MediaType type)
        {
            var items = await GetMediaForSectionAsync(sectionId, type);
            if (!items.Any()) return null;

            return items[_random.Next(items.Count)];
        }

        /// <summary>
        /// Specifically for 2-option games (like Activity 01 "Where is the Sound?").
        /// Returns 1 correct target image and 1 distractor image.
        /// </summary>
        public async Task<(MediaSupportModel? Target, MediaSupportModel? Distractor)> GetTwoRandomImagesForSectionAsync(int sectionId)
        {
            var images = await GetMediaForSectionAsync(sectionId, MediaType.Image);

            if (images.Count < 2)
            {
                // Fallback: If current section doesn't have 2 images, grab distractors from global pool
                await using var db = new AppDbContext();
                var globalImages = await db.MediaSupports
                                           .AsNoTracking()
                                           .Where(m => m.Type == MediaType.Image)
                                           .ToListAsync();

                if (!images.Any() && !globalImages.Any()) return (null, null);

                var target = images.FirstOrDefault() ?? globalImages[_random.Next(globalImages.Count)];
                var distractorPool = globalImages.Where(m => m.Id != target.Id).ToList();
                var distractor = distractorPool.Any() ? distractorPool[_random.Next(distractorPool.Count)] : null;

                return (target, distractor);
            }

            // Pick 2 distinct random images from section
            int targetIdx = _random.Next(images.Count);
            int distractorIdx;
            do
            {
                distractorIdx = _random.Next(images.Count);
            } while (distractorIdx == targetIdx);

            return (images[targetIdx], images[distractorIdx]);
        }

        #endregion

        #region --- DICTIONARY QUERIES (Words) ---

        /// <summary>
        /// Gets all dictionary words linked directly to a Section.
        /// </summary>
        public async Task<List<WordDictionaryModel>> GetWordsForSectionAsync(int sectionId)
        {
            await using var db = new AppDbContext();

            return await db.WordDictionaries
                           .AsNoTracking()
                           .Where(w => w.SectionModelId == sectionId)
                           .ToListAsync();
        }

        /// <summary>
        /// Gets dictionary words matching a grade level (3AP, 4AP, 5AP).
        /// </summary>
        public async Task<List<WordDictionaryModel>> GetWordsForLevelAsync(string level)
        {
            await using var db = new AppDbContext();

            return await db.WordDictionaries
                           .AsNoTracking()
                           .Where(w => w.Level == level)
                           .ToListAsync();
        }

        /// <summary>
        /// Gets 1 random word for the given section.
        /// </summary>
        public async Task<WordDictionaryModel?> GetRandomWordForSectionAsync(int sectionId)
        {
            var words = await GetWordsForSectionAsync(sectionId);
            if (!words.Any()) return null;

            return words[_random.Next(words.Count)];
        }

        /// <summary>
        /// Gets N random words for activities like spelling, unscramble, or word grids.
        /// </summary>
        public async Task<List<WordDictionaryModel>> GetRandomWordsForSectionAsync(int sectionId, int count)
        {
            var words = await GetWordsForSectionAsync(sectionId);

            // Fallback to level if section words are insufficient
            if (words.Count < count)
            {
                await using var db = new AppDbContext();
                words = await db.WordDictionaries
                                .AsNoTracking()
                                .Take(100)
                                .ToListAsync();
            }

            return words.OrderBy(_ => _random.Next()).Take(count).ToList();
        }

        #endregion
    }
}