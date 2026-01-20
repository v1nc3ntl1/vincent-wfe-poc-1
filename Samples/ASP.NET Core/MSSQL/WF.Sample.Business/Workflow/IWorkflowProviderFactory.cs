using OptimaJet.Workflow.Core.Persistence;

namespace WF.Sample.Business.Workflow
{
    public interface IWorkflowProviderFactory
    {
        IWorkflowProvider CreateProvider(string connectionString);
    }
}
