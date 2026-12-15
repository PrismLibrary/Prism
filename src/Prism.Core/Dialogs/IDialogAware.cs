namespace Prism.Dialogs;

/// <summary>
/// Defines the lifecycle and close-request contract for a dialog view model.
/// </summary>
public interface IDialogAware
{
    /// <summary>
    /// Determines whether the dialog can close.
    /// </summary>
    /// <returns><see langword="true"/> to allow close; otherwise, <see langword="false"/> to keep the dialog open.</returns>
    bool CanCloseDialog();

    /// <summary>
    /// Runs after the dialog closes. Use it to clean up resources owned by the dialog.
    /// </summary>
    void OnDialogClosed();

    /// <summary>
    /// Initializes the dialog from the parameters supplied by the caller.
    /// </summary>
    /// <param name="parameters">The parameters passed to the dialog service when opening this dialog.</param>
    void OnDialogOpened(IDialogParameters parameters);

    /// <summary>
    /// Gets the listener initialized by the dialog service. Invoke it to request closure,
    /// optionally supplying a result. A request does not bypass <see cref="CanCloseDialog"/>.
    /// </summary>
    DialogCloseListener RequestClose { get; }
}
