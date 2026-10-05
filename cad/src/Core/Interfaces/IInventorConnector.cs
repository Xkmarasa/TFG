namespace InventorDrawingAutomation.Core.Interfaces;

public interface IInventorConnector
{
    void StartInventor(bool visible, Action<string>? log = null);
    void CloseInventor();
}