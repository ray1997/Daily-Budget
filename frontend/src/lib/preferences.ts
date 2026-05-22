export interface AppPreferences {
  language: string;
  darkTheme: boolean;
  showDailyUsageGraph: boolean;
  showAllowanceGraph: boolean;
  showBadgeSalaryIn: boolean;
  showBadgeDailyBudget: boolean;
  showBadgeSalaryDate: boolean;
  showBadgeProjection: boolean;
  defaultFreshBaseline: boolean;
}

const storageKey = 'daily-budget-preferences';

export const defaultPreferences: AppPreferences = {
  language: 'English',
  darkTheme: true,
  showDailyUsageGraph: true,
  showAllowanceGraph: true,
  showBadgeSalaryIn: true,
  showBadgeDailyBudget: true,
  showBadgeSalaryDate: true,
  showBadgeProjection: true,
  defaultFreshBaseline: false
};

export function loadPreferences(): AppPreferences {
  if (typeof localStorage === 'undefined') return defaultPreferences;
  const raw = localStorage.getItem(storageKey);
  if (!raw) return defaultPreferences;

  try {
    return { ...defaultPreferences, ...(JSON.parse(raw) as Partial<AppPreferences>) };
  } catch {
    return defaultPreferences;
  }
}

export function savePreferences(preferences: AppPreferences) {
  if (typeof localStorage === 'undefined') return;
  localStorage.setItem(storageKey, JSON.stringify(preferences));
}
