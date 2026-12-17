// Project: vtools-core
// Component: Localization
// Purpose: Provides localized strings to WPF through a XAML markup extension.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace VToolsV4.Core
{
    /// <summary>
    /// A markup extension that provides localized strings in XAML.
    /// Usage: Text="{core:Localize Tool1_Header}"
    /// </summary>
    [MarkupExtensionReturnType(typeof(object))]
    public class LocalizeExtension : MarkupExtension
    {
        /// <summary>
        /// Gets or sets the resource key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of the LocalizeExtension class.
        /// </summary>
        public LocalizeExtension()
        {
        }

        /// <summary>
        /// Initializes a new instance of the LocalizeExtension class with the specified key.
        /// </summary>
        /// <param name="key">The resource key.</param>
        public LocalizeExtension(string key)
        {
            Key = key;
        }

        /// <summary>
        /// Provides the localized string value.
        /// </summary>
        /// <param name="serviceProvider">Service provider.</param>
        /// <returns>The localized string or a binding to the LocalizationManager.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (string.IsNullOrEmpty(Key))
                return string.Empty;

            if (IsInDesignMode(serviceProvider))
                return $"[{Key}]";

            var binding = new Binding($"[{Key}]")
            {
                Source = LocalizationManager.Instance,
                Mode = BindingMode.OneWay
            };

            return binding.ProvideValue(serviceProvider);
        }


        private static bool IsInDesignMode(IServiceProvider serviceProvider)
        {
            if (serviceProvider.GetService(typeof(IProvideValueTarget)) is IProvideValueTarget pvt
                && pvt.TargetObject is DependencyObject d)
            {
                return DesignerProperties.GetIsInDesignMode(d);
            }

            return DesignerProperties.GetIsInDesignMode(new DependencyObject());
        }
    }
}
