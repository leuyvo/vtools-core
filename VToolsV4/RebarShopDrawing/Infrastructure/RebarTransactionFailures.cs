using Autodesk.Revit.DB;
using System.Linq;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

/// <summary>Roll back an individual placement or image assignment when Revit reports an error.</summary>
internal sealed class RebarTransactionFailures : IFailuresPreprocessor
{
    public string ErrorMessage { get; private set; } = "";
    public static RebarTransactionFailures Configure(Transaction transaction)
    {
        var options = transaction.GetFailureHandlingOptions();
        options.SetClearAfterRollback(true);
        var processor = new RebarTransactionFailures();
        options.SetFailuresPreprocessor(processor);
        transaction.SetFailureHandlingOptions(options);
        return processor;
    }

    public FailureProcessingResult PreprocessFailures(FailuresAccessor accessor)
    {
        var errors = accessor.GetFailureMessages()
            .Where(message => message.GetSeverity() == FailureSeverity.Error ||
                message.GetSeverity() == FailureSeverity.DocumentCorruption)
            .Select(message => message.GetDescriptionText()).ToList();
        if (errors.Count == 0) return FailureProcessingResult.Continue;
        ErrorMessage = string.Join(System.Environment.NewLine, errors);
        return FailureProcessingResult.ProceedWithRollBack;
    }
}
