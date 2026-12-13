import { showNotice } from '../../lib/dom.js';

export const DRAFT_BUTTON_IDS = ['save-btn', 'publish-btn', 'upload-img-btn', 'delete-btn'];

export function showCreateMessage(text, isError = false) {
  showNotice('msg-box', text, isError);
}
