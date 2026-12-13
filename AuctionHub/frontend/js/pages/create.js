import { apiRequest } from '../core/api.js';
import { bootPage } from '../core/page.js';
import { delegate, withBusy } from '../lib/dom.js';
import { clearFieldErrors, populateDraftForm, showFieldErrors, togglePricingFields } from './create/form.js';
import { markAsExistingDraft, performSaveDraft } from './create/draft.js';
import { removeDraftImage, setDraftImages, uploadDraftImage } from './create/images.js';
import { draftState } from './create/state.js';
import { DRAFT_BUTTON_IDS, showCreateMessage } from './create/ui.js';

async function loadExistingDraft() {
  if (!draftState.id) {
    return;
  }

  try {
    const draft = await apiRequest('/auctions/' + encodeURIComponent(draftState.id));
    if (draft.state && draft.state !== 'DRAFT') {
      window.location.href = '/pages/auction.html?id=' + encodeURIComponent(draft.id);
      return;
    }

    populateDraftForm(draft);
    markAsExistingDraft();
    setDraftImages(draft.images);
  } catch (err) {
    showCreateMessage(err?.message || 'Could not load draft', true);
  }
}

function handleSaveDraft() {
  return withBusy(DRAFT_BUTTON_IDS, async () => {
    clearFieldErrors();
    try {
      await performSaveDraft();
    } catch (err) {
      showFieldErrors(err.fields);
      showCreateMessage(err?.message || 'Validation error', true);
    }
  });
}

async function handlePublishDraft() {
  const confirmed = confirm('Once published, item details, schedule, and prices become immutable. Continue?');
  if (!confirmed) {
    return;
  }

  await withBusy(DRAFT_BUTTON_IDS, async () => {
    clearFieldErrors();
    try {
      await performSaveDraft();
      if (!draftState.id) {
        return;
      }
      await apiRequest(`/auctions/${encodeURIComponent(draftState.id)}/publish`, { method: 'POST', body: {} });
      window.location.href = `/pages/auction.html?id=${encodeURIComponent(draftState.id)}`;
    } catch (err) {
      showFieldErrors(err.fields);
      showCreateMessage(err?.message || 'Could not publish draft', true);
    }
  });
}

async function handleDeleteDraft() {
  if (!draftState.id || !confirm('Permanently delete this draft?')) {
    return;
  }

  await withBusy(DRAFT_BUTTON_IDS, async () => {
    try {
      await apiRequest(`/auctions/${encodeURIComponent(draftState.id)}`, { method: 'DELETE' });
      window.location.href = '/pages/activity.html';
    } catch (err) {
      showFieldErrors(err.fields);
      showCreateMessage(err?.message || 'Could not delete draft.', true);
    }
  });
}

function setupPageEvents() {
  document.getElementById('type').addEventListener('change', togglePricingFields);
  document.getElementById('upload-img-btn').addEventListener('click', uploadDraftImage);
  delegate('draft-images', '.remove-img-btn', (btn) => removeDraftImage(btn.dataset.id));
  document.getElementById('save-btn').addEventListener('click', handleSaveDraft);
  document.getElementById('publish-btn').addEventListener('click', handlePublishDraft);
  document.getElementById('delete-btn').addEventListener('click', handleDeleteDraft);
}

bootPage({
  nav: 'create',
  requireAuth: true,
  setup: setupPageEvents,
  init: loadExistingDraft
});
