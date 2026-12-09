import { getStoredUser, getToken, type StoredUser } from './auth';

/** Fallback to the JWT claims when the login response was not cached (older sessions). */
export function getCurrentUser(): StoredUser | null {
  if (!getToken()) return null;

  const stored = getStoredUser();
  if (stored) return stored;

  const claims = decodeJwtPayload(getToken() as string);
  const name =
    firstString(claims, [
      'unique_name',
      'name',
      'preferred_username',
      'nickname',
      'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name',
      'email'
    ]) || 'Budget user';
  const email =
    firstString(claims, [
      'email',
      'preferred_username',
      'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'
    ]) || '';

  return { name, email: email === name ? '' : email };
}

/** First character for the avatar (uses code points so Thai/Unicode names work). */
export function avatarInitial(name: string): string {
  const trimmed = name.trim();
  if (!trimmed) return '?';
  return String.fromCodePoint(trimmed.codePointAt(0) as number);
}

function firstString(claims: Record<string, unknown>, keys: string[]): string {
  for (const key of keys) {
    const value = claims[key];
    if (typeof value === 'string' && value.trim()) return value.trim();
  }
  return '';
}

function decodeJwtPayload(token: string): Record<string, unknown> {
  try {
    const payload = token.split('.')[1];
    if (!payload) return {};
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
    const bytes = Uint8Array.from(atob(padded), (char) => char.charCodeAt(0));
    return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
  } catch {
    return {};
  }
}
