using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WF.Sample.Business.DataAccess;

namespace WF.Sample.MsSql.Implementation
{
    public class SchemeActionMappingRepository : ISchemeActionMappingRepository
    {
        private readonly SampleContext _sampleContext;

        public SchemeActionMappingRepository(SampleContext sampleContext)
        {
            _sampleContext = sampleContext;
        }

        public async Task<List<string>> GetActionNamesBySchemeCodeAsync(string schemeCode)
        {
            return await (from mapping in _sampleContext.SchemeActionMappings
                         where mapping.SchemeCode == schemeCode && mapping.IsEnabled
                         orderby mapping.ActionName
                         select mapping.ActionName).ToListAsync();
        }

        public async Task<Dictionary<string, List<string>>> GetAllSchemeMappingsAsync()
        {
            var mappings = await (from mapping in _sampleContext.SchemeActionMappings
                                 where mapping.IsEnabled
                                 orderby mapping.SchemeCode, mapping.ActionName
                                 select new { mapping.SchemeCode, mapping.ActionName }).ToListAsync();

            var result = mappings
                .GroupBy(m => m.SchemeCode)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => x.ActionName).ToList()
                );

            return result;
        }

        public async Task<List<Domain.SchemeActionMapping>> GetAllMappingsAsync()
        {
            var mappings = await (from mapping in _sampleContext.SchemeActionMappings
                                 orderby mapping.SchemeCode, mapping.ActionName
                                 select mapping).ToListAsync();

            // Map from EF entity to Domain entity
            return mappings.Select(m => new Domain.SchemeActionMapping
            {
                Id = m.Id,
                SchemeCode = m.SchemeCode,
                ActionName = m.ActionName,
                IsEnabled = m.IsEnabled,
                CreatedDate = m.CreatedDate,
                ModifiedDate = m.ModifiedDate
            }).ToList();
        }

        public async Task UpsertMappingAsync(string schemeCode, string actionName, bool isEnabled)
        {
            var existing = await _sampleContext.SchemeActionMappings
                .FirstOrDefaultAsync(m => m.SchemeCode == schemeCode && m.ActionName == actionName);

            if (existing != null)
            {
                // Update existing
                existing.IsEnabled = isEnabled;
                existing.ModifiedDate = DateTime.Now;
            }
            else
            {
                // Insert new
                _sampleContext.SchemeActionMappings.Add(new SchemeActionMapping
                {
                    Id = Guid.NewGuid(),
                    SchemeCode = schemeCode,
                    ActionName = actionName,
                    IsEnabled = isEnabled,
                    CreatedDate = DateTime.Now
                });
            }

            await _sampleContext.SaveChangesAsync();
        }

        public async Task DeleteMappingAsync(string schemeCode, string actionName)
        {
            var mapping = await _sampleContext.SchemeActionMappings
                .FirstOrDefaultAsync(m => m.SchemeCode == schemeCode && m.ActionName == actionName);

            if (mapping != null)
            {
                _sampleContext.SchemeActionMappings.Remove(mapping);
                await _sampleContext.SaveChangesAsync();
            }
        }

        public async Task BulkInsertMappingsAsync(string schemeCode, List<string> actionNames)
        {
            using (var transaction = await _sampleContext.Database.BeginTransactionAsync())
            {
                try
                {
                    // Delete existing mappings for this scheme
                    var existingMappings = _sampleContext.SchemeActionMappings
                        .Where(m => m.SchemeCode == schemeCode);
                    _sampleContext.SchemeActionMappings.RemoveRange(existingMappings);

                    // Insert new mappings
                    if (actionNames != null && actionNames.Any())
                    {
                        var newMappings = actionNames.Select(actionName => new SchemeActionMapping
                        {
                            Id = Guid.NewGuid(),
                            SchemeCode = schemeCode,
                            ActionName = actionName,
                            IsEnabled = true,
                            CreatedDate = DateTime.Now
                        }).ToList();

                        await _sampleContext.SchemeActionMappings.AddRangeAsync(newMappings);
                    }

                    await _sampleContext.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
        }
    }
}
