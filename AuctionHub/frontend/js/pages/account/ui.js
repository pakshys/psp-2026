import { showNotice } from '../../lib/dom.js';

export function showAccountMessage(text, isError = false) {
  showNotice('account-msg', text, isError);
}
