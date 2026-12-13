import { apiRequest } from '../../core/api.js';
import { buildDraftPayload } from './form.js';
import { draftState } from './state.js';
import { showCreateMessage } from './ui.js';

export function markAsExistingDraft() {
  document.getElementById('type').disabled = true;
  document.getElementById('delete-btn').classList.remove('hidden');
  if (draftState.id) {
    window.history.replaceState(null, '', '?id=' + encodeURIComponent(draftState.id));
  }
}

export async function ensureDraftExists() {
  if (draftState.id) {
    return draftState.id;
  }

  const payload = buildDraftPayload(true);
  const created = await apiRequest('/auctions', { method: 'POST', body: payload });
  draftState.id = created.id;
  markAsExistingDraft();
  return draftState.id;
}

export async function performSaveDraft() {
  if (!draftState.id) {
    await ensureDraftExists();
  } else {
    const payload = buildDraftPayload(false);
    await apiRequest(`/auctions/${encodeURIComponent(draftState.id)}`, { method: 'PATCH', body: payload });
  }
  showCreateMessage('Draft saved successfully.');
}
