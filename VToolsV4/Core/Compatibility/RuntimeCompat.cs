// Project: vtools-core
// Component: .NET compatibility
// Purpose: Provides compatible argument validation, numeric clamping, file I/O, and dictionary helpers.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

internal static class Guard
{
    public static void ThrowIfNull<T>([NotNull] T? argument, string? paramName = null)
    {
        if (argument is null)
            throw new ArgumentNullException(paramName);
    }

    public static void ThrowIfNullOrWhiteSpace(string? argument, string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(argument))
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
    }
}

internal static class MathCompat
{
    public static int Clamp(int value, int min, int max)
    {
        if (min > max)
            throw new ArgumentException("min cannot be greater than max.");

        return value < min ? min : value > max ? max : value;
    }

    public static double Clamp(double value, double min, double max)
    {
        if (min > max)
            throw new ArgumentException("min cannot be greater than max.");

        return value < min ? min : value > max ? max : value;
    }
}

internal static class FileCompat
{
    public static Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return File.ReadAllBytes(path);
        }, cancellationToken);
    }

    public static Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            File.WriteAllBytes(path, bytes);
        }, cancellationToken);
    }
}

namespace System.Collections.Generic
{
    internal static class DictionaryCompatExtensions
    {
        public static bool TryAdd<TKey, TValue>(this IDictionary<TKey, TValue> dictionary, TKey key, TValue value)
        {
            if (dictionary.ContainsKey(key))
                return false;

            dictionary.Add(key, value);
            return true;
        }
    }
}
