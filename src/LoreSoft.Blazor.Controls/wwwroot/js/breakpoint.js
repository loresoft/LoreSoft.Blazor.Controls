/**
 * Breakpoint Module
 * Notifies .NET when the browser width crosses a media breakpoint
 */

const defaultBreakpoints = {
  xs: 0,      // Extra small - Mobile portrait
  sm: 576,    // Small - Mobile landscape
  md: 768,    // Medium - Tablet portrait
  lg: 992,    // Large - Tablet landscape
  xl: 1200,   // Extra large - Desktop
  xxl: 1400,  // Extra extra large - Large desktop
  hd: 1600,   // HD - Wide desktop
  fhd: 1920,  // Full HD - Full HD displays
  qhd: 2560,  // QHD - 2K displays
  uhd: 3200   // UHD - 4K displays
};

/**
 * Starts listening for breakpoint changes. The listener is on the window, call dispose on the returned object to remove it.
 * @param {DotNet.DotNetObject} dotNetHelper - The .NET object reference used to invoke OnBreakpointChanged
 * @param {Object.<string, number>|null} customBreakpoints - The minimum width of each breakpoint, or null for the defaults
 * @param {number} debounceDelay - The delay in milliseconds before a resize is handled
 * @returns {{getCurrent: function(): string, dispose: function(): void}} The monitor
 */
export function createMonitor(dotNetHelper, customBreakpoints, debounceDelay) {
  // widest first, the first match is the current breakpoint
  const breakpoints = Object.entries(customBreakpoints ?? defaultBreakpoints)
    .sort((a, b) => b[1] - a[1]);

  const findBreakpoint = width => breakpoints.find(([, minWidth]) => width >= minWidth)?.[0] ?? 'xs';

  let current = findBreakpoint(window.innerWidth);
  let timeout;

  const refresh = () => {
    const width = window.innerWidth;
    const previous = current;
    current = findBreakpoint(width);

    if (current === previous)
      return;

    dotNetHelper
      .invokeMethodAsync('OnBreakpointChanged', { current, previous, width })
      .catch(error => console.error('Error invoking OnBreakpointChanged:', error));
  };

  const handleResize = () => {
    clearTimeout(timeout);
    timeout = setTimeout(refresh, debounceDelay);
  };

  window.addEventListener('resize', handleResize);

  return {
    getCurrent: () => current,
    dispose() {
      window.removeEventListener('resize', handleResize);
      clearTimeout(timeout);
    }
  };
}
