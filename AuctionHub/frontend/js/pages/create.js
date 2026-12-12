let draftId = new URLSearchParams(window.location.search).get('id');
let currentImages = [];

const FIELD_TO_INPUT = {
  title: 'title',
  category: 'category',
  description: 'description',
  startAt: 'startAt',
  endAt: 'endAt',
  'pricing.incrementCents': 'asc-inc',
  'pricing.floorPriceCents': 'desc-floor',
  'pricing.decrementCents': 'desc-dec',
  'pricing.stepSeconds': 'desc-step',
  'pricing.minimumOfferCents': 'seal-min'
};

function inputIdFor(field) {
  if (field === 'pricing.startingPriceCents') {
    return document.getElementById('type').value === 'DESCENDING' ? 'desc-start' : 'asc-start';
  }
  return FIELD_TO_INPUT[field];
}

function clearFieldErrors() {
  document.querySelectorAll('.field-error').forEach((el) => el.remove());
  document.querySelectorAll('.invalid').forEach((el) => el.classList.remove('invalid'));
}

function showFieldErrors(fields) {
  clearFieldErrors();
  if (!fields) {
    return;
  }
  for (const [field, message] of Object.entries(fields)) {
    const input = document.getElementById(inputIdFor(field));
    if (!input) {
      continue;
    }
    input.classList.add('invalid');
    const div = document.createElement('div');
    div.className = 'field-error';
    div.textContent = capitalizeFirst(message);
    input.insertAdjacentElement('afterend', div);
  }
}

function showMessage(text, isError = false) {
  showNotice('msg-box', text, isError);
}

function setDraftBusy(busy) {
  for (const id of ['save-btn', 'publish-btn', 'upload-img-btn', 'delete-btn']) {
    const btn = document.getElementById(id);
    if (btn) {
      btn.disabled = busy;
    }
  }
}

function markAsExistingDraft() {
  document.getElementById('type').disabled = true;
  document.getElementById('delete-btn').classList.remove('hidden');
  if (draftId) {
    window.history.replaceState(null, '', '?id=' + encodeURIComponent(draftId));
  }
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
  markAsExistingDraft();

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
    const draft = await apiRequest('/auctions/' + encodeURIComponent(draftId));
    if (draft.state && draft.state !== 'DRAFT') {
      window.location.href = '/pages/auction.html?id=' + encodeURIComponent(draft.id);
      return;
    }
    populateDraftFields(draft);
  } catch (err) {
    showMessage(err?.message || 'Could not load draft', true);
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
    const rawStep = document.getElementById('desc-step').value;
    const stepValue = rawStep ? parseInt(rawStep, 10) : null;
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
    return;
  }
  const payload = buildDraftPayload(true);
  const created = await apiRequest('/auctions', { method: 'POST', body: payload });
  draftId = created.id;
  markAsExistingDraft();
}

async function performSaveDraft() {
  if (!draftId) {
    await ensureDraftExists();
  } else {
    const payload = buildDraftPayload(false);
    await apiRequest(`/auctions/${encodeURIComponent(draftId)}`, { method: 'PATCH', body: payload });
  }
  showMessage('Draft saved successfully.');
}

async function saveDraft() {
  setDraftBusy(true);
  clearFieldErrors();
  try {
    await performSaveDraft();
    return true;
  } catch (err) {
    showMessage(err?.message || 'Validation error', true);
    return false;
  } finally {
    setDraftBusy(false);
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

  setDraftBusy(true);
  try {
    await ensureDraftExists();
    const formData = new FormData();
    formData.append('file', file);
    const uploaded = await apiRequest(`/auctions/${encodeURIComponent(draftId)}/images`, {
      method: 'POST',
      body: formData
    });
    currentImages.push({ id: uploaded.id || '', url: uploaded.url });
    renderDraftImages();
    fileInput.value = '';
    showMessage('Image uploaded.');
  } catch (err) {
    showMessage(err?.message || 'Image upload failed.', true);
  } finally {
    setDraftBusy(false);
  }
}

async function removeImage(imageId) {
  if (!draftId || !imageId) {
    return;
  }
  setDraftBusy(true);
  try {
    await apiRequest(`/auctions/${encodeURIComponent(draftId)}/images/${encodeURIComponent(imageId)}`, { method: 'DELETE' });
    currentImages = currentImages.filter((img) => img.id !== imageId);
    renderDraftImages();
    showMessage('Image removed.');
  } catch (err) {
    showMessage(err?.message || 'Could not remove image.', true);
  } finally {
    setDraftBusy(false);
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

  setDraftBusy(true);
  clearFieldErrors();
  try {
    await performSaveDraft();
    if (!draftId) {
      return;
    }
    await apiRequest(`/auctions/${encodeURIComponent(draftId)}/publish`, { method: 'POST', body: {} });
    window.location.href = `/pages/auction.html?id=${encodeURIComponent(draftId)}`;
  } catch (err) {
    showFieldErrors(err.fields);
    showMessage(err?.message || 'Could not publish draft', true);
  } finally {
    setDraftBusy(false);
  }
}

async function deleteDraft() {
  if (!draftId || !confirm('Permanently delete this draft?')) {
    return;
  }
  setDraftBusy(true);
  try {
    await apiRequest(`/auctions/${encodeURIComponent(draftId)}`, { method: 'DELETE' });
    window.location.href = '/pages/activity.html';
  } catch (err) {
    showFieldErrors(err.fields);
    showMessage(err?.message || 'Could not delete draft.', true);
  } finally {
    setDraftBusy(false);
  }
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
  if (!(await requireLogin('create'))) {
    return;
  }
  await loadExistingDraft();
}

startPage();
