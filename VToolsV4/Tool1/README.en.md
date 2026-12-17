# Tool1

[Tiếng Việt](README.md)

Tool1 shows how to develop a WPF command using MVVM. The command scores each item based on priority, risk, and effort, then displays progress and results. The results include the model name and Revit version, which the command reads through the adapter.

## Run the sample

1. Build with the Debug configuration for your Revit version, such as `Debug2025`.
2. Open a model and go to **VTools Core → Tools → Tool 1 / Công cụ 1**.
3. Enter one item per line, such as `Item A | priority=high | risk=high | effort=2`, then run the command.

The sample item scores 8 points and requires approval under the sample rules. The levels `high`, `medium`, and `low` are worth 3, 2, and 1 point respectively. Enter `effort` as an integer from 1 to 5.

To follow the workflow, see [Tool1Command](../Commands/Tool1Command.cs), [Tool1ViewModel](ViewModels/Tool1ViewModel.cs), and the [scoring rules](Models/Tool1Model.cs).
