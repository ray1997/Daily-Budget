// The app is served as a static SPA (adapter-static fallback) and reads auth
// state from localStorage, so there is nothing useful to render on the server.
export const ssr = false;
export const prerender = false;
