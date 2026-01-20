using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using WF.Sample.Business.DataAccess;
using WF.Sample.Business.Model;
using TenantConfig = WF.Sample.Business.Tenant.TenantConfig;
namespace WF.Sample.Helpers
{
    /// <summary>
    /// Helper methods for tenant resolution
    /// </summary>
    public static class TenantHelper
    {
        /// <summary>
        /// Gets the tenant ID for a specific employee
        /// </summary>
        public static Guid GetTenantIdByEmployee(
            IEmployeeRepository employeeRepository,
            Guid employeeId)
        {
            return employeeRepository.GetTenantId(employeeId);
        }

        /// <summary>
        /// Formats tenant ID for use as connection string key
        /// Example: Guid("123...") → "Tenant_123..."
        /// </summary>
        public static string FormatTenantConnectionKey(Guid tenantId)
        {
            return $"Tenant_{tenantId}";
        }

        /// <summary>
        /// Formats tenant ID for use as database name
        /// Example: Guid("123...") → "WFSample_123..."
        /// Or: "CompanyA" → "WFSample_CompanyA"
        /// </summary>
        public static string FormatTenantDatabaseName(string baseDatabaseName, string tenantId)
        {
            return $"{baseDatabaseName}_{tenantId}";
        }

        public static List<TenantConfig> GetAllTenantConfig(IConfiguration configuration)
        {
            return new List<TenantConfig>
            {
                new TenantConfig
                {
                        Name = "Tenant_Tenant1",
                        ConnectionString = configuration.GetConnectionString("Tenant_Tenant1")
                },
                new TenantConfig
                {
                    Name = "Tenant_Tenant2",
                    ConnectionString = configuration.GetConnectionString("Tenant_Tenant2")
                }
            };
        }

        public static string GetCurrentTenant(HttpContext context)
        {
            string currentTenant = context.Request.Query["CurrentTenant"].FirstOrDefault();
            if (currentTenant != null)
            {
                SetTenantInCookies(context, currentTenant);
                return currentTenant;
            }
            else if (context.Request.Cookies["CurrentTenant"] != null)
            {
                return context.Request.Cookies["CurrentTenant"];
            }
            return string.Empty;
        }

        public static void SetTenantInCookies(HttpContext context, string tenant)
        {
            if (string.IsNullOrEmpty(tenant)) return;
            context.Response.Cookies.Append("CurrentTenant", tenant);
        }
    }
}
