using Microsoft.AspNetCore.Http;
using BaseCore.LogService.Entities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace BaseCore.LogService
{
    public interface ILogErrorService
    {
        Task<ICollection<LogError>> GetAllListAsync();
        Task CreateLog(HttpContext httpContext, string message);
        Task CreateAsync(LogError logError);
    }

    public class LogErrorService : ILogErrorService
    {
        private static readonly List<LogError> Logs = new List<LogError>();
        private static readonly object SyncRoot = new object();

        public async Task CreateLog(HttpContext httpContext, string message)
        {
            var requestBody = string.Empty;
            httpContext.Request.EnableBuffering();
            using (var reader = new StreamReader(httpContext.Request.Body))
            {
                requestBody = await reader.ReadToEndAsync();
                httpContext.Request.Body.Seek(0, SeekOrigin.Begin);
            }

            var pathUrl = string.Format("{0}://{1}{2}", httpContext.Request.Scheme, httpContext.Request.Host, httpContext.Request.Path);
            var logError = new LogError
            {
                Header = $"REQUEST HttpMethod: {httpContext.Request.Method}, Path: {pathUrl}, Content-Type: {httpContext.Request.ContentType}",
                Body = requestBody,
                CreatedUser = httpContext.User.Identity?.Name,
                Message = message
            };

            await CreateAsync(logError);
        }

        public Task CreateAsync(LogError logError)
        {
            logError.Id = string.IsNullOrWhiteSpace(logError.Id) ? Guid.NewGuid().ToString("N") : logError.Id;
            logError.CreatedDateTime = logError.CreatedDateTime == default ? DateTime.UtcNow : logError.CreatedDateTime;

            lock (SyncRoot)
            {
                Logs.Add(logError);
            }

            return Task.CompletedTask;
        }

        public Task<ICollection<LogError>> GetAllListAsync()
        {
            ICollection<LogError> logs;
            lock (SyncRoot)
            {
                logs = Logs.ToList();
            }

            return Task.FromResult(logs);
        }
    }
}
