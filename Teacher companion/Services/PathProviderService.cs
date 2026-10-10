public interface IPathProvider
{
	// ==========================================
	// 1. Directory Roots
	// ==========================================
	string AppDataDirectory { get; }      // LocalAppData/TeacherMate
	string TempCacheDirectory { get; }    // LocalAppData/TeacherMate/Cache
	string UserExportsDirectory { get; }  // Documents or Custom Export Path

	// ==========================================
	// 2. Read-Only Assets
	// ==========================================
	string GetLlmModelPath(string modelFileName = "smollm.gguf");

	// ==========================================
	// 3. System & App Storage Paths
	// ==========================================
	string GetLicenseFilePath();
	string GetAutoBackupFilePath();
	string GetResourcesSaveFilePath();
	string GetImportedMediaFilePath(string fileName);

	// ==========================================
	// 4. Temporary / Hidden Preview Cache
	// ==========================================
	string GetPreviewPdfPath(string previewId);
	void ClearPreviewCache();

	// ==========================================
	// 5. User Deliverables (Exports)
	// ==========================================
	string GetPdfExportPath(string fileName);
	string GetDatabaseBackupExportPath(string fileName);
	string GetMediaExportPath(string fileName);

	// ==========================================
	// Lifecycle Setup
	// ==========================================
	void EnsureDirectoriesExist();
}