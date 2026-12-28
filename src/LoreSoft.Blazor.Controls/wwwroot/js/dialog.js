/**
 * Dialog Module
 * Opens and closes HTMLDialogElement for Blazor
 */

// return value used when .NET closes the dialog, must match ProgrammaticCloseValue in ModalDialog
const closedByScript = '--closed--';

/**
 * Opens the dialog as a modal and notifies .NET when the user closes it. The listener goes away with the element.
 * @param {HTMLDialogElement} dialog - The dialog element
 * @param {DotNet.DotNetObject} dotNetHelper - The .NET object reference used to invoke OnDialogClosed
 */
export function open(dialog, dotNetHelper) {
  // the element is gone when the component was removed while the call was pending
  if (!dialog)
    return;

  dialog.addEventListener('close', () => {
    // closed by script, .NET already knows
    if (dialog.returnValue === closedByScript)
      return;

    dotNetHelper
      .invokeMethodAsync('OnDialogClosed', dialog.returnValue)
      .catch(error => console.error('Error invoking OnDialogClosed:', error));
  });

  dialog.showModal();
}

/**
 * Closes the dialog
 * @param {HTMLDialogElement} dialog - The dialog element
 * @param {string} [returnValue] - The return value to set on the dialog before closing
 */
export function close(dialog, returnValue) {
  dialog?.close(returnValue);
}
