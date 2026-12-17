// Project: vtools-core
// Component: Revit API context
// Purpose: Defines and implements asynchronous dispatch of Revit API operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.UI;
using System;
using System.Threading.Tasks;

namespace VToolsV4.Core
{
    public interface IRevitExecutor
    {
        Task<T> RunAsync<T>(Func<UIApplication, T> func);
        Task RunAsync(Action<UIApplication> action);

        Task RunAsync(Func<UIApplication, Task> func);
        Task<T> RunAsync<T>(Func<UIApplication, Task<T>> func);
    }

    public sealed class RevitExecutor(RevitExternalEventRunner runner) : IRevitExecutor
    {
        public Task RunAsync(Action<UIApplication> action)
        {
            Guard.ThrowIfNull(action);

            var tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

            void Failed(object? sender, Exception ex) => tcs.TrySetException(ex);

            runner.Failed += Failed;

            runner.Run(app =>
            {
                try
                {
                    action(app);
                    _ = tcs.TrySetResult(null);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    runner.Failed -= Failed;
                }
            });

            return tcs.Task;
        }

        public Task<T> RunAsync<T>(Func<UIApplication, T> func)
        {
            Guard.ThrowIfNull(func);

            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

            void Failed(object? sender, Exception ex) => tcs.TrySetException(ex);

            runner.Failed += Failed;

            runner.Run(app =>
            {
                try
                {
                    var result = func(app);
                    tcs.TrySetResult(result);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    runner.Failed -= Failed;
                }
            });

            return tcs.Task;
        }

        public Task RunAsync(Func<UIApplication, Task> func)
        {
            Guard.ThrowIfNull(func);

            var tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

            void Failed(object? sender, Exception ex) => tcs.TrySetException(ex);

            runner.Failed += Failed;

            runner.Run(async app =>
            {
                try
                {
                    await func(app).ConfigureAwait(true);
                    _ = tcs.TrySetResult(null);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    runner.Failed -= Failed;
                }
            });

            return tcs.Task;
        }

        public Task<T> RunAsync<T>(Func<UIApplication, Task<T>> func)
        {
            Guard.ThrowIfNull(func);

            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

            void Failed(object? sender, Exception ex) => tcs.TrySetException(ex);

            runner.Failed += Failed;

            runner.Run(async app =>
            {
                try
                {
                    var result = await func(app).ConfigureAwait(true);
                    tcs.TrySetResult(result);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    runner.Failed -= Failed;
                }
            });

            return tcs.Task;
        }
    }
}
