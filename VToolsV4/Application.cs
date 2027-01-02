// Project: vtools-core
// Component: Revit add-in
// Purpose: Registers ribbon commands and initializes localized add-in resources.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;
using VToolsV4.Core;
using VToolsV4.Core.Logging;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4
{
    /// <summary>
    /// Main Application class for VTools Core Revit Addin
    /// </summary>
    public class Application : IExternalApplication
    {
        private const string RibbonProductName = "VTools Core";
        private static bool _resourcesLoaded = false;
        private static bool _exceptionLoggingRegistered = false;
        private ILogManager? _logManager;

        private ILogManager Log => _logManager ??= LogManagerProvider.Current;

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                string revitVersion = GetRevitVersion(application);
                _logManager = LogManagerProvider.GetForVersion(revitVersion);
                Log.Info(LogFeatures.App, $"Starting VTools Core for Revit {revitVersion}.");
                RegisterExceptionLogging();

                // Set up assembly resolver for dependencies FIRST
                AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
                Log.Info(LogFeatures.App, "Assembly resolver registered.");

                // Initialize WPF resources
                EnsureResourcesLoaded();
                Log.Info(LogFeatures.App, "WPF resources initialized.");

                // Create Ribbon Tab
                string tabName = GetRibbonTabName();
                application.CreateRibbonTab(tabName);
                Log.Info(LogFeatures.App, $"Ribbon tab created: {tabName}.");

#if DEBUG
                // Create Ribbon Panel for Tools
                RibbonPanel panel = CreateLocalizedRibbonPanel(application, tabName, "Tools", "Ribbon_PanelTools");
                Log.Info(LogFeatures.App, "Ribbon panel created: Tools.");

                // Add Tool 1 Button - with localized bilingual name
                AddPushButton(panel, "Tool1", "App_Tool1Name",
                    "VToolsV4.Commands.Tool1Command",
                    "App_Tool1Tooltip",
                    "Tool1.png");
#endif

                // Create Ribbon Panel for parameter tools
                RibbonPanel parameterPanel = CreateLocalizedRibbonPanel(application, tabName, "Parameters", "Ribbon_PanelParameters");
                Log.Info(LogFeatures.App, "Ribbon panel created: Parameters.");

                AddPushButton(parameterPanel, "CopyParameter", "Ribbon_CopyParameter",
                    "VToolsV4.Commands.CopyParameterCommand",
                    "Ribbon_CopyParameterTooltip",
                    "CopyParameter.png"
                );

                // Create Ribbon Panel for selection tools
                RibbonPanel selectionPanel = CreateLocalizedRibbonPanel(application, tabName, "Selection", "Ribbon_PanelSelection");
                Log.Info(LogFeatures.App, "Ribbon panel created: Selection.");

                AddPushButton(selectionPanel, "PropertySelection", "Ribbon_PropertySelection",
                    "VToolsV4.Commands.PropertySelectionCommand",
                    "Ribbon_PropertySelectionTooltip",
                    "PropertySelection.png"
                );

                // Create Ribbon Panel for grid tools
                RibbonPanel gridPanel = CreateLocalizedRibbonPanel(application, tabName, "Grid", "Ribbon_PanelGrid");
                Log.Info(LogFeatures.App, "Ribbon panel created: Grid.");

                AddPushButton(gridPanel, "GridGet", "Ribbon_GridGet",
                    "VToolsV4.Commands.GridGetCommand",
                    "Ribbon_GridGetTooltip",
                    "GridGet.png"
                );

                // Create Ribbon Panel for wall tools
                RibbonPanel wallPanel = CreateLocalizedRibbonPanel(application, tabName, "Wall", "Ribbon_PanelWall");
                Log.Info(LogFeatures.App, "Ribbon panel created: Wall.");

                AddPushButton(wallPanel, "OffsetWall", "Ribbon_OffsetWall",
                    "VToolsV4.Commands.OffsetWallCommand",
                    "Ribbon_OffsetWallTooltip",
                    "OffsetWall.png"
                );

                AddPushButton(wallPanel, "WallFinishingByRoom", "Ribbon_WallFinishingByRoom",
                    "VToolsV4.Commands.WallFinishingByRoomCommand",
                    "Ribbon_WallFinishingByRoomTooltip",
                    "WallFinishingByRoom.png"
                );

                // Create Ribbon Panel for beam tools
                RibbonPanel beamPanel = CreateLocalizedRibbonPanel(application, tabName, "Beam", "Ribbon_PanelBeam");
                Log.Info(LogFeatures.App, "Ribbon panel created: Beam.");

                AddPushButton(beamPanel, "BeamViewSection", "Ribbon_BeamViewSection",
                    "VToolsV4.Commands.BeamViewSectionCommand",
                    "Ribbon_BeamViewSectionTooltip",
                    "BeamViewSection.png"
                );

                RibbonPanel rebarPanel = CreateLocalizedRibbonPanel(application, tabName, "Rebar", "Ribbon_PanelRebar");
                AddRebarShapeSplitButton(rebarPanel);
                AddPushButton(rebarPanel, "RebarImage", "Ribbon_RebarImage",
                    "VToolsV4.Commands.RebarImageCommand", "Ribbon_RebarImageTooltip", "RebarImage.png");

                // Create Ribbon Panel for Formwork
                RibbonPanel formworkPanel = CreateLocalizedRibbonPanel(application, tabName, "Formwork", "App_FormworkPanelName");
                Log.Info(LogFeatures.App, "Ribbon panel created: Formwork.");

                // Add Formwork Manager Button
                AddPushButton(formworkPanel, "FormworkManager", "Ribbon_FormworkManager",
                    "VToolsV4.Commands.FormworkManagerCommand",
                    "App_FormworkManagerTooltip",
                    "FormworkManager.png"
                );

                AddPushButton(formworkPanel, "ModellingFormwork", "Ribbon_ModellingFormwork",
                    "VToolsV4.Commands.ModellingFormworkCommand",
                    "Ribbon_ModellingFormworkTooltip",
                    "ModellingFormwork.png"
                );

                // Create Ribbon Panel for tile tools
                RibbonPanel tilePanel = CreateLocalizedRibbonPanel(application, tabName, "Tiles", "Ribbon_PanelTiles");
                Log.Info(LogFeatures.App, "Ribbon panel created: Tiles.");

                AddPushButton(tilePanel, "CreateTiles", "Ribbon_CreateTiles",
                    "VToolsV4.Commands.CreateTilesCommand",
                    "Ribbon_CreateTilesTooltip",
                    "CreateTiles.png"
                );

                // Create Ribbon Panel for excavation tools
                RibbonPanel excavationPanel = CreateLocalizedRibbonPanel(application, tabName, "Excavation", "Ribbon_PanelExcavation");
                Log.Info(LogFeatures.App, "Ribbon panel created: Excavation.");

                AddPushButton(excavationPanel, "Excavation", "Ribbon_Excavation",
                    "VToolsV4.Commands.ExcavationCommand",
                    "Ribbon_ExcavationTooltip",
                    "Excavation.png"
                );

                // Create Ribbon Panel for change tracking tools
                RibbonPanel changesPanel = CreateLocalizedRibbonPanel(application, tabName, "Changes", "Ribbon_PanelChanges");
                Log.Info(LogFeatures.App, "Ribbon panel created: Changes.");

                AddPushButton(changesPanel, "CatchChanges", "Ribbon_CatchChanges",
                    "VToolsV4.Commands.CatchChangesCommand",
                    "Ribbon_CatchChangesTooltip",
                    "CatchChanges.png"
                );

                // Create Ribbon Panel for Export tools
                RibbonPanel exportPanel = CreateLocalizedRibbonPanel(application, tabName, "Export", "Ribbon_PanelExport");
                Log.Info(LogFeatures.App, "Ribbon panel created: Export.");

                AddPushButton(exportPanel, "ExportToExcel", "Ribbon_ExportToExcel",
                    "VToolsV4.Commands.ExportToExcelCommand",
                    "Ribbon_ExportToExcelTooltip",
                    "ExportToExcel.png"
                );

                // Create Ribbon Panel for Mass tools
                RibbonPanel massPanel = CreateLocalizedRibbonPanel(application, tabName, "Mass", "Ribbon_PanelMass");
                Log.Info(LogFeatures.App, "Ribbon panel created: Mass.");

                AddPushButton(massPanel, "MassByZone", "Ribbon_MassByZone",
                    "VToolsV4.Commands.MassByZoneCommand",
                    "Ribbon_MassByZoneTooltip",
                    "MassByZone.png"
                );

                // Create Ribbon Panel for solar/shading tools
                RibbonPanel shadingPanel = CreateLocalizedRibbonPanel(application, tabName, "Shading", "Ribbon_PanelShading");
                Log.Info(LogFeatures.App, "Ribbon panel created: Shading.");

                AddPushButton(shadingPanel, "ShadedOnPlane", "Ribbon_ShadedOnPlane",
                    "VToolsV4.Commands.ShadedOnPlaneCommand",
                    "Ribbon_ShadedOnPlaneTooltip",
                    "ShadedOnPlane.png"
                );

                // Create Ribbon Panel for Settings
                RibbonPanel settingsPanel = CreateLocalizedRibbonPanel(application, tabName, "Settings", "Ribbon_PanelSettings");
                Log.Info(LogFeatures.App, "Ribbon panel created: Settings.");

                // Add Language Switcher Button
                AddPushButton(settingsPanel, "LanguageSwitcher", "Ribbon_LanguageSwitcher",
                    "VToolsV4.Commands.LanguageSwitcherCommand",
                    "Ribbon_LanguageSwitcherTooltip",
                    "LanguageSwitcher.png");

                LocalizationManager.Instance.PropertyChanged += OnLanguageChanged;
                Log.Info(LogFeatures.App, "VTools Core startup completed.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                Log.Error(LogFeatures.App, "Failed to initialize VTools Core.", ex);
                TaskDialog.Show(Translate("Error"), Translate("App_InitializationFailed", ex.Message, ex.StackTrace));
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            Log.Info(LogFeatures.App, "Shutting down VTools Core.");

            LocalizationManager.Instance.PropertyChanged -= OnLanguageChanged;
            _refreshRibbonText.Clear();

            // Cleanup assembly resolver
            AppDomain.CurrentDomain.AssemblyResolve -= OnAssemblyResolve;
            Log.Info(LogFeatures.App, "Assembly resolver unregistered.");

            return Result.Succeeded;
        }

        /// <summary>
        /// Ensure WPF resources are loaded (call this before showing any window)
        /// </summary>
        public static void EnsureResourcesLoaded()
        {
            if (_resourcesLoaded) return;

            try
            {
                var app = System.Windows.Application.Current;
                if (app == null)
                {
                    // Revit should have WPF Application running
                    return;
                }

                Uri stylesUri = new("pack://application:,,,/VToolsCore;component/Resources/Styles.xaml");
                bool hasStyles = false;
                foreach (var dict in app.Resources.MergedDictionaries)
                {
                    if (Equals(dict.Source, stylesUri))
                    {
                        hasStyles = true;
                        break;
                    }
                }

                if (!hasStyles)
                {
                    app.Resources.MergedDictionaries.Add(new ResourceDictionary
                    {
                        Source = stylesUri
                    });
                }

                _resourcesLoaded = true;
            }
            catch (Exception ex)
            {
                LogManagerProvider.Current.Error(LogFeatures.App, "Failed to load WPF resources.", ex);
                System.Diagnostics.Debug.WriteLine($"Resource loading warning: {ex.Message}");
            }
        }

        private static void RegisterExceptionLogging()
        {
            if (_exceptionLoggingRegistered)
            {
                return;
            }

            _exceptionLoggingRegistered = true;
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    LogManagerProvider.Current.Error(LogFeatures.App, "Unhandled AppDomain exception.", ex);
                }
            };

            System.Windows.Application? app = System.Windows.Application.Current;
            if (app is not null)
            {
                app.DispatcherUnhandledException += (_, args) =>
                {
                    LogManagerProvider.Current.Error(LogFeatures.App, "Unhandled WPF dispatcher exception.", args.Exception);
                    if (args.Exception.ToString().Contains("VToolsV4", StringComparison.OrdinalIgnoreCase))
                    {
                        args.Handled = true;
                    }
                };
            }
        }

        /// <summary>
        /// Resolve assemblies from VTools Core subfolder
        /// </summary>
        // Update the method signature to match the nullability of the ResolveEventHandler delegate
        private Assembly? OnAssemblyResolve(object? sender, ResolveEventArgs args)
        {
            try
            {
                AssemblyName assemblyName = new(args.Name);
                string fileName = assemblyName.Name + ".dll";

                string? assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrWhiteSpace(assemblyDirectory))
                {
                    return null;
                }
                string assemblyPath = Path.Combine(assemblyDirectory, fileName);

                if (File.Exists(assemblyPath))
                {
                    Log.Info(LogFeatures.App, $"Resolved assembly: {fileName}.");
                    return Assembly.LoadFrom(assemblyPath);
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private readonly List<Action> _refreshRibbonText = [];

        private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(LocalizationManager.CurrentCulture))
                return;

            foreach (Action refresh in _refreshRibbonText)
                refresh();
        }

        private RibbonPanel CreateLocalizedRibbonPanel(
            UIControlledApplication application, string tabName, string panelName, string titleKey)
        {
            RibbonPanel panel = application.CreateRibbonPanel(tabName, panelName);
            panel.Title = Translate(titleKey);
            _refreshRibbonText.Add(() => panel.Title = Translate(titleKey));
            return panel;
        }

        private void AddRebarShapeSplitButton(RibbonPanel panel)
        {
            const string shapeText = "Ribbon_RebarShape";
            const string shapeTooltip = "Ribbon_RebarShapeTooltip";
            const string optionsText = "Ribbon_RebarShapeOptions";
            const string optionsTooltip = "Ribbon_RebarShapeOptionsTooltip";

            var split = (SplitButton)panel.AddItem(new SplitButtonData("RebarShapeSplit", Translate(shapeText)));
            // Revit uses the first command as the default. Keep it there after the menu is used.
            split.IsSynchronizedWithCurrentItem = false;
            PushButton shape = split.AddPushButton(CreatePushButtonData("RebarShape", shapeText,
                "VToolsV4.Commands.RebarShapeCommand", shapeTooltip, "RebarShape.png"));
            PushButton options = split.AddPushButton(CreatePushButtonData("RebarShapeOptions", optionsText,
                "VToolsV4.Commands.RebarShapeOptionsCommand", optionsTooltip, "RebarShapeOptions.png"));

            _refreshRibbonText.Add(() => split.ItemText = Translate(shapeText));
            RegisterRibbonText(shape, shapeText, shapeTooltip);
            RegisterRibbonText(options, optionsText, optionsTooltip);
        }

        private void AddPushButton(
            RibbonPanel panel,
            string name,
            string textKey,
            string className,
            string tooltipKey,
            string? imageName = null)
        {
            RibbonItem item = panel.AddItem(CreatePushButtonData(name, textKey, className, tooltipKey, imageName));
            RegisterRibbonText(item, textKey, tooltipKey);
            Log.Info(LogFeatures.App, $"Ribbon button added: {name} ({className}).");
        }

        private PushButtonData CreatePushButtonData(
            string name,
            string textKey,
            string className,
            string tooltipKey,
            string? imageName)
        {
            PushButtonData buttonData = new(
                name,
                Translate(textKey),
                Assembly.GetExecutingAssembly().Location,
                className)
            {
                ToolTip = Translate(tooltipKey)
            };

            // Add icon if imageName is provided
            if (imageName is { Length: > 0 })
            {
                try
                {
                    BitmapImage? image = LoadEmbeddedImage(imageName);
                    if (image is not null)
                    {
                        buttonData.LargeImage = image;
                    }
                    else
                    {
                        Log.Error(LogFeatures.App, $"Could not load ribbon image: {imageName}.");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(LogFeatures.App, $"Failed to load ribbon image: {imageName}.", ex);
                    System.Diagnostics.Debug.WriteLine($"Failed to load image {imageName}: {ex.Message}");
                }
            }

            return buttonData;
        }

        private void RegisterRibbonText(RibbonItem item, string textKey, string tooltipKey)
        {
            _refreshRibbonText.Add(() =>
            {
                item.ItemText = Translate(textKey);
                item.ToolTip = Translate(tooltipKey);
            });
        }

        /// <summary>
        /// Load an embedded image resource from the assembly
        /// </summary>
        /// <param name="imageName">The name of the image file (e.g., "Tool1.png")</param>
        /// <returns>A BitmapImage if the resource is found, otherwise null</returns>
        private static BitmapImage? LoadEmbeddedImage(string imageName)
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                string resourceName = $"VToolsV4.Resources.Images.{imageName}";

                using Stream? stream = assembly.GetManifestResourceStream(resourceName);
                if (stream is null)
                {
                    System.Diagnostics.Debug.WriteLine($"Could not find embedded resource: {resourceName}");
                    return null;
                }

                // Copy to MemoryStream to avoid disposal issues
                using MemoryStream memoryStream = new();
                stream.CopyTo(memoryStream);
                memoryStream.Position = 0;

                BitmapImage bitmap = new();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = memoryStream;
                bitmap.EndInit();
                bitmap.Freeze(); // Make it cross-thread accessible
                return bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading image {imageName}: {ex.Message}");
                return null;
            }
        }

        private static string GetRibbonTabName()
        {
            string version = GetAddinVersion();
            return string.IsNullOrWhiteSpace(version)
                ? $"{RibbonProductName} v4"
                : $"{RibbonProductName} v{version}";
        }

        private static string GetAddinVersion()
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                string? informationalVersion = assembly
                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                    ?.InformationalVersion;

                string? version = !string.IsNullOrWhiteSpace(informationalVersion)
                    ? informationalVersion
                    : FormatAssemblyVersion(assembly.GetName().Version);

                if (version is null || string.IsNullOrWhiteSpace(version))
                {
                    return "4";
                }

                int metadataIndex = version.IndexOf('+');
                if (metadataIndex >= 0)
                {
                    version = version.Substring(0, metadataIndex);
                }

                return version.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                    ? version.Substring(1)
                    : version;
            }
            catch
            {
                return "4";
            }
        }

        private static string? FormatAssemblyVersion(Version? version)
        {
            if (version is null)
            {
                return null;
            }

            return version.Build >= 0
                ? $"{version.Major}.{version.Minor}.{version.Build}"
                : version.ToString();
        }

        private static string GetRevitVersion(UIControlledApplication application)
        {
            try
            {
                return application.ControlledApplication?.VersionNumber ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }
    }
}
