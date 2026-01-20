using OptimaJet.Workflow.Core.Persistence;
using OptimaJet.Workflow.DbPersistence;
using WF.Sample.Business.Workflow;

namespace WF.Sample.MsSql.Implementation
{
    public class WorkflowProviderFactory : IWorkflowProviderFactory
    {
        public IWorkflowProvider CreateProvider(string connectionString)
        {
            return new MSSQLProvider(connectionString);
        }
    }
}
