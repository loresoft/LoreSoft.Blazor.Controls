/**
 * HTML Editor Module
 * Keeps an editable element in sync with the textarea that Blazor binds to.
 * Edits are written to the textarea and announced with a native change event, so binding works like any other input.
 */

// execCommand is deprecated without a replacement, it is the only way to change the content and keep the undo history.
// The any type hides the deprecation hints.
const editing = /** @type {any} */ (document);

const blockedElements = 'script, style, iframe, object, embed, link, meta, base, template, noscript, svg, math';

// editable elements with changes that have not been written to the textarea
const modified = new WeakSet();

const getContent = root => root.querySelector(':scope > .html-editor-content');
const getField = root => root.querySelector(':scope > .html-editor-source');
const isSource = root => root.hasAttribute('data-source');

/**
 * Checks for script urls, ignoring the whitespace and control characters that browsers skip
 * @param {string} url - The url to check
 */
const isScriptUrl = url => /^(javascript|vbscript):/i.test(url.replace(/[\u0000-\u0020]/g, ''));

/**
 * Parses html in an inert document and removes anything that can run script
 * @param {string} html - The html to parse
 * @returns {HTMLElement} The body element of the parsed document
 */
function sanitize(html) {
  const body = new DOMParser().parseFromString(html, 'text/html').body;

  body.querySelectorAll(blockedElements).forEach(element => element.remove());

  for (const element of body.querySelectorAll('*')) {
    for (const { name, value } of [...element.attributes]) {
      if (name.startsWith('on') || isScriptUrl(value))
        element.removeAttribute(name);
    }
  }

  // browsers create lists inside of paragraphs, which the parser splits into empty paragraphs around the list
  body.querySelectorAll('p:empty').forEach(element => element.remove());

  return body;
}

/**
 * Updates the empty state, browsers leave a line break or an empty paragraph behind when all text is deleted
 */
function refreshEmpty(content) {
  const empty = !content.textContent.trim() && !content.querySelector('img, hr, table, li');
  content.toggleAttribute('data-empty', empty);
}

/**
 * Finds the closest element around the selection with the specified tag name
 */
function closestTag(content, tag) {
  const node = document.getSelection().anchorNode;
  const element = node?.nodeType === Node.ELEMENT_NODE ? node : node?.parentElement;
  const match = element?.closest(tag);

  return match && match !== content && content.contains(match) ? match : null;
}

function isActive(root, command, value) {
  const content = getContent(root);

  if (command === 'source')
    return isSource(root);

  if (command === 'formatBlock')
    return closestTag(content, value) !== null;

  if (command === 'createLink')
    return closestTag(content, 'a') !== null;

  return editing.queryCommandState(command);
}

function refreshToolbar(root) {
  for (const button of root.querySelectorAll(':scope > .html-editor-toolbar > [data-command]')) {
    const { command, value } = button.dataset;

    if (isActive(root, command, value))
      button.setAttribute('aria-pressed', 'true');
    else
      button.removeAttribute('aria-pressed');
  }
}

/**
 * Writes pending edits to the textarea and lets Blazor know
 */
function commit(root) {
  const content = getContent(root);
  if (!modified.delete(content))
    return;

  const field = getField(root);
  field.value = content.hasAttribute('data-empty') ? '' : sanitize(content.innerHTML).innerHTML;
  field.dispatchEvent(new Event('change', { bubbles: true }));
}

function toggleSource(root) {
  commit(root);

  const source = root.toggleAttribute('data-source');
  const field = getField(root);

  field.tabIndex = source ? 0 : -1;
  field.setAttribute('aria-hidden', String(!source));

  if (source) {
    field.focus();
  } else {
    update(root);
    getContent(root).focus();
  }

  refreshToolbar(root);
}

/**
 * Asks the user for a value with a modal dialog, then restores the selection that was lost to the dialog
 */
async function promptValue(content, dotNetHelper, title, message, value) {
  const selection = document.getSelection();
  const range = selection.getRangeAt(0).cloneRange();

  try {
    return await dotNetHelper.invokeMethodAsync('OnPrompt', title, message, value ?? '');
  } finally {
    content.focus();
    selection.removeAllRanges();
    selection.addRange(range);
  }
}

async function execute(root, button, dotNetHelper) {
  let { command, value, prompt: message } = button.dataset;

  button.closest('[popover]')?.hidePopover();

  if (command === 'source')
    return toggleSource(root);

  if (isSource(root))
    return;

  const content = getContent(root);
  content.focus();

  const active = isActive(root, command, value);

  if (active && command === 'createLink') {
    document.getSelection().selectAllChildren(closestTag(content, 'a'));
    command = 'unlink';
  } else if (active && command === 'formatBlock') {
    value = 'p';
  } else if (message) {
    value = await promptValue(content, dotNetHelper, button.title, message, value);
    if (!value || isScriptUrl(value))
      return;
  }

  // without css the browser writes colors as obsolete font elements, all other formats are better as elements
  editing.execCommand('styleWithCSS', false, command === 'foreColor' || command === 'hiliteColor');
  editing.execCommand(command, false, command === 'insertHTML' ? sanitize(value ?? '').innerHTML : value);
  refreshToolbar(root);
}

/**
 * Loads the textarea value into the editable element
 * @param {HTMLElement} root - The editor container
 */
export function update(root) {
  // the element is gone when the component was removed while the call was pending
  if (!root)
    return;

  const content = getContent(root);

  content.replaceChildren(...sanitize(getField(root).value).childNodes);
  modified.delete(content);
  refreshEmpty(content);
}

/**
 * Connects the editor events and loads the initial value. The listeners go away with the elements.
 * @param {HTMLElement} root - The editor container
 * @param {DotNet.DotNetObject} dotNetHelper - The .NET object reference used to prompt for values
 */
export function attach(root, dotNetHelper) {
  if (!root)
    return;

  const content = getContent(root);
  const field = getField(root);

  // the content can contain any markup, only look for the toolbar outside of it
  const isToolbar = event => !content.contains(event.target) && event.target.closest('.html-editor-toolbar');

  // keep the focus and selection in the content when the toolbar is clicked
  root.addEventListener('mousedown', event => {
    if (isToolbar(event))
      event.preventDefault();
  });

  root.addEventListener('click', event => {
    const button = isToolbar(event) && event.target.closest('[data-command]');
    if (button)
      execute(root, button, dotNetHelper);
  });

  content.addEventListener('input', event => {
    modified.add(content);

    // browsers only create paragraphs from the second line on, wrap the first line to match
    if (!event.isComposing && content.childNodes.length === 1 && content.firstChild.nodeType === Node.TEXT_NODE)
      editing.execCommand('formatBlock', false, 'p');

    refreshEmpty(content);
  });

  // embedded image files make the value too large to bind, images have to be linked by url
  const blockFiles = event => {
    const data = event.clipboardData ?? event.dataTransfer;
    if (data?.files.length && !data.types.includes('text/html'))
      event.preventDefault();
  };
  content.addEventListener('paste', blockFiles);
  content.addEventListener('drop', blockFiles);

  content.addEventListener('blur', () => commit(root));

  for (const type of ['focus', 'keyup', 'mouseup'])
    content.addEventListener(type, () => refreshToolbar(root));

  // the textarea gets the focus from its label, autofocus and form validation
  const redirectFocus = () => {
    if (!isSource(root))
      content.focus();
  };
  field.addEventListener('focus', redirectFocus);

  if (field.labels?.length)
    content.ariaLabelledByElements = [...field.labels];

  editing.execCommand('defaultParagraphSeparator', false, 'p');
  update(root);

  if (document.activeElement === field)
    redirectFocus();
}
