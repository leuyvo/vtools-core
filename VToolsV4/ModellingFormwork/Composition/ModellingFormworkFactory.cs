// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Creates the Modelling Formwork window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.ModellingFormwork.Infrastructure;
using VToolsV4.ModellingFormwork.Ports;
using VToolsV4.ModellingFormwork.ViewModels;
using VToolsV4.ModellingFormwork.Views;

namespace VToolsV4.ModellingFormwork.Composition
{
    public static class ModellingFormworkFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IModellingFormworkGateway gateway = new RevitModellingFormworkGateway(revitContext);
            ModellingFormworkViewModel viewModel = new(gateway);
            return new ModellingFormworkView(viewModel);
        }
    }
}
