// Project: vtools-core
// Component: Formwork Manager
// Purpose: Creates the Formwork Manager window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.Core.Services;
using VToolsV4.FormworkManager.Application.Ports;
using VToolsV4.FormworkManager.Application.UseCases;
using VToolsV4.FormworkManager.Infrastructure;
using VToolsV4.FormworkManager.ViewModels;
using VToolsV4.FormworkManager.Views;

namespace VToolsV4.FormworkManager.Composition
{
    public static class FormworkManagerFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IFormworkGateway gateway = new FormworkRevitGateway(
                revitContext,
                new CacheService()
            );

            var highlightElementUseCase = new HighlightFormworkElementUseCase(gateway);
            var viewModel = new FormworkManagerViewModel(gateway, highlightElementUseCase);

            return new FormworkManagerView(viewModel);
        }
    }
}
