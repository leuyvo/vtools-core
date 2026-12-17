// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Creates the Shaded On Plane window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.ShadedOnPlane.Infrastructure;
using VToolsV4.ShadedOnPlane.Ports;
using VToolsV4.ShadedOnPlane.ViewModels;
using VToolsV4.ShadedOnPlane.Views;

namespace VToolsV4.ShadedOnPlane.Composition
{
    public static class ShadedOnPlaneFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IShadedOnPlaneGateway gateway = new RevitShadedOnPlaneGateway(revitContext);
            ShadedOnPlaneViewModel viewModel = new(gateway);
            return new ShadedOnPlaneView(viewModel);
        }
    }
}
