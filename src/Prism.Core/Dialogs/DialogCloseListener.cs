using System;
using System.Threading.Tasks;

#nullable enable
namespace Prism.Dialogs;

/// <summary>
/// Requests that the dialog service close a dialog. Access the service-initialized listener through
/// <see cref="IDialogAware.RequestClose"/>; a default listener is not ready to invoke.
/// </summary>
public struct DialogCloseListener
{
    private readonly MulticastDelegate? _callback;

    /// <summary>
    /// Creates a default instance of the <see cref="DialogCloseListener"/>
    /// </summary>
    public DialogCloseListener()
    {
    }

    internal DialogCloseListener(Action<IDialogResult> callback)
    {
        _callback = callback;
    }

    internal DialogCloseListener(Func<IDialogResult, Task> callback)
    {
        _callback = callback;
    }

    /// <summary>
    /// Requests closure with a default <see cref="DialogResult"/>.
    /// </summary>
    public void Invoke() =>
        Invoke(new DialogResult());

    /// <summary>
    /// Invokes the initialized delegate with the specified <see cref="ButtonResult"/>.
    /// </summary>
    /// <param name="result">The <see cref="ButtonResult"/>.</param>
    public void Invoke(ButtonResult result) =>
        Invoke(new DialogResult(result));

    /// <summary>
    /// Invokes the initialized delegate with the specified <see cref="IDialogParameters"/>.
    /// </summary>
    /// <param name="parameters">The <see cref="IDialogParameters"/>.</param>
    /// <param name="result">The <see cref="ButtonResult"/>.</param>
    public void Invoke(IDialogParameters parameters, ButtonResult result = ButtonResult.None) =>
        Invoke(new DialogResult
        {
            Parameters = parameters,
            Result = result
        });

    /// <summary>
    /// Invokes the initialized delegate with the specified <see cref="IDialogResult"/>
    /// </summary>
    /// <param name="result">The dialog outcome, including any parameters to return to the caller.</param>
    /// <remarks>This method returns no task. Use the dialog service callback to observe completion.</remarks>
    public async void Invoke(IDialogResult result)
    {
        switch(_callback)
        {
            case Action<IDialogResult> actionCallback:
                actionCallback(result);
                break;
            case Func<IDialogResult, Task> taskCallback:
                await taskCallback(result);
                break;
            default:
                throw new InvalidOperationException("The DialogCloseCallback has not been properly initialized. This must be initialized by the DialogService, and should not be set by user code.");
        }
    }
}
