// Project: vtools-core
// Component: Revit API context
// Purpose: Represents the outcome, value, and error information of an executed operation.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.Core._Class
{
    public sealed class ExecutorResult<T>
    {
        public T Result { get; }
        public Exception? Exception { get; }
        public bool IsSuccess => Exception is null && string.IsNullOrWhiteSpace(ErrorMessage);
        public string? ErrorMessage { get; }

        public ExecutorResult(T result)
        {
            Result = result;
            Exception = null;
        }

        public ExecutorResult(T result, string errorMessage)
        {
            Result = result;
            Exception = null;
            ErrorMessage = errorMessage;
        }
        public ExecutorResult(Exception exception)
        {
            Exception = exception ?? throw new ArgumentNullException(nameof(exception));
            Result = default!;
        }

        public ExecutorResult(string errorMessage)
        {
            ErrorMessage = errorMessage;
            Result = default!;
        }

        public static ExecutorResult<T> Success(T result)
        {
            return new ExecutorResult<T>(result);
        }

        public static ExecutorResult<T> Success(T result, string errorMessage)
        {
            return new ExecutorResult<T>(result, errorMessage);
        }

        public static ExecutorResult<T> Failure(Exception exception)
        {
            return new ExecutorResult<T>(exception);
        }

        public static ExecutorResult<T> Failure(string errorMessage)
        {
            return new ExecutorResult<T>(errorMessage);
        }

    }
}
