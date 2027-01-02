// Project: vtools-core
// Component: Catch Changes
// Purpose: Defines model snapshots, captured element data, and comparison results.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CatchChanges.Models
{
    public sealed class SnapshotFile
    {
        public string Name { get; set; } = string.Empty;
        public string DocumentTitle { get; set; } = string.Empty;
        public double FileSize { get; set; }
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public string Version { get; set; } = string.Empty;
        public List<SnapshotElement> Elements { get; set; } = [];
    }

    public sealed class SnapshotElement
    {
        public string UniqueId { get; set; } = string.Empty;
        public long ElementId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public Point3d? BoundingBoxMinPoint { get; set; }
        public Point3d? BoundingBoxMaxPoint { get; set; }
        public SnapshotLocation? Location { get; set; }
        public List<SnapshotParameter> Parameters { get; set; } = [];
    }

    public sealed class SnapshotLocation
    {
        public Point3d? EndPoint0 { get; set; }
        public Point3d? EndPoint1 { get; set; }

        public bool IsEqual(SnapshotLocation? other, double tolerance = 1e-9)
        {
            if (other is null)
            {
                return false;
            }

            if (EndPoint0 is null || other.EndPoint0 is null)
            {
                return EndPoint0 is null && other.EndPoint0 is null
                    && EndPoint1 is null && other.EndPoint1 is null;
            }

            if (!EndPoint0.IsAlmostEqualTo(other.EndPoint0, tolerance))
            {
                return false;
            }

            if (EndPoint1 is null || other.EndPoint1 is null)
            {
                return EndPoint1 is null && other.EndPoint1 is null;
            }

            return EndPoint1.IsAlmostEqualTo(other.EndPoint1, tolerance);
        }
    }

    public sealed class Point3d
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public double GetLength()
        {
            return Math.Sqrt(X * X + Y * Y + Z * Z);
        }

        public Point3d Subtract(Point3d other)
        {
            return new Point3d
            {
                X = X - other.X,
                Y = Y - other.Y,
                Z = Z - other.Z
            };
        }

        public bool IsAlmostEqualTo(Point3d other, double tolerance = 1e-9)
        {
            return Math.Abs(X - other.X) <= tolerance
                && Math.Abs(Y - other.Y) <= tolerance
                && Math.Abs(Z - other.Z) <= tolerance;
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:G6}, {1:G6}, {2:G6})", X, Y, Z);
        }
    }

    public sealed class SnapshotParameter
    {
        public long Id { get; set; }
        public string StorageType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ValueString { get; set; } = string.Empty;
    }

    public sealed class SnapshotCaptureResult
    {
        public SnapshotFile Snapshot { get; init; } = new();
        public int CapturedElementCount => Snapshot.Elements.Count;
    }

    public sealed class SnapshotComparisonResult
    {
        public string BaselineName { get; init; } = string.Empty;
        public string CurrentDocumentTitle { get; init; } = string.Empty;
        public DateTime BaselineCreatedTime { get; init; }
        public string BaselineVersion { get; init; } = string.Empty;
        public int TotalOldElements { get; init; }
        public int TotalCurrentElements { get; init; }
        public string? CreatedViewName { get; set; }
        public List<ReportElementItem> ReportElements { get; init; } = [];
        public List<ReportElementItem> NewElements { get; init; } = [];
        public List<ReportElementItem> DeletedElements { get; init; } = [];
        public List<ReportElementItem> ChangedElements { get; init; } = [];

        public int SizeChangedCount => ChangedElements.Count(x => x.HasChangeCode(ChangeCode.Size));
        public int LocationChangedCount => ChangedElements.Count(x => x.HasChangeCode(ChangeCode.Location));
        public int ParameterChangedCount => ChangedElements.Count(x => x.HasChangeCode(ChangeCode.Parameter));
    }

    public sealed class ReportElementItem
    {
        public long ElementId { get; set; }
        public string UniqueId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public string? PreviousName { get; init; }
        public string BeforeName => IsDeleted ? Name : PreviousName ?? "—";
        public string AfterName => IsDeleted ? "—" : Name;
        public bool CanLocate => IsDeleted
            ? BoundingBoxMinPoint is not null && BoundingBoxMaxPoint is not null
            : !string.IsNullOrWhiteSpace(UniqueId);
        public bool IsNew { get; set; }
        public bool IsChanged { get; set; }
        public string Message { get; set; } = string.Empty;
        public Point3d? BoundingBoxMinPoint { get; set; }
        public Point3d? BoundingBoxMaxPoint { get; set; }
        public List<ChangeCode> ChangeCodes { get; set; } = [];

        public string ChangedCodeString => IsDeleted
            ? "DEL;"
            : IsNew
                ? "NEW;"
                : string.Concat(ChangeCodes.Distinct().Select(ToLegacyCode));

        public string Status => IsDeleted
            ? Translate("CatchChanges_Deleted")
            : IsNew
                ? Translate("CatchChanges_New")
                : Translate("CatchChanges_Changed");

        public bool HasChangeCode(ChangeCode code)
        {
            return ChangeCodes.Contains(code);
        }

        private static string ToLegacyCode(ChangeCode code)
        {
            return code switch
            {
                ChangeCode.Size => "SIZE;",
                ChangeCode.Location => "LO;",
                ChangeCode.Parameter => "PRO;",
                _ => string.Empty
            };
        }
    }

    public enum ChangeCode
    {
        Size = 1,
        Location = 2,
        Parameter = 3
    }
}
