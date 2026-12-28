/**
 * Download Module
 * Starts file downloads in the browser
 */

/**
 * Downloads the content of a .NET stream as a file
 * @param {DotNet.DotNetStreamReference} streamReference - The .NET stream reference to read
 * @param {string} [fileName] - The name of the downloaded file
 * @param {string} [mimeType] - The content type of the file
 */
export async function downloadFileStream(streamReference, fileName, mimeType) {
  if (!streamReference) {
    console.error('streamReference is null or undefined.');
    return;
  }

  const arrayBuffer = await streamReference.arrayBuffer();
  const blob = new Blob([arrayBuffer], { type: mimeType || '' });
  const url = URL.createObjectURL(blob);

  try {
    const anchorElement = document.createElement('a');
    anchorElement.style.display = 'none';
    anchorElement.href = url;
    anchorElement.download = fileName || '';

    document.body.appendChild(anchorElement);

    anchorElement.click();

    document.body.removeChild(anchorElement);
  } finally {
    URL.revokeObjectURL(url);
  }
}

/**
 * Downloads a file from a url
 * @param {string} url - The url of the file
 * @param {string} [fileName] - The name of the downloaded file
 */
export function triggerFileDownload(url, fileName) {
  if (!url) {
    console.error('url is null, undefined, or empty.');
    return;
  }

  const anchorElement = document.createElement('a');
  anchorElement.style.display = 'none';
  anchorElement.href = url;
  anchorElement.download = fileName || '';

  document.body.appendChild(anchorElement);

  anchorElement.click();

  document.body.removeChild(anchorElement);
}
