using BaseCore.LogService.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BaseCore.LogService
{
    public interface ILogActionService
    {
        Task<ICollection<LogAction>> GetAllListAsync();
        Task CreateLog(LogAction logAction);
        Task CreateAsync(LogAction logAction);
    }

    public class LogActionService : ILogActionService
    {
        private static readonly List<LogAction> Logs = new List<LogAction>();
        private static readonly object SyncRoot = new object();

        public Task<ICollection<LogAction>> GetAllListAsync()
        {
            ICollection<LogAction> logs;
            lock (SyncRoot)
            {
                logs = Logs.ToList();
            }

            return Task.FromResult(logs);
        }

        public async Task CreateLog(LogAction logAction)
        {
            await CreateAsync(logAction);
        }

        public Task CreateAsync(LogAction logAction)
        {
            logAction.Id = string.IsNullOrWhiteSpace(logAction.Id) ? Guid.NewGuid().ToString("N") : logAction.Id;
            logAction.CreatedDateTime = logAction.CreatedDateTime == default ? DateTime.UtcNow : logAction.CreatedDateTime;

            lock (SyncRoot)
            {
                Logs.Add(logAction);
            }

            return Task.CompletedTask;
        }
    }
}
