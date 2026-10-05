using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Interfaces;

public interface IComponentClassifier
{
    ComponentType Classify(InventorComponentInfo component);
}