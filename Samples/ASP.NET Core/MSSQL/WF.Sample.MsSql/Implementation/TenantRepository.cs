using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Linq;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Model;
using WF.Sample.MsSql.Entities;

namespace WF.Sample.MsSql.Implementation
{
    public class TenantRepository : ITenantRepository
    {
        private readonly SampleContext _context;
        private readonly IMemoryCache _cache;
        private const string CacheKeyPrefix = "TenantWorkflowScheme";

        public string ConnectionString
        {
            get
            {
                return _context.Database.GetConnectionString();
            }
        }

        public TenantRepository(SampleContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public List<TenantWorkflowSchemeModel> GetTenantWorkflowScheme()
        {
            var cacheKey = CacheKeyPrefix;

            // Check if the data is in the cache
            if (!_cache.TryGetValue(cacheKey, out List<TenantWorkflowSchemeModel> tenantWorkflowScheme))
            {
                // If not in cache, fetch from the database
                tenantWorkflowScheme = (from tws in _context.TenantWorkflowSchemes
                                        join t in _context.Tenants on tws.TenantId equals t.TenantId
                                        select Mappings.Mapper.Map<Business.Model.TenantWorkflowSchemeModel>(tws)).ToList();

                _cache.Set(cacheKey, tenantWorkflowScheme, TimeSpan.FromMinutes(30));
            }

            return tenantWorkflowScheme;
        }
    }
}