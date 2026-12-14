import { apiRequest } from '../../core/api.js';
import { escapeHtml, withBusy } from '../../lib/dom.js';
import { getImageItems } from '../../lib/images.js';
import { ensureDraftExists } from './draft.js';
import { draftState } from './state.js';
import { DRAFT_BUTTON_IDS, showCreateMessage } from './ui.js';

const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

let currentImages = [];

function renderDraftImages() {
  const container = document.getElementById('draft-images');
  if (!container) {
    return;
  }

  if (currentImages.length === 0) {
    container.innerHTML = '';
    return;
  }

  container.innerHTML = currentImages
    .map((img) => {
      const removeBtn = img.id
        ? `<button type="button" class="btn btn-danger btn-full btn-upload remove-img-btn" data-id="${escapeHtml(img.id)}">Remove</button>`
        : '';
      return `
        <div class="draft-image-card">
          <img src="${escapeHtml(img.url)}" alt="Draft image" class="draft-image-thumb">
          ${removeBtn}
        </div>
      `;
    })
    .join('');
}

export function setDraftImages(images) {
  currentImages = getImageItems(images);
  renderDraftImages();
}

function validateImageFile(file) {
  if (!file) {
    return 'Choose an image file first.';
  }
  if (!ALLOWED_IMAGE_TYPES.includes(file.type)) {
    return 'Only JPEG, PNG, or WebP images are allowed.';
  }
  if (file.size > MAX_IMAGE_BYTES) {
    return 'Image must be 5 MiB or smaller.';
  }
  return null;
}

export async function uploadDraftImage() {
  const fileInput = document.getElementById('image-file');
  const file = fileInput.files && fileInput.files[0];
  const validationError = validateImageFile(file);

  if (validationError) {
    showCreateMessage(validationError, true);
    return;
  }

  await withBusy(DRAFT_BUTTON_IDS, async () => {
    try {
      const activeDraftId = await ensureDraftExists();
      const formData = new FormData();
      formData.append('file', file);

      const uploaded = await apiRequest(`/auctions/${encodeURIComponent(activeDraftId)}/images`, {
        method: 'POST',
        body: formData
      });

      currentImages.push({ id: uploaded.id || '', url: uploaded.url });
      renderDraftImages();
      fileInput.value = '';
      showCreateMessage('Image uploaded.');
    } catch (err) {
      showCreateMessage(err?.message || 'Image upload failed.', true);
    }
  });
}

export async function removeDraftImage(imageId) {
  const activeDraftId = draftState.id;
  if (!activeDraftId || !imageId) {
    return;
  }

  await withBusy(DRAFT_BUTTON_IDS, async () => {
    try {
      await apiRequest(`/auctions/${encodeURIComponent(activeDraftId)}/images/${encodeURIComponent(imageId)}`, {
        method: 'DELETE'
      });
      currentImages = currentImages.filter((img) => img.id !== imageId);
      renderDraftImages();
      showCreateMessage('Image removed.');
    } catch (err) {
      showCreateMessage(err?.message || 'Could not remove image.', true);
    }
  });
}
