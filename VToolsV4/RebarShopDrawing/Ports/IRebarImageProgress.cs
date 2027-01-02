namespace VToolsV4.RebarShopDrawing.Ports;

public interface IRebarImageProgress
{
    bool IsCancelled { get; }
    void UpdateProgress(int value, string status);
    void ProcessPendingCancellation();
}
