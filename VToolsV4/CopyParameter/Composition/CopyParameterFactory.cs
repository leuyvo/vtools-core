// Project: vtools-core
// Component: Copy Parameter
// Purpose: Creates the Copy Parameter window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.CopyParameter.Infrastructure;
using VToolsV4.CopyParameter.Ports;
using VToolsV4.CopyParameter.ViewModels;
using VToolsV4.CopyParameter.Views;

namespace VToolsV4.CopyParameter.Composition
{
    public static class CopyParameterFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            ICopyParameterGateway gateway = new RevitCopyParameterGateway(revitContext);
            var viewModel = new CopyParameterViewModel(gateway);
            return new CopyParameterView(viewModel);
        }
    }
}
