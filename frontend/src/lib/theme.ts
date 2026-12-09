export type Theme = 'light' | 'dark';

export const THEME_STORAGE_KEY = 'db-theme';

/** Read the theme currently applied to <html> (set by the inline script in app.html). */
export function getTheme(): Theme {
  if (typeof document === 'undefined') return 'light';
  return document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light';
}

export function applyTheme(theme: Theme): void {
  if (typeof document === 'undefined') return;
  document.documentElement.dataset.theme = theme;
  try {
    localStorage.setItem(THEME_STORAGE_KEY, theme);
  } catch {
    // Storage can be unavailable in private mode; the theme still applies for this tab.
  }
}
