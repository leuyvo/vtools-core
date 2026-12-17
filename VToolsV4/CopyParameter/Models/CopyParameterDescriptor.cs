// Project: vtools-core
// Component: Copy Parameter
// Purpose: Describes a selectable parameter's identity, storage type, and read-only status.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CopyParameter.Models
{
    public sealed class CopyParameterDescriptor(
        string key,
        long parameterId,
        Guid guid,
        string name,
        string storageType,
        bool isReadOnly
    )
    {
        public string Key { get; } = key;
        public long ParameterId { get; } = parameterId;
        public Guid Guid { get; } = guid;
        public string Name { get; } = name;
        public string StorageType { get; } = storageType;
        public bool IsReadOnly { get; } = isReadOnly;
        public bool CanWrite => !IsReadOnly && !string.Equals(StorageType, "None", StringComparison.OrdinalIgnoreCase);
        public string DisplayStorageType => StorageType switch
        {
            "Integer" => Translate("StorageType_Integer"),
            "Double" => Translate("StorageType_Double"),
            "String" => Translate("StorageType_String"),
            "ElementId" => Translate("StorageType_ElementId"),
            "None" => Translate("StorageType_None"),
            _ => StorageType
        };
        public string DisplayName => $"{Name} ({DisplayStorageType})";
    }
}
