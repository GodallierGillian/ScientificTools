using System.ComponentModel.Composition;

namespace ScientificTools.Core;

/// <summary>
/// Calculator session shared by the scientific calculator and the graphing calculator:
/// variables, <c>ans</c> and angle unit typed in one tool are used by the other.
/// </summary>
/// <remarks>
/// A single instance is created by MEF and imported by both tools.
/// </remarks>
[Export(typeof(CalculatorSession))]
[PartCreationPolicy(CreationPolicy.Shared)]
internal sealed class CalculatorSession
{
    /// <summary>
    /// Raised when the variables, <c>ans</c> or the angle unit changed.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets the shared calculator.
    /// </summary>
    public CalculatorService Calculator { get; } = new();

    /// <summary>
    /// Tells the other tool that the variables, <c>ans</c> or the angle unit changed.
    /// </summary>
    /// <param name="source">The tool that made the change; it is passed as the event sender so that it can ignore its own changes.</param>
    public void NotifyChanged(object source) => Changed?.Invoke(source, EventArgs.Empty);
}
