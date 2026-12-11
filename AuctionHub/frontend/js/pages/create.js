let draftId = new URLSearchParams(window.location.search).get('id');
let currentImages = [];

function showMessage(text, isError = false) {
  const msgBox = document.getElementById('msg-box');
  msgBox.textContent = text;
  msgBox.className = isError ? 'notification-banner notification-error' : 'notification-banner notification-success';
}

function renderDraftImages() {
  const container = document.getElementById('draft-images');
  if (!container) {
    return;
  }

  if (currentImages.length === 0) {
    container.innerHTML = '';
    return;
  }

  let html = '';
  for (const img of currentImages) {
    const removeBtn = img.id
      ? `<button class="btn btn-danger remove-img-btn" data-id="${img.id}" style="margin-top:4px; width:100%;">Remove</button>`
      : '';
    html += `
      <div style="width:140px;">
        <img src="${img.url}" alt="Draft image" style="width:140px; height:100px; object-fit:cover; border-radius:4px;">
        ${removeBtn}
      </div>
    `;
  }
  container.innerHTML = html;
}

function fillPricingForm(draft) {
  const pricing = draft.pricing || {};

  if (draft.type === 'ASCENDING') {
    document.getElementById('asc-start').value = centsToEurosText(pricing.startingPriceCents);
    document.getElementById('asc-inc').value = centsToEurosText(pricing.incrementCents);
    return;
  }

  if (draft.type === 'DESCENDING') {
    document.getElementById('desc-start').value = centsToEurosText(pricing.startingPriceCents);
    document.getElementById('desc-floor').value = centsToEurosText(pricing.floorPriceCents);
    document.getElementById('desc-dec').value = centsToEurosText(pricing.decrementCents);
    if (typeof pricing.stepSeconds === 'number') {
      document.getElementById('desc-step').value = String(pricing.stepSeconds);
    }
    return;
  }

  if (draft.type === 'SEALED') {
    document.getElementById('seal-min').value = centsToEurosText(pricing.minimumOfferCents);
  }
}

function populateDraftFields(draft) {
  if (!draft) {
    return;
  }

  document.getElementById('type').value = draft.type || 'ASCENDING';
  document.getElementById('type').disabled = true;
  document.getElementById('delete-btn').classList.remove('hidden');

  document.getElementById('title').value = draft.title || '';
  document.getElementById('description').value = draft.description || '';
  document.getElementById('startAt').value = isoToLocalInput(draft.startAt);
  document.getElementById('endAt').value = isoToLocalInput(draft.endAt);

  if (draft.category) {
    document.getElementById('category').value = draft.category;
  }

  currentImages = getImageItems(draft.images);
  renderDraftImages();

  togglePricingFields();
  fillPricingForm(draft);
}

async function loadExistingDraft() {
  if (!draftId) {
    return;
  }

  try {
    const draft = await apiRequest('/auctions/' + draftId);
    populateDraftFields(draft);
  } catch (err) {
    showMessage(err.message || 'Could not load draft', true);
  }
}

function togglePricingFields() {
  const type = document.getElementById('type').value;
  document.getElementById('pricing-ascending').classList.toggle('hidden', type !== 'ASCENDING');
  document.getElementById('pricing-descending').classList.toggle('hidden', type !== 'DESCENDING');
  document.getElementById('pricing-sealed').classList.toggle('hidden', type !== 'SEALED');
}

function buildPricingObject(type) {
  if (type === 'ASCENDING') {
    return {
      startingPriceCents: eurosToCents('asc-start'),
      incrementCents: eurosToCents('asc-inc')
    };
  }

  if (type === 'DESCENDING') {
    const stepValue = parseInt(document.getElementById('desc-step').value || 60, 10);
    return {
      startingPriceCents: eurosToCents('desc-start'),
      floorPriceCents: eurosToCents('desc-floor'),
      decrementCents: eurosToCents('desc-dec'),
      stepSeconds: stepValue
    };
  }

  return {
    minimumOfferCents: eurosToCents('seal-min')
  };
}

function buildDraftPayload(includeType) {
  const type = document.getElementById('type').value;
  const startVal = document.getElementById('startAt').value;
  const endVal = document.getElementById('endAt').value;

  const body = {
    title: document.getElementById('title').value,
    category: document.getElementById('category').value,
    description: document.getElementById('description').value,
    startAt: startVal ? new Date(startVal).toISOString() : null,
    endAt: endVal ? new Date(endVal).toISOString() : null,
    pricing: buildPricingObject(type)
  };

  if (includeType) {
    body.type = type;
  }

  return body;
}

async function ensureDraftExists() {
  if (draftId) {
    return true;
  }
  const payload = buildDraftPayload(true);
  const created = await apiRequest('/auctions', { method: 'POST', body: payload });
  draftId = created.id;
  document.getElementById('type').disabled = true;
  document.getElementById('delete-btn').classList.remove('hidden');
  return true;
}

async function saveDraft() {
  try {
    if (!draftId) {
      await ensureDraftExists();
    } else {
      const payload = buildDraftPayload(false);
      await apiRequest(`/auctions/${draftId}`, { method: 'PATCH', body: payload });
    }
    showMessage('Draft saved successfully.');
    return true;
  } catch (err) {
    showMessage(err.message || 'Validation error', true);
    return false;
  }
}

async function uploadImage() {
  const fileInput = document.getElementById('image-file');
  const file = fileInput.files && fileInput.files[0];
  if (!file) {
    showMessage('Choose an image file first.', true);
    return;
  }

  const allowedTypes = ['image/jpeg', 'image/png', 'image/webp'];
  if (!allowedTypes.includes(file.type)) {
    showMessage('Only JPEG, PNG, or WebP images are allowed.', true);
    return;
  }

  if (file.size > 5 * 1024 * 1024) {
    showMessage('Image must be 5 MiB or smaller.', true);
    return;
  }

  try {
    await ensureDraftExists();
    const formData = new FormData();
    formData.append('file', file);
    const uploaded = await apiRequest(`/auctions/${draftId}/images`, {
      method: 'POST',
      body: formData
    });
    currentImages.push({ id: uploaded.id || '', url: uploaded.url });
    renderDraftImages();
    fileInput.value = '';
    showMessage('Image uploaded.');
  } catch (err) {
    showMessage(err.message || 'Image upload failed.', true);
  }
}

async function removeImage(imageId) {
  if (!draftId || !imageId) {
    return;
  }
  try {
    await apiRequest(`/auctions/${draftId}/images/${imageId}`, { method: 'DELETE' });
    currentImages = currentImages.filter(img => img.id !== imageId);
    renderDraftImages();
    showMessage('Image removed.');
  } catch (err) {
    showMessage(err.message || 'Could not remove image.', true);
  }
}

function handleDraftImagesClick(event) {
  const btn = event.target.closest('.remove-img-btn');
  if (btn) {
    removeImage(btn.dataset.id);
  }
}

async function publishDraft() {
  const confirmed = confirm('Once published, item details, schedule, and prices become immutable. Continue?');
  if (!confirmed) {
    return;
  }

  const saved = await saveDraft();
  if (!saved || !draftId) {
    return;
  }

  try {
    await apiRequest(`/auctions/${draftId}/publish`, { method: 'POST', body: {} });
    window.location.href = `auction.html?id=${draftId}`;
  } catch (err) {
    showMessage(err.message || 'Could not publish draft', true);
  }
}

async function deleteDraft() {
  if (!confirm('Permanently delete this draft?')) {
    return;
  }
  await apiRequest(`/auctions/${draftId}`, { method: 'DELETE' });
  window.location.href = 'activity.html';
}

function setupPageEvents() {
  document.getElementById('type').addEventListener('change', togglePricingFields);
  document.getElementById('upload-img-btn').addEventListener('click', uploadImage);
  document.getElementById('draft-images').addEventListener('click', handleDraftImagesClick);
  document.getElementById('save-btn').addEventListener('click', saveDraft);
  document.getElementById('publish-btn').addEventListener('click', publishDraft);
  document.getElementById('delete-btn').addEventListener('click', deleteDraft);
}

async function startPage() {
  setupPageEvents();
  await initNavigation('create');
  if (!currentUser) {
    window.location.href = 'login.html?return=create.html';
    return;
  }
  await loadExistingDraft();
}

startPage();
