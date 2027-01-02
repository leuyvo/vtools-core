namespace VToolsV4.RebarShopDrawing.Ports;

public interface IRebarShopDrawingSettingsStore
{
    T Load<T>() where T : new();
    void Save<T>(T settings);
}
