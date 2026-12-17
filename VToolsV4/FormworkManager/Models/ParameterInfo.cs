// Project: vtools-core
// Component: Formwork Manager
// Purpose: Provides the ID, GUID, and name of a parameter used by formwork analysis.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.FormworkManager.Models
{
    /// <summary>
    /// Clean abstraction for a parameter definition without Revit API dependencies
    /// </summary>
    public class ParameterInfo(long id, Guid guid, string name)
    {
        /*
         * In case: Builtin parameter, the Id is used to identify the parameter
         */
        public long Id { get; set; } = id;
        /*
         * In case: Shared parameter, the Guid is used to uniquely identify the parameter
         */
        public Guid Guid { get; set; } = guid;
        public string Name { get; set; } = name;

        public bool IsSharedParameter => Guid != Guid.Empty && Id > 0;
        public bool IsBuiltInParameter => Guid == Guid.Empty && Id > 0;

        public override string ToString() => Name;
    }
}