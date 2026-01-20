using System;
using System.Collections.Generic;
using System.Text;
using WF.Sample.Business.Model;

namespace WF.Sample.Business.DataAccess
{
    public interface ITenantRepository
    {
        string ConnectionString { get; }
        List<TenantWorkflowSchemeModel> GetTenantWorkflowScheme();  
    }
}
