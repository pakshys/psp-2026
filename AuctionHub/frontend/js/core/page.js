import { initNavigation, requireLogin } from './nav.js';
import { getCurrentUser } from './session.js';
import { startRealtime } from './realtime.js';

/**
 *   1. setup()  – wire DOM events
 *   2. navbar + session (redirects to login when requireAuth is true)
 *   3. optional role gate (redirects home when the role does not match)
 *   4. init()   – initial data load
 */
export async function bootPage({ nav, requireAuth = false, role = null, realtime = {}, setup, init }) {
  if (setup) {
    setup();
  }

  if (requireAuth) {
    if (!(await requireLogin(nav))) {
      return;
    }
  } else {
    await initNavigation(nav);
  }

  if (role && getCurrentUser()?.role !== role) {
    window.location.href = '/index.html';
    return;
  }

  startRealtime(realtime);

  if (init) {
    await init();
  }
}
