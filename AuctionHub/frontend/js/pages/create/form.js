import { capitalizeFirst } from '../../lib/dom.js';
import { centsToEurosText, parseEurosStringToCents } from '../../lib/money.js';
import { isoToLocalInput } from '../../lib/datetime.js';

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

function eurosToCents(inputId) {
  const el = document.getElementById(inputId);
  return parseEurosStringToCents(el ? el.value : '');
}

function getInputIdForField(field) {
  if (field === 'pricing.startingPriceCents') {
    const type = document.getElementById('type').value;
    return type === 'DESCENDING' ? 'desc-start' : 'asc-start';
  }
  return FIELD_TO_INPUT[field];
}

export function clearFieldErrors() {
  document.querySelectorAll('.field-error').forEach((el) => el.remove());
  document.querySelectorAll('.invalid').forEach((el) => el.classList.remove('invalid'));
}

export function showFieldErrors(fields) {
  clearFieldErrors();
  if (!fields) {
    return;
  }

  for (const [field, message] of Object.entries(fields)) {
    const input = document.getElementById(getInputIdForField(field));
    if (!input) {
      continue;
    }
    input.classList.add('invalid');
    const errorEl = document.createElement('div');
    errorEl.className = 'field-error';
    errorEl.textContent = capitalizeFirst(message);
    input.insertAdjacentElement('afterend', errorEl);
  }
}

export function togglePricingFields() {
  const type = document.getElementById('type').value;
  document.getElementById('pricing-ascending').classList.toggle('hidden', type !== 'ASCENDING');
  document.getElementById('pricing-descending').classList.toggle('hidden', type !== 'DESCENDING');
  document.getElementById('pricing-sealed').classList.toggle('hidden', type !== 'SEALED');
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

export function populateDraftForm(draft) {
  document.getElementById('type').value = draft.type || 'ASCENDING';
  document.getElementById('title').value = draft.title || '';
  document.getElementById('description').value = draft.description || '';
  document.getElementById('startAt').value = isoToLocalInput(draft.startAt);
  document.getElementById('endAt').value = isoToLocalInput(draft.endAt);

  if (draft.category) {
    document.getElementById('category').value = draft.category;
  }

  togglePricingFields();
  fillPricingForm(draft);
}

function buildPricingPayload(type) {
  if (type === 'ASCENDING') {
    return {
      startingPriceCents: eurosToCents('asc-start'),
      incrementCents: eurosToCents('asc-inc')
    };
  }

  if (type === 'DESCENDING') {
    const rawStep = document.getElementById('desc-step').value;
    const stepSeconds = rawStep ? parseInt(rawStep, 10) : null;
    return {
      startingPriceCents: eurosToCents('desc-start'),
      floorPriceCents: eurosToCents('desc-floor'),
      decrementCents: eurosToCents('desc-dec'),
      stepSeconds: stepSeconds
    };
  }

  return {
    minimumOfferCents: eurosToCents('seal-min')
  };
}

export function buildDraftPayload(includeType) {
  const type = document.getElementById('type').value;
  const startVal = document.getElementById('startAt').value;
  const endVal = document.getElementById('endAt').value;

  const payload = {
    title: document.getElementById('title').value,
    category: document.getElementById('category').value,
    description: document.getElementById('description').value,
    startAt: startVal ? new Date(startVal).toISOString() : null,
    endAt: endVal ? new Date(endVal).toISOString() : null,
    pricing: buildPricingPayload(type)
  };

  if (includeType) {
    payload.type = type;
  }

  return payload;
}
