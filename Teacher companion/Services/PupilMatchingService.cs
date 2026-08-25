using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
    public static class PupilMatchingService
    {
        private const double MinConfidenceThreshold = 0.65; // Balanced threshold for transliterated/fuzzy matches

        #region Arabic Normalization & Transliteration

        private static readonly Dictionary<char, string> ArabicToEnglishMap = new()
        {
            {'أ', "a"}, {'إ', "a"}, {'آ', "a"}, {'ا', "a"}, {'ب', "b"}, {'ت', "t"}, {'ث', "th"},
            {'ج', "dj"}, {'ح', "h"}, {'خ', "kh"}, {'د', "d"}, {'ذ', "dh"}, {'ر', "r"}, {'ز', "z"},
            {'س', "s"}, {'ش', "ch"}, {'ص', "s"}, {'ض', "d"}, {'ط', "t"}, {'ظ', "z"}, {'ع', "a"},
            {'غ', "gh"}, {'ف', "f"}, {'ق', "g"}, {'ك', "k"}, {'ل', "l"}, {'م', "m"}, {'ن', "n"},
            {'ه', "h"}, {'و', "ou"}, {'ي', "i"}, {'ى', "a"}, {'ة', "e"}, {'ء', "a"}, {'ئ', "e"}
        };

        public static string NormalizeArabic(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            text = Regex.Replace(text, @"[\u064B-\u0652]", ""); // Strip Tashkeel (diacritics)
            text = text.Replace('أ', 'ا')
                       .Replace('إ', 'ا')
                       .Replace('آ', 'ا')
                       .Replace('ٱ', 'ا')
                       .Replace('ى', 'ا')
                       .Replace('ة', 'ه');

            return Regex.Replace(text.Trim(), @"\s+", " ");
        }

        public static string TransliterateArabicToEnglish(string arabicText)
        {
            string normalized = NormalizeArabic(arabicText).ToLowerInvariant();
            var sb = new System.Text.StringBuilder();

            foreach (char c in normalized)
            {
                if (ArabicToEnglishMap.TryGetValue(c, out var enChar))
                {
                    sb.Append(enChar);
                }
                else if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        public static string CleanLatinString(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            string cleaned = text.ToLowerInvariant().Trim();

            // Algerian French/English Phonetic Normalization
            cleaned = cleaned.Replace("gue", "g")   // Guedda -> Gdda
                             .Replace("gui", "gi")
                             .Replace("ou", "o")    // Ouezzani -> Ozzani
                             .Replace("ch", "sh")
                             .Replace("dj", "j");

            // Deduplicate doubled consonants (e.g., 'dd' -> 'd')
            cleaned = Regex.Replace(cleaned, @"(.)\1+", "$1");

            // Remove non-alphanumeric characters
            return Regex.Replace(cleaned, @"[^a-z0-9]", "");
        }

        #endregion

        #region Jaro-Winkler Similarity Algorithm

        public static double CalculateJaroWinklerSimilarity(string source, string target)
        {
            string s1 = CleanLatinString(source);
            string s2 = CleanLatinString(target);

            if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return 1.0;
            if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0.0;
            if (s1 == s2) return 1.0;

            // Handle short-name transpositions (e.g., Fars [فارس] vs Fras [فراس])
            if (s1.Length <= 4 && s2.Length <= 4 && s1.Length == s2.Length)
            {
                // If internal consonants are swapped (e.g., index 1 and 2 flipped), penalize confidence
                if (s1[0] == s2[0] && s1[^1] == s2[^1] && s1[1] != s2[1])
                {
                    return 0.50; // Force score below threshold
                }
            }

            double jaroDistance = CalculateJaroDistance(s1, s2);
            if (jaroDistance < 0.7) return jaroDistance;

            int prefixLength = 0;
            int maxPrefix = Math.Min(4, Math.Min(s1.Length, s2.Length));

            for (int i = 0; i < maxPrefix; i++)
            {
                if (s1[i] == s2[i])
                    prefixLength++;
                else
                    break;
            }

            return jaroDistance + (prefixLength * 0.1 * (1.0 - jaroDistance));
        }

        private static double CalculateJaroDistance(string s1, string s2)
        {
            int len1 = s1.Length;
            int len2 = s2.Length;

            int matchDistance = Math.Max(len1, len2) / 2 - 1;
            if (matchDistance < 0) matchDistance = 0;

            bool[] s1Matches = new bool[len1];
            bool[] s2Matches = new bool[len2];

            int matches = 0;
            int transpositions = 0;

            for (int i = 0; i < len1; i++)
            {
                int start = Math.Max(0, i - matchDistance);
                int end = Math.Min(i + matchDistance + 1, len2);

                for (int j = start; j < end; j++)
                {
                    if (s2Matches[j] || s1[i] != s2[j]) continue;

                    s1Matches[i] = true;
                    s2Matches[j] = true;
                    matches++;
                    break;
                }
            }

            if (matches == 0) return 0.0;

            int k = 0;
            for (int i = 0; i < len1; i++)
            {
                if (!s1Matches[i]) continue;
                while (!s2Matches[k]) k++;

                if (s1[i] != s2[k]) transpositions++;
                k++;
            }

            double m = matches;
            return ((m / len1) + (m / len2) + ((m - (transpositions / 2.0)) / m)) / 3.0;
        }

        #endregion

        #region Match Resolution Pipeline

        public static PupilModel? ResolveStudentMatch(
            string excelNom,
            string excelPrenom,
            DateTime? excelBirthDate,
            List<PupilModel> classRoster)
        {
            if (classRoster == null || classRoster.Count == 0) return null;

            string cleanExcelNom = NormalizeArabic(excelNom);
            string cleanExcelPrenom = NormalizeArabic(excelPrenom);

            if (string.IsNullOrEmpty(cleanExcelNom) && string.IsNullOrEmpty(cleanExcelPrenom))
                return null;

            bool HasArabicData(PupilModel p) =>
                !string.IsNullOrWhiteSpace(p.FirstName) && !string.IsNullOrWhiteSpace(p.LastName);

            var arabicCandidates = classRoster.Where(HasArabicData).ToList();

            // -------------------------------------------------------------------
            // STEP 0: Direct Exact Check (Arabic Direct Normalization)
            // -------------------------------------------------------------------
            var exactMatch = classRoster.FirstOrDefault(p =>
                (NormalizeArabic(p.LastName) == cleanExcelNom && NormalizeArabic(p.FirstName) == cleanExcelPrenom) ||
                (NormalizeArabic(p.FirstName) == cleanExcelNom && NormalizeArabic(p.LastName) == cleanExcelPrenom));

            if (exactMatch != null) return exactMatch;

            // -------------------------------------------------------------------
            // BRANCH A: Match Arabic Data First
            // -------------------------------------------------------------------
            if (arabicCandidates.Count > 0)
            {
                string transExcelNom = TransliterateArabicToEnglish(cleanExcelNom);
                string transExcelPrenom = TransliterateArabicToEnglish(cleanExcelPrenom);

                var bestArabicMatch = FindBestTransliteratedMatch(transExcelNom, transExcelPrenom, arabicCandidates, useArabicProperties: true);
                if (bestArabicMatch != null) return bestArabicMatch;
            }

            // -------------------------------------------------------------------
            // BRANCH B: Fallback (Missing Arabic / Latin Roster Candidates)
            // -------------------------------------------------------------------
            var nonArabicCandidates = classRoster.Where(p => !HasArabicData(p)).ToList();
            IEnumerable<PupilModel> fallbackPool = nonArabicCandidates.Count > 0 ? nonArabicCandidates : classRoster;

            // B1: Filter by Birth Date anchor if available
            if (excelBirthDate.HasValue)
            {
                var birthDateMatches = fallbackPool
                    .Where(p => p.BirthDate.Date == excelBirthDate.Value.Date)
                    .ToList();

                if (birthDateMatches.Count == 1)
                {
                    return birthDateMatches[0];
                }
                else if (birthDateMatches.Count > 1)
                {
                    fallbackPool = birthDateMatches;
                }
            }

            // B2: Transliterated Full-Name Fuzzy Match on Fallback Pool
            string fallbackExcelNom = TransliterateArabicToEnglish(cleanExcelNom);
            string fallbackExcelPrenom = TransliterateArabicToEnglish(cleanExcelPrenom);

            return FindBestTransliteratedMatch(fallbackExcelNom, fallbackExcelPrenom, fallbackPool.ToList(), useArabicProperties: false);
        }

        private static PupilModel? FindBestTransliteratedMatch(
            string transExcelNom,
            string transExcelPrenom,
            List<PupilModel> candidates,
            bool useArabicProperties)
        {
            PupilModel? bestMatch = null;
            double highestScore = 0;

            foreach (var pupil in candidates)
            {
                string dbNom = useArabicProperties ? TransliterateArabicToEnglish(pupil.LastName) : pupil.LastName;
                string dbPrenom = useArabicProperties ? TransliterateArabicToEnglish(pupil.FirstName) : pupil.FirstName;

                // Score both standard order (Nom + Prenom) and swapped order (Prenom + Nom)
                double scoreStandard = (CalculateJaroWinklerSimilarity(dbNom, transExcelNom) + CalculateJaroWinklerSimilarity(dbPrenom, transExcelPrenom)) / 2.0;
                double scoreSwapped = (CalculateJaroWinklerSimilarity(dbNom, transExcelPrenom) + CalculateJaroWinklerSimilarity(dbPrenom, transExcelNom)) / 2.0;

                double maxScore = Math.Max(scoreStandard, scoreSwapped);

                if (maxScore > highestScore && maxScore >= MinConfidenceThreshold)
                {
                    highestScore = maxScore;
                    bestMatch = pupil;
                }
            }

            return bestMatch;
        }

        #endregion
    }
}