import { PLACEHOLDER_IMAGE, getImageItems } from '../../lib/images.js';

let galleryImages = [];
let currentImageIndex = 0;

function updateGalleryDisplay(title = '') {
  const galleryEl = document.getElementById('auc-gallery');
  const imgEl = document.getElementById('auc-gallery-img');
  const counterEl = document.getElementById('auc-img-counter');
  const prevBtn = document.getElementById('prev-img-btn');
  const nextBtn = document.getElementById('next-img-btn');

  if (!galleryEl || !imgEl) {
    return;
  }

  if (galleryImages.length === 0) {
    galleryEl.classList.add('hidden');
    imgEl.removeAttribute('src');
    return;
  }

  currentImageIndex = Math.max(0, Math.min(currentImageIndex, galleryImages.length - 1));
  const activeImage = galleryImages[currentImageIndex];

  galleryEl.classList.remove('hidden');
  imgEl.src = activeImage.url;
  imgEl.alt = title || 'Auction image';

  if (counterEl) {
    counterEl.textContent = `Image ${currentImageIndex + 1} of ${galleryImages.length}`;
  }

  const hasMultiple = galleryImages.length > 1;
  if (prevBtn) {
    prevBtn.disabled = !hasMultiple;
  }
  if (nextBtn) {
    nextBtn.disabled = !hasMultiple;
  }
}

export function resetGalleryState(images, title) {
  const real = getImageItems(images);
  galleryImages = real.length > 0 ? real : [{ id: '', url: PLACEHOLDER_IMAGE }];
  if (currentImageIndex >= galleryImages.length) {
    currentImageIndex = 0;
  }
  updateGalleryDisplay(title);
}

export function showPreviousImage(title) {
  if (galleryImages.length <= 1) {
    return;
  }
  currentImageIndex = (currentImageIndex - 1 + galleryImages.length) % galleryImages.length;
  updateGalleryDisplay(title);
}

export function showNextImage(title) {
  if (galleryImages.length <= 1) {
    return;
  }
  currentImageIndex = (currentImageIndex + 1) % galleryImages.length;
  updateGalleryDisplay(title);
}
