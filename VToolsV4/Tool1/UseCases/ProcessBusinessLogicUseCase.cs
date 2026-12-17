// Project: vtools-core
// Component: Tool1 sample
// Purpose: Coordinates evaluation of sample work items and returns the decisions for display.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using VToolsV4.Tool1.Models;
using VToolsV4.Tool1.Services;

namespace VToolsV4.Tool1.UseCases
{
    /// <summary>
    /// Use case orchestrating Tool1 complex business logic.
    /// </summary>
    public class ProcessBusinessLogicUseCase
    {
        private readonly ITool1Service _service;

        public ProcessBusinessLogicUseCase(ITool1Service service)
        {
            _service = service;
        }

        public BusinessRuleResult Execute(string rawInput)
        {
            return _service.Evaluate(rawInput);
        }
    }
}
#endif
