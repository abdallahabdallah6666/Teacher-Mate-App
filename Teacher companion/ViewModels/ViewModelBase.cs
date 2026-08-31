using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Threading.Tasks;
using Teacher_companion.Data;

namespace Teacher_companion.ViewModels
{
    public class ViewModelBase : ObservableObject
    {
        // ==========================================
        // EXISTING METHODS (Kept for backwards compatibility)
        // Zero changes needed in child ViewModels calling these!
        // ==========================================

        protected async Task RunDbAsync(Action<AppDbContext> dbAction)
        {
            await Task.Run(() =>
            {
                using var db = new AppDbContext();
                dbAction(db);
            });
        }

        protected async Task<T> RunDbAsync<T>(Func<AppDbContext, T> dbFunc)
        {
            return await Task.Run(() =>
            {
                using var db = new AppDbContext();
                return dbFunc(db);
            });
        }

        // ==========================================
        // NEW OPTIONAL OVERLOADS (For native EF Core async calls)
        // Use these when writing new features or refactoring later.
        // ==========================================

        protected async Task RunDbAsync(Func<AppDbContext, Task> dbAction)
        {
            await using var db = new AppDbContext();
            await dbAction(db);
        }

        protected async Task<T> RunDbAsync<T>(Func<AppDbContext, Task<T>> dbFunc)
        {
            await using var db = new AppDbContext();
            return await dbFunc(db);
        }
    }
}