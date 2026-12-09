export type CornerStyle = 'rounded' | 'sharp';

export const CORNERS_STORAGE_KEY = 'db-corners';

/** Read the corner style currently applied to <html> (set by the inline script in app.html). */
export function getCorners(): CornerStyle {
  if (typeof document === 'undefined') return 'rounded';
  return document.documentElement.dataset.corners === 'sharp' ? 'sharp' : 'rounded';
}

export function applyCorners(style: CornerStyle): void {
  if (typeof document === 'undefined') return;
  document.documentElement.dataset.corners = style;
  try {
    localStorage.setItem(CORNERS_STORAGE_KEY, style);
  } catch {
    // Storage can be unavailable in private mode; the style still applies for this tab.
  }
}
