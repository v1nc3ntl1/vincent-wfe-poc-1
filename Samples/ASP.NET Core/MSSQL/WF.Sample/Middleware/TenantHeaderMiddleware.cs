// WF.Sample/Middleware/TenantHeaderMiddleware.cs
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using WF.Sample.Helpers;

namespace WF.Sample.Middleware
{
    public class TenantHeaderMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantHeaderMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Check if the header is already present
            string tenantId = null;
            
            // If header is already present, log it
            if (context.Request.Headers.ContainsKey("Workflow-Api-Tenant-ID"))
            {
                tenantId = context.Request.Headers["Workflow-Api-Tenant-ID"].FirstOrDefault();
                System.Diagnostics.Debug.WriteLine($"[TenantMiddleware] Tenant from header: {tenantId}");
            }
            else
            {
                // 1. Try to get from query string
                tenantId = context.Request.Query["CurrentTenant"].FirstOrDefault();

                // 2. Try to get from form data (for POST requests)
                if (string.IsNullOrEmpty(tenantId) && 
                    context.Request.HasFormContentType &&
                    context.Request.Form.ContainsKey("CurrentTenant"))
                {
                    tenantId = context.Request.Form["CurrentTenant"].FirstOrDefault();
                }

                // 3. Try to get from cookie
                if (string.IsNullOrEmpty(tenantId))
                {
                    tenantId = context.Request.Cookies["CurrentTenant"];
                }

                // 4. Try to get from TenantHelper
                if (string.IsNullOrEmpty(tenantId))
                {
                    tenantId = TenantHelper.GetCurrentTenant(context);
                }

                // 5. Default tenant
                if (string.IsNullOrEmpty(tenantId))
                {
                    tenantId = "Tenant_Tenant1";
                }

                // Add the header
                context.Request.Headers["Workflow-Api-Tenant-ID"] = tenantId;
                System.Diagnostics.Debug.WriteLine($"[TenantMiddleware] Set tenant header to: {tenantId}");
            }

            System.Diagnostics.Debug.WriteLine($"[TenantMiddleware] Request Path: {context.Request.Path}, Tenant: {tenantId}");

            await _next(context);
        }
    }
}