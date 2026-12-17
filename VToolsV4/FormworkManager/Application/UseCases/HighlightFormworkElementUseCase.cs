// Project: vtools-core
// Component: Formwork Manager
// Purpose: Highlights a formwork element with a valid ID through the Revit gateway.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Threading.Tasks;
using VToolsV4.FormworkManager.Application.Ports;

namespace VToolsV4.FormworkManager.Application.UseCases
{
    public sealed class HighlightFormworkElementUseCase(IFormworkGateway gateway)
    {
        public Task ExecuteAsync(long elementId)
        {
            return elementId <= 0
                ? Task.CompletedTask
                : gateway.HighlightElementAsync(elementId);
        }
    }
}
