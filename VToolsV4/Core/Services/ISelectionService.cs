// Project: vtools-core
// Component: Revit selection
// Purpose: Reads the current selection and supports filtered interactive element picking.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.Core._Class;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Core.Services
{
    public interface ISelectionService
    {
        IReadOnlyList<long> GetSelectedElementIds(UIDocument uidoc);
        IReadOnlyList<PickedElement> PickElements(UIDocument uidoc, string? prompt = null, IEnumerable<long>? excludedIds = null, IEnumerable<long>? currentSelectionIds = null, IEnumerable<long>? builtInCategoryIds = null);
    }

    public sealed class SelectionService //: ISelectionService
    {

        /// <summary>
        /// Gets the element IDs of the currently selected elements in the active document.
        /// </summary>
        /// <returns>A read-only list of selected element IDs.</returns>
        public static IReadOnlyList<long> GetSelectedElementIds(UIDocument uidoc)
        {
            try
            {
                var ids = uidoc?.Selection?.GetElementIds();
                return ids == null ? [] : [.. ids.Select(x => x.ToLong())];
            }
            catch
            {
                return [];
            }
        }

        public static IReadOnlyList<PickedElement> PickElements(UIDocument uidoc, string? prompt = null, IEnumerable<long>? excludedIds = null, IEnumerable<long>? currentSelectionIds = null, IEnumerable<long>? builtInCategoryIds = null)
        {
            try
            {
                var doc = uidoc.Document;
                CompositeElementSelectionFilter filter = new(
                    excludedIds: excludedIds is not null ? [.. excludedIds] : [],
                    allowedCats: builtInCategoryIds is not null ? [.. builtInCategoryIds] : null,
                    allowedTypes: null
                );

                IList<Reference> pickedRefs = [];
                if (currentSelectionIds is not null && currentSelectionIds.Any())
                {
                    pickedRefs = [.. currentSelectionIds.Select(id => new Reference(doc.GetElement(RevitElementId.Create(id))))];
                }

                IList<Reference> result = uidoc.Selection.PickObjects(objectType: ObjectType.Element,
                    selectionFilter: filter,
                    statusPrompt: prompt ?? Translate("Core_PickElements"),
                    pPreSelected: pickedRefs
                );
                return [.. result.Select(x => new PickedElement(x.ElementId.ToLong(), x.ConvertToStableRepresentation(doc)))];
            }
            catch
            {
                return [];
            }
        }

        private sealed class CompositeElementSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;
            private readonly HashSet<long>? _allowedCats;
            private readonly HashSet<Type>? _allowedTypes;

            public CompositeElementSelectionFilter(
                HashSet<long> excludedIds,
                HashSet<long>? allowedCats,
                HashSet<Type>? allowedTypes
            )
            {
                _excludedIds = excludedIds ?? [];
                _allowedCats = allowedCats is { Count: > 0 } ? allowedCats : null;
                _allowedTypes = allowedTypes is { Count: > 0 } ? allowedTypes : null;
            }

            public bool AllowElement(Element elem)
            {
                if (elem is null) return false;

                // Exclude already picked
                if (_excludedIds.Contains(elem.Id.ToLong())) return false;

                // Category filter
                if (_allowedCats is not null)
                {
                    long? bic = elem.Category?.Id is null
                        ? null
                        : elem.Category.Id.ToLong();

                    if (bic is null || !_allowedCats.Contains(bic.Value)) return false;
                }

                // Type filter (CLR type)
                if (_allowedTypes is not null)
                {
                    var t = elem.GetType();
                    // allow derived types too
                    if (!_allowedTypes.Any(x => x.IsAssignableFrom(t))) return false;
                }

                return true;
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                // Typically return true. If you want face/edge references you can add logic here.
                return true;
            }
        }

    }
}
