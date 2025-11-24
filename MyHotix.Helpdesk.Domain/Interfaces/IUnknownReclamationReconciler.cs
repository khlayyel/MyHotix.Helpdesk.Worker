namespace MyHotix.Helpdesk.Domain.Interfaces;

public interface IUnknownReclamationReconciler
{
    Task<int> ReconcileAsync(CancellationToken cancellationToken);
}

