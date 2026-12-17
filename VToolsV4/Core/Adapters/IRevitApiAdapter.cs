// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Defines document, parameter, geometry, and selection operations exposed by the versioned adapter.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System.Collections.Generic;
using VToolsV4.Core._Class;

namespace VToolsV4.Core.Adapters
{
    /// <summary>
    /// Interface for adapting Revit API calls across different versions
    /// This adapter pattern allows the code to work with multiple Revit versions
    /// by abstracting version-specific API differences
    /// </summary>
    public interface IRevitApiAdapter
    {
        /// <summary>
        /// Gets the Revit version this adapter supports
        /// </summary>
        string RevitVersion { get; }

        /// <summary>
        /// Gets document information in a version-agnostic way
        /// </summary>
        /// <param name="document">The Revit document</param>
        /// <returns>Dictionary containing document information</returns>
        Dictionary<string, string> GetDocumentInfo(Document document);

        /// <summary>
        /// Gets all walls from the document
        /// </summary>
        /// <param name="document">The Revit document</param>
        /// <returns>Collection of wall elements</returns>
        IList<Element> GetAllWalls(Document document);

        /// <summary>
        /// Gets all floors from the document
        /// </summary>
        /// <param name="document">The Revit document</param>
        /// <returns>Collection of floor elements</returns>
        IList<Element> GetAllFloors(Document document);

        /// <summary>
        /// Gets the area of an element (for walls, floors, etc.)
        /// Handles different parameter names across versions
        /// </summary>
        /// <param name="element">The element to get area from</param>
        /// <returns>Area in square feet, or 0 if not available</returns>
        double GetElementArea(Element element);

        /// <summary>
        /// Gets a parameter value by name from an element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="parameterName">Name of the parameter</param>
        /// <returns>Parameter value as string, or empty if not found</returns>
        string GetParameterValue(Element element, string parameterName);

        /// <summary>
        /// Retrieves the value of the specified built-in parameter from the given element as a double.
        /// </summary>
        /// <param name="element">The element from which to retrieve the parameter value. Cannot be null.</param>
        /// <param name="builtInParameter">The built-in parameter whose value is to be retrieved.</param>
        /// <returns>The value of the specified parameter as a double. Returns 0.0 if the parameter is not set or cannot be
        /// converted to a double.</returns>
        double GetParameterValue(Element element, BuiltInParameter builtInParameter);

        /// <summary>
        /// Tries to retrieve the value of the specified built-in parameter from the given element as a double.
        /// </summary>
        /// <param name="element">The element from which to retrieve the parameter value.</param>
        /// <param name="builtInParameter">The built-in parameter whose value is to be retrieved.</param>
        /// <param name="value">Resulting value when available.</param>
        /// <returns>True if a valid double value was found; otherwise false.</returns>
        bool TryGetParameterDouble(Element element, BuiltInParameter builtInParameter, out double value);

        Definition InsertSharedInstanceParameters(
            Autodesk.Revit.ApplicationServices.Application application,
            Document document,
            string sharedParameterFilePath,
            string definitionGroupName,
            CustomParameter parameter
        );

        bool SetParameter(Element element, Definition definition, double value);
        bool SetParameter(Element element, Definition definition, string value);

        string GetParameterValueToString(Element element, Definition definition);
        XYZ NormalVector(Face face);
    }
}
