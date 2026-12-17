// Project: vtools-core
// Component: Tool1 sample
// Purpose: Evaluates the sample work items using the Tool1 scoring model.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using VToolsV4.Tool1.Models;

namespace VToolsV4.Tool1.Services
{
    public interface ITool1Service
    {
        BusinessRuleResult Evaluate(string rawInput);
    }

    /// <summary>
    /// Service layer encapsulating Tool1 business logic.
    /// </summary>
    public class Tool1Service : ITool1Service
    {
        private readonly Tool1Model _model;

        public Tool1Service(Tool1Model model)
        {
            _model = model;
        }

        public BusinessRuleResult Evaluate(string rawInput)
        {
            return _model.ProcessComplexScenario(rawInput);
        }
    }
}
#endif
