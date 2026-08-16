using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Threading.Tasks;
using Teacher_companion.Data;

namespace Teacher_companion.ViewModels
{
    public class ViewModelBase : ObservableObject
    {
        /// <summary>
        /// Executes a database operation in a background thread with a short-lived DbContext.
        /// </summary>
        protected async Task RunDbAsync(Action<AppDbContext> dbAction)
        {
            await Task.Run(() =>
            {
                using var db = new AppDbContext();
                dbAction(db);
            });
        }

        /// <summary>
        /// Executes a database query in a background thread and returns the result.
        /// </summary>
        protected async Task<T> RunDbAsync<T>(Func<AppDbContext, T> dbFunc)
        {
            return await Task.Run(() =>
            {
                using var db = new AppDbContext();
                return dbFunc(db);
            });
        }
    }
}